using System;
using System.Collections.Generic;
using System.Linq;
using Buyu;
using BuyuClient.Art;
using BuyuClient.Audio;
using BuyuClient.Fishing;
using BuyuClient.Net;
using BuyuClient.Platform;
using BuyuClient.Proto.Fishing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DomainSeaZone = BuyuClient.Fishing.FishingSeaZone;

namespace BuyuClient.UI
{
    /// <summary>
    /// Production UI controller implementing all meta-game & utility screens
    /// mapped to buyu-image's 31-screen suite:
    ///   04-rooms, 06-cannons, 07-upgrade, 08-skills, 09-encyclopedia,
    ///   10-fish-detail, 11-bag, 12-item-use, 13-tasks, 14-achievements,
    ///   15-signin, 16-events, 17-event-detail, 18-shop, 19-purchase,
    ///   20-mail, 21-friends, 22-ranking, 23-profile, 24-settings, 25-help,
    ///   26-settlement, plus 27-rewards, 29-dialogs, 30-empty-states.
    /// </summary>
    public sealed class BuyuMetaPanelsController
    {
        private readonly MonoBehaviour _host;
        private readonly Transform _overlayRoot;
        private readonly BuyuArtCatalog _catalog;
        private readonly BuyuMetaApiClient _metaApi;
        private readonly GatewayHttpClient _gatewayApi;
        private readonly Func<PlayerProfileDto> _getProfile;
        private readonly Action<PlayerProfileDto> _setProfile;
        private readonly Func<List<ShopItemDto>> _getShop;
        private readonly Func<MonetizationCatalogDto> _getMonetization;
        private readonly Func<TournamentCatalogDto> _getTournament;
        private readonly Action<DomainSeaZone, ulong> _enterSeaOnline;
        private readonly Action<string> _enterTournamentOnline;
        private readonly Func<bool> _getPreferWebSocket;
        private readonly Action<bool> _setPreferWebSocket;
        private readonly Action<string> _toast;

        private RectTransform _activeModal;
        private RectTransform _activeSubModal;

        public BuyuMetaPanelsController(
            MonoBehaviour host,
            Transform overlayRoot,
            BuyuArtCatalog catalog,
            BuyuMetaApiClient metaApi,
            GatewayHttpClient gatewayApi,
            Func<PlayerProfileDto> getProfile,
            Action<PlayerProfileDto> setProfile,
            Func<List<ShopItemDto>> getShop,
            Func<MonetizationCatalogDto> getMonetization,
            Func<TournamentCatalogDto> getTournament,
            Action<DomainSeaZone, ulong> enterSeaOnline,
            Action<string> enterTournamentOnline,
            Func<bool> getPreferWebSocket,
            Action<bool> setPreferWebSocket,
            Action<string> toast)
        {
            _host = host;
            _overlayRoot = overlayRoot;
            _catalog = catalog;
            _metaApi = metaApi;
            _gatewayApi = gatewayApi;
            _getProfile = getProfile;
            _setProfile = setProfile;
            _getShop = getShop;
            _getMonetization = getMonetization;
            _getTournament = getTournament;
            _enterSeaOnline = enterSeaOnline;
            _enterTournamentOnline = enterTournamentOnline;
            _getPreferWebSocket = getPreferWebSocket;
            _setPreferWebSocket = setPreferWebSocket;
            _toast = toast;
        }

        public void CloseAll()
        {
            CloseSubModal();
            if (_activeModal != null)
            {
                UnityEngine.Object.Destroy(_activeModal.gameObject);
                _activeModal = null;
            }
        }

        private void CloseSubModal()
        {
            if (_activeSubModal != null)
            {
                UnityEngine.Object.Destroy(_activeSubModal.gameObject);
                _activeSubModal = null;
            }
        }

        private RectTransform OpenWindow(string title, bool large, out RectTransform body)
        {
            CloseAll();
            _activeModal = BuyuUiToolkit.CreateModalWindow(_overlayRoot, _catalog, title, large, CloseAll, out body);
            FocusFirstSelectable(_activeModal);
            return _activeModal;
        }

        private static void FocusFirstSelectable(RectTransform root)
        {
            if (root == null || EventSystem.current == null) return;
            var sel = root.GetComponentInChildren<Selectable>(false);
            if (sel != null && sel.IsInteractable())
                EventSystem.current.SetSelectedGameObject(sel.gameObject);
        }

        // ==================== 04-rooms ====================
        public void OpenRoomsPanel(DomainSeaZone initialSea = DomainSeaZone.ShallowShores)
        {
            OpenWindow("渔场与多人房间", true, out var body);
            var seas = _catalog.PlayableSeas;
            for (int i = 0; i < seas.Count; i++)
            {
                var s = seas[i];
                var btn = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", s.Title,
                    new Vector2(0.14f + i * 0.24f, 0.93f), Vector2.zero, () => OpenRoomsPanel(s.Zone), 0.78f);
                btn.Selected = s.Zone == initialSea;
            }

            var spec = _catalog.GetSeaSpec(initialSea);
            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, 0.16f), new Vector2(1f, 0.84f), Vector2.zero, Vector2.zero);

            var roomInput = BuyuUiToolkit.CreateInputField(body, _catalog, "输入好友房间号 (如 1001)", "",
                new Vector2(0.24f, 0.06f), Vector2.zero, new Vector2(320f, 52f), InputField.ContentType.IntegerNumber);
            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "secondary", "按房号入桌",
                new Vector2(0.49f, 0.06f), Vector2.zero, () =>
                {
                    if (ulong.TryParse(roomInput.text.Trim(), out ulong rid) && rid > 0)
                    {
                        CloseAll();
                        _enterSeaOnline(initialSea, rid);
                    }
                    else
                    {
                        _toast("请输入有效房间号（例如 1001）");
                    }
                }, 0.72f);
            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", $"快速入桌 · {spec.Title}",
                new Vector2(0.78f, 0.06f), Vector2.zero, () => { CloseAll(); _enterSeaOnline(initialSea, 0); }, 0.78f);

            var loading = BuyuUiToolkit.CreateText(list, "Loading", _catalog.PrimaryFont, "正在刷新实时在线房间...", 22, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            loading.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;

            _host.StartCoroutine(_gatewayApi.GetRooms((uint)initialSea, resp =>
            {
                if (list == null) return;
                UnityEngine.Object.Destroy(loading.gameObject);
                if (resp?.rooms == null || resp.rooms.Length == 0)
                {
                    BuyuUiToolkit.CreateEmptyState(body, _catalog, "icons/bubble", $"当前 {spec.Title} 暂无活跃房间，点击下方“快速入桌”即可开新桌等待道友加入！");
                    return;
                }
                foreach (var r in resp.rooms)
                {
                    var row = BuyuUiToolkit.CreateListRow(list, _catalog, 92f);
                    var thumb = BuyuUiToolkit.CreateImage(row, "Thumb", _catalog.LoadSprite(spec.SceneAssetId));
                    thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    thumb.rectTransform.anchoredPosition = new Vector2(82f, 0f);
                    thumb.rectTransform.sizeDelta = new Vector2(116f, 66f);

                    var info = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont,
                        $"房间 #{r.room_id} · {r.sea_name}   ({r.occupied_seats}/{r.max_seats} 人)   倍率 {r.min_bet}-{r.max_bet}x",
                        23, BuyuUiToolkit.DarkInk);
                    info.rectTransform.anchorMin = new Vector2(0f, 0f);
                    info.rectTransform.anchorMax = new Vector2(0.75f, 1f);
                    info.rectTransform.offsetMin = new Vector2(160f, 8f);
                    info.rectTransform.offsetMax = new Vector2(-10f, -8f);

                    ulong rid = r.room_id;
                    bool full = r.occupied_seats >= r.max_seats;
                    var joinBtn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "primary", full ? "已满" : "加入同桌",
                        new Vector2(0.89f, 0.5f), Vector2.zero, () => { CloseAll(); _enterSeaOnline(initialSea, rid); }, 0.62f);
                    joinBtn.Interactable = !full;
                }
            },
            err =>
            {
                if (loading != null) loading.text = $"离线或未连接战斗服 ({err})，点击下方可直接尝试联机";
            }));
        }

        // ==================== 06-cannons + 07-upgrade ====================
        public void OpenCannonsPanel()
        {
            OpenWindow("仙炮与升阶", true, out var body);
            var prof = _getProfile();
            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            for (int i = 0; i < _catalog.Database.cannons.Length; i++)
            {
                var art = _catalog.Database.cannons[i];
                uint cid = (uint)(i + 1);
                var st = prof.cannons.FirstOrDefault(c => c.cannon_id == cid) ??
                         new CannonStateDto { cannon_id = cid, name = art.name, unlocked = cid == 1, level = 1 };

                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 112f);
                var icon = BuyuUiToolkit.CreateImage(row, "CannonBarrel", _catalog.LoadSprite(art.barrelAssetId));
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(72f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(76f, 84f);

                string status = st.unlocked
                    ? (prof.equipped_cannon == cid ? $"【已装备】Lv.{st.level} · 捕获威力 +{st.power_pct}%" : $"已解锁 · Lv.{st.level} · 威力 +{st.power_pct}%")
                    : "未解锁（消耗灵币 + 灵玉碎片解锁）";
                var txt = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont, $"{art.name}\n{status}", 22, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.62f, 1f);
                txt.rectTransform.offsetMin = new Vector2(130f, 8f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -8f);

                if (!st.unlocked)
                {
                    BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "primary", "解锁装备",
                        new Vector2(0.84f, 0.5f), Vector2.zero, () =>
                        {
                            _host.StartCoroutine(_metaApi.UnlockCannon(prof.player_id, cid, r => HandleProfileReply(r, $"已解锁并装备 {art.name}！", OpenCannonsPanel), e => _toast(e)));
                        }, 0.65f);
                }
                else
                {
                    BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "secondary", "装备",
                        new Vector2(0.72f, 0.5f), Vector2.zero, () =>
                        {
                            _host.StartCoroutine(_metaApi.UnlockCannon(prof.player_id, cid, r => HandleProfileReply(r, $"已切换 {art.name}", OpenCannonsPanel), e =>
                            {
                                prof.equipped_cannon = cid;
                                _setProfile(prof);
                                OpenCannonsPanel();
                            }));
                        }, 0.58f);

                    BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "primary", $"升阶 Lv.{st.level + 1}",
                        new Vector2(0.90f, 0.5f), Vector2.zero, () =>
                        {
                            _host.StartCoroutine(_metaApi.UpgradeCannon(prof.player_id, cid, r => HandleProfileReply(r, $"{art.name} 升阶成功！", OpenCannonsPanel), e => _toast(e)));
                        }, 0.62f);
                }
            }
        }

        // ==================== 08-skills ====================
        public void OpenSkillsPanel()
        {
            OpenWindow("六大仙法技能", true, out var body);
            var prof = _getProfile();
            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            string[] descs =
            {
                "全桌 4 人同步冰封鱼群 5 秒，Boss 与大鱼停止游动",
                "释放道家雷网，连锁电击并直接结算多条高倍灵鱼",
                "召唤“聚鱼灵阵”阵型鱼潮，全桌齐射大丰收",
                "开启黄金追踪锁鱼环，炮弹自动寻的锁定目标鱼",
                "在自己炮台展开护持灵盾，10 秒内稳固仙气",
                "激流奔涌冲击大范围鱼群，造成范围捕获与 Boss 伤害",
            };
            var skills = _catalog.Skills;
            for (int i = 0; i < skills.Count; i++)
            {
                var sk = skills[i];
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 100f);
                var icon = BuyuUiToolkit.CreateImage(row, "SkillIcon", _catalog.LoadSprite(sk.IconAssetId));
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(68f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(74f, 74f);

                uint bagCount = prof.bag != null && prof.bag.TryGetValue(sk.Key, out var cnt) ? cnt : 0;
                var txt = BuyuUiToolkit.CreateText(row, "Desc", _catalog.PrimaryFont,
                    $"{sk.Title}   消耗 {sk.CostCoins} 灵币 · 冷却 {sk.CooldownSec:0}s   (背包符箓: {bagCount})\n{descs[i]}",
                    21, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = Vector2.one;
                txt.rectTransform.offsetMin = new Vector2(126f, 8f);
                txt.rectTransform.offsetMax = new Vector2(-24f, -8f);
            }
        }

        // ==================== 09-encyclopedia + 10-fish-detail ====================
        public void OpenEncyclopediaPanel()
        {
            OpenWindow("三十六鱼图鉴", true, out var body);
            var prof = _getProfile();
            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var swims = _catalog.FishSwimClips;
            for (int i = 0; i < swims.Count; i++)
            {
                uint spIdx = (uint)(i + 1);
                var clip = swims[i];
                EncyclopediaEntryDto entry = null;
                prof.encyclopedia?.TryGetValue(spIdx, out entry);
                bool discovered = entry != null && entry.caught_count > 0;

                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 92f);
                var fishSprite = BuyuArtLoader.LoadSprite(clip.frames[0]);
                var icon = BuyuUiToolkit.CreateImage(row, "FishThumb", fishSprite);
                icon.preserveAspect = true;
                icon.color = discovered ? Color.white : new Color(0.25f, 0.30f, 0.32f, 0.8f);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(76f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(98f, 74f);

                string tag = spIdx >= 34 ? "【海域 Boss】" : spIdx >= 20 ? "【稀有灵鱼】" : "【常见鱼种】";
                string stat = discovered ? $"已捕获 {entry.caught_count} 次 · 最高单次 +{entry.best_reward:N0} 灵币" : "未发现 · 前往渔场捕获解锁首捕奖";
                var txt = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont, $"{spIdx:00}. {clip.name.Replace("·游动", "")}  {tag}\n{stat}", 21, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.75f, 1f);
                txt.rectTransform.offsetMin = new Vector2(142f, 8f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -8f);

                var capturedClip = clip;
                var capturedEntry = entry;
                BuyuUiToolkit.CreateRegisteredButton(row, _catalog, discovered && !entry.claimed_first ? "primary" : "secondary",
                    discovered && !entry.claimed_first ? "领首捕奖" : "详情",
                    new Vector2(0.89f, 0.5f), Vector2.zero, () => OpenFishDetailModal(spIdx, capturedClip, capturedEntry), 0.62f);
            }
        }

        private void OpenFishDetailModal(uint spIdx, ArtClip swimClip, EncyclopediaEntryDto entry)
        {
            CloseSubModal();
            var prof = _getProfile();
            _activeSubModal = BuyuUiToolkit.CreateModalWindow(_overlayRoot, _catalog, swimClip.name.Replace("·游动", "") + " · 图鉴详情", false, CloseSubModal, out var body);

            var preview = BuyuUiToolkit.CreateImage(body, "FishBig", BuyuArtLoader.LoadSprite(swimClip.frames[0]));
            preview.preserveAspect = true;
            preview.rectTransform.anchorMin = preview.rectTransform.anchorMax = new Vector2(0.5f, 0.72f);
            preview.rectTransform.sizeDelta = new Vector2(240f, 170f);

            string habitat = spIdx >= 34 ? "东海龙宫 / 深海共斗" : spIdx >= 18 ? "玄渊深海 / 灵珊瑚礁" : "青澜浅海";
            string stat = entry != null && entry.caught_count > 0
                ? $"栖息海域：{habitat}\n累计捕获：{entry.caught_count} 条 · 最高单次收益：{entry.best_reward:N0} 灵币"
                : $"栖息海域：{habitat}\n尚未捕获，首次捕获可领取 15 灵玉 + 1500 灵币！";
            var desc = BuyuUiToolkit.CreateText(body, "Desc", _catalog.PrimaryFont, stat, 22, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            desc.rectTransform.anchorMin = desc.rectTransform.anchorMax = new Vector2(0.5f, 0.36f);
            desc.rectTransform.sizeDelta = new Vector2(620f, 100f);

            if (entry != null && entry.caught_count > 0 && !entry.claimed_first)
            {
                BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "领取首捕奖励 (+15灵玉)",
                    new Vector2(0.5f, 0.14f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimEncyclopediaFirst(prof.player_id, spIdx, r =>
                        {
                            CloseSubModal();
                            HandleProfileReply(r, "领取图鉴首捕奖：+15 灵玉，+1500 灵币！", OpenEncyclopediaPanel);
                        }, e => _toast(e)));
                    }, 0.80f);
            }
        }

        // ==================== 11-bag + 12-item-use ====================
        public void OpenBagPanel()
        {
            OpenWindow("仙渔背包", true, out var body);
            var prof = _getProfile();
            bool showRelief = prof.coins < 500;
            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, showRelief ? 0.14f : 0f), Vector2.one, Vector2.zero, Vector2.zero);

            var items = new (string key, string title, string icon, bool usable)[]
            {
                ("coin-pouch",  "灵币钱袋（打开得 2500 灵币）", "icons/coin-pouch", true),
                ("chest",       "仙海宝箱（开出 6000 灵币 + 12 碎片）", "icons/chest", true),
                ("pearl",       "东海灵珠（炼化得 25 灵玉）", "icons/pearl", true),
                ("cannon-skin", "仙炮流光印（转化 50 灵玉碎片）", "icons/cannon-skin", true),
                ("jade-shard",  "灵玉碎片（解锁与升阶炮台）", "icons/jade-shard", false),
                ("shell",       "东海灵贝（商城兑换宝箱）", "icons/shell", false),
                ("ice",         "冰封仙符（渔场释放冰封自动优先免费抵扣）", "icons/ice", false),
                ("thunder",     "雷网仙符（渔场释放雷网自动优先免费抵扣）", "icons/thunder", false),
                ("net",         "金丝渔网（渔场捕鱼加成）", "icons/net", false),
                ("key",         "龙宫秘钥（开启得 4500 灵币 + 20 灵玉 + 10 碎片）", "icons/key", true),
            };

            bool any = false;
            foreach (var it in items)
            {
                uint count = prof.bag != null && prof.bag.TryGetValue(it.key, out var c) ? c : 0;
                if (count == 0) continue;
                any = true;

                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 90f);
                var icon = BuyuUiToolkit.CreateImage(row, "Icon", _catalog.LoadSprite(it.icon));
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(66f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(66f, 66f);

                var txt = BuyuUiToolkit.CreateText(row, "Name", _catalog.PrimaryFont, $"{it.title}   × {count}", 22, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.75f, 1f);
                txt.rectTransform.offsetMin = new Vector2(120f, 8f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -8f);

                if (it.usable)
                {
                    string k = it.key;
                    string t = it.title;
                    BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "primary", "使用",
                        new Vector2(0.89f, 0.5f), Vector2.zero, () =>
                        {
                            BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "道具使用", $"确认使用 1 个 {t}？", () =>
                            {
                                _host.StartCoroutine(_metaApi.UseBagItem(prof.player_id, k, 1, r =>
                                    HandleProfileReply(r, r?.message ?? "道具使用成功", OpenBagPanel), e => _toast(e)));
                            });
                        }, 0.62f);
                }
            }
            if (!any)
                BuyuUiToolkit.CreateEmptyState(body, _catalog, "icons/chest", "背包空空如也，快去渔场捕鱼和领签到吧！");

            if (showRelief)
            {
                int rem = Math.Max(0, 3 - prof.relief_claims_today);
                var reliefBtn = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary",
                    rem > 0 ? $"领取免费灵泉救济金 +3,000（今日剩 {rem} 次）" : "今日免费救济金已领完",
                    new Vector2(0.5f, 0.06f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimDailyRelief(prof.player_id, r =>
                            HandleProfileReply(r, r?.message ?? "已领取 +3,000 救济灵币！", OpenBagPanel), e => _toast(e)));
                    }, 0.80f);
                reliefBtn.Interactable = rem > 0;
            }
        }

        // ==================== 13-tasks + 14-achievements ====================
        public void OpenTasksPanel(bool achievementsTab = false)
        {
            OpenWindow(achievementsTab ? "仙渔生涯成就" : "轻松游历目标（不逼打卡）", true, out var body);
            var t1 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "轻松游历",
                new Vector2(0.32f, 0.93f), Vector2.zero, () => OpenTasksPanel(false), 0.80f);
            t1.Selected = !achievementsTab;
            var t2 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "生涯成就",
                new Vector2(0.68f, 0.93f), Vector2.zero, () => OpenTasksPanel(true), 0.80f);
            t2.Selected = achievementsTab;

            var prof = _getProfile();
            var items = achievementsTab ? prof.achievements : prof.daily_tasks;
            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero);

            foreach (var t in items)
            {
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 100f);
                var icon = BuyuUiToolkit.CreateImage(row, "Icon", _catalog.LoadSprite(achievementsTab ? "ornaments/medal-gold" : "icons/task"));
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(64f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(66f, 66f);

                var txt = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont,
                    $"{t.title}  ({Math.Min(t.current, t.target)}/{t.target})\n{t.description} · 奖励 +{t.reward_coins:N0} 灵币 +{t.reward_shards} 碎片",
                    20, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.75f, 1f);
                txt.rectTransform.offsetMin = new Vector2(118f, 8f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -8f);

                bool ready = !t.claimed && t.current >= t.target;
                string tid = t.id;
                var btn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, ready ? "primary" : "secondary",
                    t.claimed ? "已领取" : ready ? "领取" : "进行中",
                    new Vector2(0.89f, 0.5f), Vector2.zero, () =>
                    {
                        var call = achievementsTab
                            ? _metaApi.ClaimAchievement(prof.player_id, tid, r => HandleProfileReply(r, $"成就奖励已到账：+{t.reward_coins:N0} 灵币", () => OpenTasksPanel(true)), e => _toast(e))
                            : _metaApi.ClaimTask(prof.player_id, tid, r => HandleProfileReply(r, $"任务奖励已到账：+{t.reward_coins:N0} 灵币", () => OpenTasksPanel(false)), e => _toast(e));
                        _host.StartCoroutine(call);
                    }, 0.62f);
                btn.Interactable = ready;
            }
        }

        // ==================== 15-signin ====================
        public void OpenSignInPanel()
        {
            OpenWindow("七日迎新见面礼（累计不断签）", true, out var body);
            var prof = _getProfile();

            var daoGo = new GameObject("DaoChildAnim", typeof(RectTransform), typeof(Image));
            daoGo.transform.SetParent(body, false);
            var dao = daoGo.GetComponent<Image>();
            dao.preserveAspect = true;
            dao.raycastTarget = false;
            dao.rectTransform.anchorMin = dao.rectTransform.anchorMax = new Vector2(0.14f, 0.48f);
            dao.rectTransform.sizeDelta = new Vector2(260f, 440f);
            var daoPlayer = daoGo.AddComponent<BuyuClipPlayer>();
            daoPlayer.Target = dao;
            daoPlayer.SetClip(_catalog.GetClip("dao-child/idle"), autoPlay: true);

            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0.28f, 0f), Vector2.one, Vector2.zero, Vector2.zero);
            foreach (var d in prof.signin)
            {
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 84f);
                var icon = BuyuUiToolkit.CreateImage(row, "Icon", _catalog.LoadSprite(string.IsNullOrEmpty(d.icon_id) ? "icons/coin" : d.icon_id));
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(56f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(56f, 56f);

                var txt = BuyuUiToolkit.CreateText(row, "Title", _catalog.PrimaryFont,
                    $"{d.title}   {(d.coins > 0 ? $"+{d.coins:N0}灵币 " : "")}{(d.shards > 0 ? $"+{d.shards}碎片 " : "")}{(d.item_count > 0 ? $"+{d.item_id}×{d.item_count}" : "")}",
                    21, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.72f, 1f);
                txt.rectTransform.offsetMin = new Vector2(102f, 8f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -8f);

                bool canClaim = !d.claimed && d.day == prof.signin_days_done + 1;
                int dayNum = d.day;
                var btn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, canClaim ? "primary" : "secondary",
                    d.claimed ? "已签到" : canClaim ? "签到" : "未到",
                    new Vector2(0.87f, 0.5f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimSignIn(prof.player_id, dayNum, r =>
                            HandleProfileReply(r, $"第 {dayNum} 日签到成功！", OpenSignInPanel), e => _toast(e)));
                    }, 0.58f);
                btn.Interactable = canClaim;
            }
        }

        // ==================== 16-events + 17-event-detail + Never-Expiring Travel Pass ====================
        public void OpenEventsPanel(bool travelPassTab = false)
        {
            OpenWindow(travelPassTab ? "游历通行证 · 永不过期" : "四海寻宝活动", true, out var body);
            var t1 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "四海寻宝",
                new Vector2(0.32f, 0.93f), Vector2.zero, () => OpenEventsPanel(false), 0.78f);
            t1.Selected = !travelPassTab;
            var t2 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "游历通行证 (永不过期)",
                new Vector2(0.68f, 0.93f), Vector2.zero, () => OpenEventsPanel(true), 0.78f);
            t2.Selected = travelPassTab;

            var prof = _getProfile();
            if (travelPassTab)
            {
                RenderNeverExpiringTravelPassTab(body, prof);
                return;
            }

            var banner = BuyuUiToolkit.CreateImage(body, "EventBanner", _catalog.LoadSprite("illustrations/event-banner"));
            banner.preserveAspect = true;
            banner.rectTransform.anchorMin = new Vector2(0f, 0.56f);
            banner.rectTransform.anchorMax = new Vector2(0.48f, 0.85f);
            banner.rectTransform.offsetMin = banner.rectTransform.offsetMax = Vector2.zero;

            var route = BuyuUiToolkit.CreateImage(body, "EventRoute", _catalog.LoadSprite("illustrations/event-route"));
            route.preserveAspect = true;
            route.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            route.rectTransform.anchorMax = new Vector2(0.48f, 0.54f);
            route.rectTransform.offsetMin = route.rectTransform.offsetMax = Vector2.zero;

            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0.50f, 0f), new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero);
            foreach (var n in prof.event_nodes)
            {
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 96f);
                var marker = BuyuUiToolkit.CreateImage(row, "Marker", _catalog.LoadSprite(n.claimed ? "icons/check" : prof.total_caught >= n.required_fish ? "ornaments/stage-marker" : "icons/lock"));
                marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                marker.rectTransform.anchoredPosition = new Vector2(46f, 0f);
                marker.rectTransform.sizeDelta = new Vector2(52f, 52f);

                var txt = BuyuUiToolkit.CreateText(row, "Node", _catalog.PrimaryFont,
                    $"节点 {n.node_id} · {n.title}  (累计捕鱼 {prof.total_caught}/{n.required_fish})\n+{n.reward_coins:N0} 灵币 · +{n.reward_shards} 碎片 · +{n.reward_shells} 灵贝",
                    19, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.70f, 1f);
                txt.rectTransform.offsetMin = new Vector2(86f, 6f);
                txt.rectTransform.offsetMax = new Vector2(-6f, -6f);

                bool ready = !n.claimed && prof.total_caught >= n.required_fish;
                int nid = n.node_id;
                var btn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, ready ? "primary" : "secondary",
                    n.claimed ? "已领" : ready ? "领宝" : "未达",
                    new Vector2(0.85f, 0.5f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimEventNode(prof.player_id, nid, r =>
                            HandleProfileReply(r, $"寻宝节点 {n.title} 奖励已领取！", () => OpenEventsPanel(false)), e => _toast(e)));
                    }, 0.54f);
                btn.Interactable = ready;
            }
        }

        private void RenderNeverExpiringTravelPassTab(RectTransform body, PlayerProfileDto prof)
        {
            var mon = _getMonetization?.Invoke() ?? BuyuMetaApiClient.CreateOfflineMonetizationCatalog();
            bool hasDeluxe = prof.entitlements != null && prof.entitlements.TryGetValue("travel_pass_deluxe", out var dOwn) && dOwn;

            var emblem = BuyuUiToolkit.CreateImage(body, "PassEmblem", _catalog.LoadSprite(BuyuArtCatalog.IconTravelPassEmblem));
            emblem.preserveAspect = true;
            emblem.rectTransform.anchorMin = emblem.rectTransform.anchorMax = new Vector2(0.08f, 0.77f);
            emblem.rectTransform.sizeDelta = new Vector2(96f, 96f);

            var hdr = BuyuUiToolkit.CreateText(body, "PassHeader", _catalog.PrimaryFont,
                $"当前累计游历值：{prof.travel_pass_xp} XP（每次捕鱼 +10 XP，击杀 Boss +50 XP）\n" +
                $"【永不过期承诺】绝不赛季清零逼肝，随时上线打几把即可逐步领满全部奖励！典藏轨状态：{(hasDeluxe ? "已永久解锁" : "未解锁（0 数值纯外观）")}",
                19, BuyuUiToolkit.DarkInk);
            hdr.rectTransform.anchorMin = new Vector2(0.16f, 0.68f);
            hdr.rectTransform.anchorMax = new Vector2(0.76f, 0.85f);
            hdr.rectTransform.offsetMin = hdr.rectTransform.offsetMax = Vector2.zero;

            if (!hasDeluxe)
            {
                BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "解锁典藏轨 (永不过期)",
                    new Vector2(0.88f, 0.77f), Vector2.zero, () =>
                    {
                        BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "永不过期·游历通行证",
                            "解锁典藏轨（¥12 一次性永不过期，绝不清零）：可随正常游玩逐步领取新春花灯气泡、招财金元宝头像框与全桌共享主题（0 数值加成）。是否激活？", () =>
                            {
                                PlatformServiceRegistry.Active.RequestEntitlementPurchase("travel_pass_deluxe", (ok, _) =>
                                {
                                    if (!ok) { _toast("已取消激活"); return; }
                                    _host.StartCoroutine(_metaApi.UnlockEntitlement(prof.player_id, "travel_pass_deluxe",
                                        PlatformServiceRegistry.Active.Channel.ToString(),
                                        r => HandleProfileReply(r, r?.message ?? "游历通行证典藏轨已永久解锁！", () => OpenEventsPanel(true)),
                                        e => _toast(e)));
                                });
                            }, "确认解锁");
                    }, 0.64f);
            }

            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.66f), Vector2.zero, Vector2.zero);
            foreach (var tier in mon.travel_pass)
            {
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 102f);
                bool reached = prof.travel_pass_xp >= tier.required_xp;
                bool freeClaimed = prof.travel_pass_free_claimed != null && prof.travel_pass_free_claimed.Contains(tier.tier);
                bool deluxeClaimed = prof.travel_pass_deluxe_claimed != null && prof.travel_pass_deluxe_claimed.Contains(tier.tier);

                var info = BuyuUiToolkit.CreateText(row, "TierInfo", _catalog.PrimaryFont,
                    $"第 {tier.tier} 档（{tier.required_xp} XP） · 免费轨：{tier.free_title}\n" +
                    $"典藏轨（0 数值纯外观）：{tier.deluxe_title}",
                    19, BuyuUiToolkit.DarkInk);
                info.rectTransform.anchorMin = Vector2.zero;
                info.rectTransform.anchorMax = new Vector2(0.64f, 1f);
                info.rectTransform.offsetMin = new Vector2(28f, 6f);
                info.rectTransform.offsetMax = new Vector2(-8f, -6f);

                int tierNum = tier.tier;
                var freeBtn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, reached && !freeClaimed ? "primary" : "secondary",
                    freeClaimed ? "免费已领" : reached ? "领免费奖" : "未达",
                    new Vector2(0.74f, 0.5f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimTravelPass(prof.player_id, tierNum, false, r =>
                            HandleProfileReply(r, r?.message ?? "免费游历奖励已到账！", () => OpenEventsPanel(true)), e => _toast(e)));
                    }, 0.52f);
                freeBtn.Interactable = reached && !freeClaimed;

                var delBtn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, hasDeluxe && reached && !deluxeClaimed ? "primary" : "secondary",
                    deluxeClaimed ? "典藏已领" : hasDeluxe ? (reached ? "领典藏奖" : "未达") : "需典藏轨",
                    new Vector2(0.90f, 0.5f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimTravelPass(prof.player_id, tierNum, true, r =>
                            HandleProfileReply(r, r?.message ?? "典藏纯外观奖励已到账！", () => OpenEventsPanel(true)), e => _toast(e)));
                    }, 0.52f);
                delBtn.Interactable = hasDeluxe && reached && !deluxeClaimed;
            }
        }

        // ==================== 18-shop + 19-purchase (Supplies + 0-Stat Cosmetics + Ethical Tiers) ====================
        public void OpenShopPanel(string tab = "supplies")
        {
            string winTitle = tab == "cosmetics"
                ? "纯外观直购（0 数值 · 绝不抽卡）"
                : tab == "fair"
                    ? "良心权益与免广告特权"
                    : "蓬莱仙市商城";
            OpenWindow(winTitle, true, out var body);

            var t1 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "仙港物资",
                new Vector2(0.20f, 0.93f), Vector2.zero, () => OpenShopPanel("supplies"), 0.74f);
            t1.Selected = tab == "supplies";
            var t2 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "纯外观直购 (0数值)",
                new Vector2(0.50f, 0.93f), Vector2.zero, () => OpenShopPanel("cosmetics"), 0.74f);
            t2.Selected = tab == "cosmetics";
            var t3 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "良心权益 / 免广告",
                new Vector2(0.80f, 0.93f), Vector2.zero, () => OpenShopPanel("fair"), 0.74f);
            t3.Selected = tab == "fair";

            var prof = _getProfile();
            if (tab == "cosmetics")
            {
                RenderCosmeticsShopTab(body, prof);
                return;
            }
            if (tab == "fair")
            {
                RenderFairEntitlementsTab(body, prof);
                return;
            }

            var shop = _getShop();
            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero);

            if (shop == null || shop.Count == 0)
            {
                BuyuUiToolkit.CreateEmptyState(body, _catalog, "icons/shop", "商城货架刷新中，请先连接独立服务端。");
                return;
            }

            foreach (var item in shop)
            {
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 96f);
                var icon = BuyuUiToolkit.CreateImage(row, "Icon", _catalog.LoadSprite(item.icon_id));
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(64f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(66f, 66f);

                string curLabel = item.currency == "jade" ? "灵玉" : item.currency == "shells" ? "灵贝" : "灵币";
                var txt = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont,
                    $"{item.title}   价格：{item.price:N0} {curLabel}\n{item.description}", 21, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.74f, 1f);
                txt.rectTransform.offsetMin = new Vector2(118f, 8f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -8f);

                var captured = item;
                BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "primary", "购买",
                    new Vector2(0.89f, 0.5f), Vector2.zero, () =>
                    {
                        BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "购买确认",
                            $"消耗 {captured.price:N0} {curLabel} 购买 {captured.title}？", () =>
                            {
                                _host.StartCoroutine(_metaApi.BuyShopItem(prof.player_id, captured.id, 1, r =>
                                    HandleProfileReply(r, $"已购入 {captured.title}！", () => OpenShopPanel("supplies")), e => _toast(e)));
                            }, "确认购买");
                    }, 0.62f);
            }
        }

        private void RenderCosmeticsShopTab(RectTransform body, PlayerProfileDto prof)
        {
            var mon = _getMonetization?.Invoke() ?? BuyuMetaApiClient.CreateOfflineMonetizationCatalog();
            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero);

            // 1. Discounted 0-Stat Pure Cosmetic Bundles (auto-prorated for owned items)
            if (mon.bundles != null)
            {
                foreach (var bundle in mon.bundles)
                {
                    int ownedCount = 0;
                    if (bundle.cosmetic_ids != null && prof.owned_cosmetics != null)
                    {
                        foreach (var cid in bundle.cosmetic_ids)
                            if (prof.owned_cosmetics.Contains(cid)) ownedCount++;
                    }
                    bool allOwned = bundle.cosmetic_ids != null && bundle.cosmetic_ids.Count > 0 && ownedCount >= bundle.cosmetic_ids.Count;
                    string curLabel = bundle.currency == "shells" ? "灵贝" : "灵玉";

                    var bRow = BuyuUiToolkit.CreateListRow(list, _catalog, 126f);
                    var bIcon = BuyuUiToolkit.CreateImage(bRow, "BundleIcon", _catalog.LoadSprite(bundle.icon_id));
                    bIcon.preserveAspect = true;
                    bIcon.rectTransform.anchorMin = bIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    bIcon.rectTransform.anchoredPosition = new Vector2(66f, 0f);
                    bIcon.rectTransform.sizeDelta = new Vector2(78f, 78f);

                    var bTxt = BuyuUiToolkit.CreateText(bRow, "BundleInfo", _catalog.PrimaryFont,
                        $"【组合包 {10 - bundle.discount_pct / 10} 折】{bundle.title}   ·   原价 {bundle.original_price} → 折后 {bundle.bundle_price} {curLabel}   ·   战力加成: {bundle.combat_bonus}\n{bundle.description}",
                        17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
                    bTxt.rectTransform.anchorMin = Vector2.zero;
                    bTxt.rectTransform.anchorMax = new Vector2(0.74f, 1f);
                    bTxt.rectTransform.offsetMin = new Vector2(120f, 14f);
                    bTxt.rectTransform.offsetMax = new Vector2(-10f, -14f);

                    var capBundle = bundle;
                    var bBtn = BuyuUiToolkit.CreateRegisteredButton(bRow, _catalog, allOwned ? "secondary" : "primary",
                        allOwned ? "已齐套" : $"折后直购",
                        new Vector2(0.88f, 0.5f), Vector2.zero, () =>
                        {
                            BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "纯外观组合包确认",
                                $"购入「{capBundle.title}」（{10 - capBundle.discount_pct / 10} 折优惠，已拥有单品自动折减差价，战力加成 = {capBundle.combat_bonus}）？", () =>
                                {
                                    _host.StartCoroutine(_metaApi.BuyCosmeticBundle(prof.player_id, capBundle.id, r =>
                                        HandleProfileReply(r, r?.message ?? $"已购入组合包「{capBundle.title}」！", () => OpenShopPanel("cosmetics")),
                                        e => _toast(e)));
                                }, "确认购入");
                        }, 0.62f);
                    bBtn.Interactable = !allOwned;
                }
            }

            // 2. Individual 0-Stat Pure Cosmetics (Direct-Buy + Equip + Social Gifting to Friends)
            foreach (var cos in mon.cosmetics)
            {
                bool owned = prof.owned_cosmetics != null && prof.owned_cosmetics.Contains(cos.id);
                string eqId = null;
                prof.equipped_cosmetics?.TryGetValue(cos.slot, out eqId);
                bool equipped = owned && string.Equals(eqId, cos.id, StringComparison.Ordinal);

                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 116f);
                var icon = BuyuUiToolkit.CreateImage(row, "CosIcon", _catalog.LoadSprite(cos.icon_id));
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(66f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(74f, 74f);

                string curLabel = cos.currency == "shells" ? "灵贝" : "灵玉";
                string shareTag = cos.shared_for_table ? "【全桌共享】" : "";
                var txt = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont,
                    $"{cos.title} {shareTag}   ·   明码直购：{cos.price:N0} {curLabel}   ·   战力+{cos.combat_bonus}（{cos.stat_bonus}）\n{cos.description}",
                    17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.66f, 1f);
                txt.rectTransform.offsetMin = new Vector2(120f, 14f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -14f);

                var captured = cos;
                // Social Fission: Gift pure cosmetic to a friend
                BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "secondary", "赠好友",
                    new Vector2(0.75f, 0.5f), Vector2.zero, () => OpenGiftCosmeticModal(prof, captured, curLabel), 0.54f);

                if (!owned)
                {
                    BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "primary", $"直购 {cos.price}{curLabel}",
                        new Vector2(0.90f, 0.5f), Vector2.zero, () =>
                        {
                            BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "纯外观明码直购",
                                $"消耗 {captured.price:N0} {curLabel} 直接购买「{captured.title}」？\n承诺：combat_bonus == {captured.combat_bonus}，绝无抽卡。", () =>
                                {
                                    _host.StartCoroutine(_metaApi.BuyCosmetic(prof.player_id, captured.id, r =>
                                        HandleProfileReply(r, r?.message ?? $"已购买并佩戴「{captured.title}」！", () => OpenShopPanel("cosmetics")),
                                        e => _toast(e)));
                                }, "确认直购");
                        }, 0.58f);
                }
                else
                {
                    BuyuUiToolkit.CreateRegisteredButton(row, _catalog, equipped ? "secondary" : "primary",
                        equipped ? "卸下" : "佩戴",
                        new Vector2(0.90f, 0.5f), Vector2.zero, () =>
                        {
                            string nextId = equipped ? "" : captured.id;
                            _host.StartCoroutine(_metaApi.EquipCosmetic(prof.player_id, captured.slot, nextId, r =>
                                HandleProfileReply(r, r?.message ?? "外观状态已更新！", () => OpenShopPanel("cosmetics")),
                                e => _toast(e)));
                        }, 0.58f);
                }
            }
        }

        private void OpenGiftCosmeticModal(PlayerProfileDto prof, CosmeticItemDto cos, string curLabel)
        {
            CloseSubModal();
            _activeSubModal = BuyuUiToolkit.CreateModalWindow(_overlayRoot, _catalog, $"好友赠礼 · {cos.title}", false, CloseSubModal, out var body);
            FocusFirstSelectable(_activeSubModal);

            ulong defaultFriend = (prof.friend_ids != null && prof.friend_ids.Count > 0)
                ? prof.friend_ids[0]
                : (prof.player_id == 10001 ? 10002UL : 10001UL);

            var desc = BuyuUiToolkit.CreateText(body, "GiftDesc", _catalog.PrimaryFont,
                $"消耗 {cos.price:N0} {curLabel} 向好友赠送纯外观「{cos.title}」（0 数值加成，不破坏公平）\n好友将自动解锁入库并收到飞书贺礼邮件：",
                20, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            desc.rectTransform.anchorMin = desc.rectTransform.anchorMax = new Vector2(0.5f, 0.74f);
            desc.rectTransform.sizeDelta = new Vector2(640f, 84f);

            var friendInput = BuyuUiToolkit.CreateInputField(body, _catalog, "输入受赠好友 ID", defaultFriend.ToString(),
                new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(400f, 52f), InputField.ContentType.IntegerNumber);
            var greetInput = BuyuUiToolkit.CreateInputField(body, _catalog, "新春赠礼寄语", "祝道友新春招财、同桌爆金！",
                new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(480f, 52f));

            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", $"确认赠礼 ({cos.price}{curLabel})",
                new Vector2(0.5f, 0.14f), Vector2.zero, () =>
                {
                    if (!ulong.TryParse(friendInput.text.Trim(), out ulong recipId) || recipId == 0 || recipId == prof.player_id)
                    {
                        _toast("请输入有效的其他好友 ID");
                        return;
                    }
                    string greeting = greetInput.text.Trim();
                    _host.StartCoroutine(_metaApi.GiftCosmetic(prof.player_id, recipId, cos.id, greeting, r =>
                    {
                        CloseSubModal();
                        HandleProfileReply(r, r?.message ?? $"已向好友 #{recipId} 赠出「{cos.title}」！", () => OpenShopPanel("cosmetics"));
                    }, e => _toast(e)));
                }, 0.80f);
        }

        private void RenderFairEntitlementsTab(RectTransform body, PlayerProfileDto prof)
        {
            var mon = _getMonetization?.Invoke() ?? BuyuMetaApiClient.CreateOfflineMonetizationCatalog();
            var platform = PlatformServiceRegistry.Active;
            bool hasAdFree = prof.entitlements != null && prof.entitlements.TryGetValue("ad_free_forever", out var af) && af;
            int adRem = Math.Max(0, mon.voluntary_ad_daily_cap - prof.voluntary_ad_claims_today);

            string tierSummary = platform.MonetizationTier == PlatformMonetizationTier.BuyToPlayPlusDlc
                ? $"当前端：{platform.DisplayName}（PC/主机买断制 · 零广告 · 支持内容扩展 DLC）"
                : $"当前端：{platform.DisplayName}（零强制插屏 · 纯自愿激励视频 + 一次性永久免广告特权卡）";
            var policyTxt = BuyuUiToolkit.CreateText(body, "PolicyBanner", _catalog.PrimaryFont,
                $"{tierSummary}\n{mon.policy?.summary ?? "不肝不氪不打卡 · 零数值售卖 · 零强制插屏"}",
                18, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft);
            policyTxt.rectTransform.anchorMin = new Vector2(0.03f, 0.72f);
            policyTxt.rectTransform.anchorMax = new Vector2(0.68f, 0.85f);
            policyTxt.rectTransform.offsetMin = policyTxt.rectTransform.offsetMax = Vector2.zero;

            // Voluntary rewarded bonus button (never forced; permanently skips ad if ad_free_forever owned!)
            string adBtnLabel = hasAdFree
                ? $"免广直领福礼 ({adRem}/{mon.voluntary_ad_daily_cap})"
                : platform.MonetizationTier == PlatformMonetizationTier.BuyToPlayPlusDlc
                    ? $"仙港免费福礼 ({adRem}/{mon.voluntary_ad_daily_cap})"
                    : $"自愿激励领福礼 ({adRem}/{mon.voluntary_ad_daily_cap})";
            var adBtn = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, adRem > 0 ? "primary" : "secondary", adBtnLabel,
                new Vector2(0.84f, 0.78f), Vector2.zero, () =>
                {
                    if (hasAdFree || platform.MonetizationTier == PlatformMonetizationTier.BuyToPlayPlusDlc)
                    {
                        _host.StartCoroutine(_metaApi.ClaimVoluntaryAdReward(prof.player_id, "shop_fair_tab", r =>
                            HandleProfileReply(r, r?.message ?? "福礼已到账！", () => OpenShopPanel("fair")), e => _toast(e)));
                    }
                    else
                    {
                        platform.ShowVoluntaryRewardedAd("shop_fair_tab", (ok, _) =>
                        {
                            if (!ok) { _toast("未完成激励视频，未发放奖励"); return; }
                            _host.StartCoroutine(_metaApi.ClaimVoluntaryAdReward(prof.player_id, "shop_fair_tab", r =>
                                HandleProfileReply(r, r?.message ?? "自愿激励福礼已到账！", () => OpenShopPanel("fair")), e => _toast(e)));
                        });
                    }
                }, 0.64f);
            adBtn.Interactable = adRem > 0;

            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.70f), Vector2.zero, Vector2.zero);
            foreach (var offer in mon.entitlements)
            {
                bool owned = prof.entitlements != null && prof.entitlements.TryGetValue(offer.id, out var o) && o;
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 108f);
                var icon = BuyuUiToolkit.CreateImage(row, "OfferIcon", _catalog.LoadSprite(offer.icon_id));
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(66f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(74f, 74f);

                string scopeTag = offer.tier_scope == "minigame_web" ? "【小游戏/网页推荐】"
                    : offer.tier_scope == "pc_console_dlc" ? "【PC/主机 DLC】" : "【全端永不过期】";
                var txt = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont,
                    $"{offer.title} {scopeTag}   ·   {offer.price_display}\n{offer.description}",
                    19, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.75f, 1f);
                txt.rectTransform.offsetMin = new Vector2(120f, 6f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -6f);

                var captured = offer;
                var btn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, owned ? "secondary" : "primary",
                    owned ? "已永久拥有" : "解锁权益",
                    new Vector2(0.89f, 0.5f), Vector2.zero, () =>
                    {
                        BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, captured.title,
                            $"确认通过 {platform.DisplayName} 解锁「{captured.title}」（{captured.price_display}，永不过期、0 数值破坏）？", () =>
                            {
                                platform.RequestEntitlementPurchase(captured.id, (ok, _) =>
                                {
                                    if (!ok) { _toast("已取消操作"); return; }
                                    _host.StartCoroutine(_metaApi.UnlockEntitlement(prof.player_id, captured.id,
                                        platform.Channel.ToString(),
                                        r => HandleProfileReply(r, r?.message ?? $"已永久激活「{captured.title}」！", () => OpenShopPanel("fair")),
                                        e => _toast(e)));
                                });
                            }, "确认解锁");
                    }, 0.62f);
                btn.Interactable = !owned;
            }
        }

        // ==================== 20-mail ====================
        public void OpenMailPanel()
        {
            OpenWindow("仙港飞书邮件", true, out var body);
            var prof = _getProfile();
            if (prof.mails == null || prof.mails.Count == 0)
            {
                BuyuUiToolkit.CreateEmptyState(body, _catalog, "icons/mail", "暂无新邮件。参与同桌 Boss 共斗后，分红将自动发至此信箱！");
                return;
            }

            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, 0.14f), Vector2.one, Vector2.zero, Vector2.zero);
            bool hasUnclaimed = false;
            foreach (var m in prof.mails)
            {
                if (!m.claimed) hasUnclaimed = true;
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 108f);
                var icon = BuyuUiToolkit.CreateImage(row, "Icon", _catalog.LoadSprite(m.claimed ? "icons/check" : "icons/mail"));
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(62f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(62f, 62f);

                var txt = BuyuUiToolkit.CreateText(row, "Body", _catalog.PrimaryFont,
                    $"{m.title}\n{m.body}\n附件：+{m.reward_coins:N0}灵币 +{m.reward_shards}碎片 +{m.reward_shells}灵贝", 18, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.75f, 1f);
                txt.rectTransform.offsetMin = new Vector2(114f, 6f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -6f);

                ulong mid = m.mail_id;
                var btn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, m.claimed ? "secondary" : "primary",
                    m.claimed ? "已领" : "领取", new Vector2(0.89f, 0.5f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimMail(prof.player_id, mid, r =>
                            HandleProfileReply(r, "邮件附件已领取！", OpenMailPanel), e => _toast(e)));
                    }, 0.60f);
                btn.Interactable = !m.claimed;
            }

            var claimAll = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "一键领取全部附件",
                new Vector2(0.5f, 0.06f), Vector2.zero, () =>
                {
                    _host.StartCoroutine(_metaApi.ClaimMail(prof.player_id, 0, r =>
                        HandleProfileReply(r, "全部邮件附件已领完！", OpenMailPanel), e => _toast(e)));
                }, 0.80f);
            claimAll.Interactable = hasUnclaimed;
        }

        // ==================== 21-friends ====================
        public void OpenFriendsPanel()
        {
            OpenWindow("道友与同桌组队", true, out var body);
            var prof = _getProfile();

            // Real Friend ID input + quick dev friend suggestion
            ulong suggestedId = prof.player_id == 10001 ? 10002UL : 10001UL;
            var idInput = BuyuUiToolkit.CreateInputField(body, _catalog, $"输入道友 ID (如 {suggestedId})", suggestedId.ToString(),
                new Vector2(0.32f, 0.93f), Vector2.zero, new Vector2(360f, 52f), InputField.ContentType.IntegerNumber);
            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "添加道友",
                new Vector2(0.68f, 0.93f), Vector2.zero, () =>
                {
                    if (!ulong.TryParse(idInput.text.Trim(), out ulong fid) || fid == 0 || fid == prof.player_id)
                    {
                        _toast("请输入有效的其他道友 ID");
                        return;
                    }
                    _host.StartCoroutine(_metaApi.AddFriend(prof.player_id, fid, r =>
                    {
                        _toast($"已添加道友 #{fid}！");
                        OpenFriendsPanel();
                    }, e => _toast(e)));
                }, 0.72f);

            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.84f), Vector2.zero, Vector2.zero);
            _host.StartCoroutine(_metaApi.ListFriends(prof.player_id, resp =>
            {
                if (list == null) return;
                if (resp?.friends == null || resp.friends.Count == 0)
                {
                    BuyuUiToolkit.CreateEmptyState(body, _catalog, "icons/friend", "暂无好友，点击上方按钮添加同桌道友，在线时可一键跟随进同一张渔桌！");
                    return;
                }
                foreach (var f in resp.friends)
                {
                    var row = BuyuUiToolkit.CreateListRow(list, _catalog, 96f);
                    var pImg = BuyuUiToolkit.CreateImage(row, "Portrait", _catalog.LoadSprite(_catalog.GetPortraitId(f.portrait_index)));
                    pImg.preserveAspect = true;
                    pImg.rectTransform.anchorMin = pImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    pImg.rectTransform.anchoredPosition = new Vector2(62f, 0f);
                    pImg.rectTransform.sizeDelta = new Vector2(66f, 66f);

                    string status = f.online && f.room_id > 0
                        ? $"在线捕鱼中 · 房间 #{f.room_id}（可一键同桌！）"
                        : (f.online ? "在线 · 仙港大厅" : "离线");
                    var txt = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont, $"{f.display_name} (#{f.player_id})\n{status}", 21, BuyuUiToolkit.DarkInk);
                    txt.rectTransform.anchorMin = Vector2.zero;
                    txt.rectTransform.anchorMax = new Vector2(0.72f, 1f);
                    txt.rectTransform.offsetMin = new Vector2(114f, 8f);
                    txt.rectTransform.offsetMax = new Vector2(-10f, -8f);

                    if (f.online && f.room_id > 0)
                    {
                        ulong rid = f.room_id;
                        var sea = (DomainSeaZone)Math.Max(1u, f.sea_zone);
                        BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "primary", "一键跟桌",
                            new Vector2(0.88f, 0.5f), Vector2.zero, () => { CloseAll(); _enterSeaOnline(sea, rid); }, 0.62f);
                    }
                }
            }, e => BuyuUiToolkit.CreateEmptyState(body, _catalog, "icons/friend", $"暂未连接服务器 ({e})")));
        }

        // ==================== 22-ranking ====================
        public void OpenRankingPanel(string tab = "coins")
        {
            OpenWindow("灵海仙渔排行榜", true, out var body);
            var t1 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "灵币财富榜",
                new Vector2(0.14f, 0.93f), Vector2.zero, () => OpenRankingPanel("coins"), 0.68f);
            t1.Selected = tab == "coins";
            var t2 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "捕鱼战绩榜",
                new Vector2(0.38f, 0.93f), Vector2.zero, () => OpenRankingPanel("captures"), 0.68f);
            t2.Selected = tab == "captures";
            var t3 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "单次爆金榜",
                new Vector2(0.62f, 0.93f), Vector2.zero, () => OpenRankingPanel("biggest"), 0.68f);
            t3.Selected = tab == "biggest";
            var t4 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "赛事段位榜",
                new Vector2(0.86f, 0.93f), Vector2.zero, () => OpenRankingPanel("tournament"), 0.68f);
            t4.Selected = tab == "tournament";

            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.84f), Vector2.zero, Vector2.zero);
            _host.StartCoroutine(_metaApi.GetRanking(tab, resp =>
            {
                if (list == null) return;
                if (resp?.entries == null || resp.entries.Count == 0)
                {
                    BuyuUiToolkit.CreateEmptyState(body, _catalog, "icons/rank", "排行榜虚位以待，快去捕鱼或参加公平晋级赛登顶！");
                    return;
                }
                foreach (var e in resp.entries)
                {
                    var row = BuyuUiToolkit.CreateListRow(list, _catalog, 88f);
                    if (e.rank <= 3)
                    {
                        string medal = e.rank == 1 ? "ornaments/medal-gold" : e.rank == 2 ? "ornaments/medal-silver" : "ornaments/medal-bronze";
                        var mImg = BuyuUiToolkit.CreateImage(row, "Medal", _catalog.LoadSprite(medal));
                        mImg.rectTransform.anchorMin = mImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                        mImg.rectTransform.anchoredPosition = new Vector2(56f, 0f);
                        mImg.rectTransform.sizeDelta = new Vector2(56f, 56f);
                    }
                    else
                    {
                        var rTxt = BuyuUiToolkit.CreateText(row, "RankNum", _catalog.PrimaryFont, $"#{e.rank}", 24, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                        rTxt.rectTransform.anchorMin = rTxt.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                        rTxt.rectTransform.anchoredPosition = new Vector2(56f, 0f);
                        rTxt.rectTransform.sizeDelta = new Vector2(64f, 40f);
                    }

                    var pImg = BuyuUiToolkit.CreateImage(row, "Portrait", _catalog.LoadSprite(_catalog.GetPortraitId(e.portrait_index)));
                    pImg.preserveAspect = true;
                    pImg.rectTransform.anchorMin = pImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    pImg.rectTransform.anchoredPosition = new Vector2(126f, 0f);
                    pImg.rectTransform.sizeDelta = new Vector2(58f, 58f);

                    string unit = tab == "captures" ? " 条" : tab == "tournament" ? " 段位分" : " 灵币";
                    var info = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont,
                        $"{e.display_name} (#{e.player_id})        {e.score:N0}{unit}", 23, BuyuUiToolkit.DarkInk);
                    info.rectTransform.anchorMin = Vector2.zero;
                    info.rectTransform.anchorMax = Vector2.one;
                    info.rectTransform.offsetMin = new Vector2(178f, 8f);
                    info.rectTransform.offsetMax = new Vector2(-24f, -8f);
                }
            }, err => BuyuUiToolkit.CreateEmptyState(body, _catalog, "icons/rank", $"离线模式无法拉取全服排行 ({err})")));
        }

        // ==================== Tournament Hall & Permanent Career Tier Ladder ====================
        public void OpenTournamentPanel(bool tierLadderTab = false)
        {
            OpenWindow(tierLadderTab ? "仙渔永久段位 · 永不掉段" : "灵海公平晋级大奖赛", true, out var body);
            var t1 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "公平晋级杯赛",
                new Vector2(0.32f, 0.93f), Vector2.zero, () => OpenTournamentPanel(false), 0.78f);
            t1.Selected = !tierLadderTab;
            var t2 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "永久段位晋升",
                new Vector2(0.68f, 0.93f), Vector2.zero, () => OpenTournamentPanel(true), 0.78f);
            t2.Selected = tierLadderTab;

            var prof = _getProfile();
            var catalogDto = _getTournament?.Invoke() ?? BuyuMetaApiClient.CreateOfflineTournamentCatalog();

            // Header summary with Trophy Emblem + Player's permanent non-demoting tier
            var cupImg = BuyuUiToolkit.CreateImage(body, "CupIcon", _catalog.LoadSprite(BuyuArtCatalog.IconTournamentCup));
            cupImg.preserveAspect = true;
            cupImg.rectTransform.anchorMin = cupImg.rectTransform.anchorMax = new Vector2(0.08f, 0.77f);
            cupImg.rectTransform.sizeDelta = new Vector2(96f, 96f);

            string tierName = string.IsNullOrEmpty(prof.tournament_tier_name) ? "灵海新秀" : prof.tournament_tier_name;
            var hdr = BuyuUiToolkit.CreateText(body, "TournamentHdr", _catalog.PrimaryFont,
                $"当前段位：【{tierName}】({prof.tournament_points} 积分 · 永不清零/不掉段)   ·   夺冠 {prof.tournament_wins} 次   ·   参赛 {prof.tournament_played} 场\n" +
                $"{catalogDto.fair_rule_summary}",
                18, BuyuUiToolkit.DarkInk);
            hdr.rectTransform.anchorMin = new Vector2(0.16f, 0.68f);
            hdr.rectTransform.anchorMax = new Vector2(0.97f, 0.85f);
            hdr.rectTransform.offsetMin = hdr.rectTransform.offsetMax = Vector2.zero;

            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.66f), Vector2.zero, Vector2.zero);

            if (tierLadderTab)
            {
                foreach (var tier in catalogDto.tiers)
                {
                    bool reached = prof.tournament_points >= tier.required_points;
                    var row = BuyuUiToolkit.CreateListRow(list, _catalog, 92f);
                    var badge = BuyuUiToolkit.CreateImage(row, "TierIcon",
                        _catalog.LoadSprite(reached ? BuyuArtCatalog.BadgeTournamentAdvance : "icons/lock"));
                    badge.preserveAspect = true;
                    badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    badge.rectTransform.anchoredPosition = new Vector2(60f, 0f);
                    badge.rectTransform.sizeDelta = new Vector2(64f, 64f);

                    string extraTitle = string.IsNullOrEmpty(tier.reward_cosmetic_id) ? "" : " + 永久称号「灵海渔圣」";
                    string gift = tier.reward_coins > 0 ? $"升段贺礼：+{tier.reward_coins:N0} 灵币 +{tier.reward_shards} 碎片{extraTitle}" : "初始起点段位";
                    string stLabel = reached ? "【已永久达成】" : $"还差 {tier.required_points - prof.tournament_points} 赛事积分";
                    var txt = BuyuUiToolkit.CreateText(row, "TierInfo", _catalog.PrimaryFont,
                        $"Lv.{tier.tier} 【{tier.name}】  (需 {tier.required_points} 分)   {stLabel}\n{gift}",
                        19, BuyuUiToolkit.DarkInk);
                    txt.rectTransform.anchorMin = Vector2.zero;
                    txt.rectTransform.anchorMax = Vector2.one;
                    txt.rectTransform.offsetMin = new Vector2(114f, 6f);
                    txt.rectTransform.offsetMax = new Vector2(-24f, -6f);
                }
                return;
            }

            foreach (var cup in catalogDto.cups)
            {
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 126f);
                var icon = BuyuUiToolkit.CreateImage(row, "Cup", _catalog.LoadSprite(string.IsNullOrEmpty(cup.icon_id) ? BuyuArtCatalog.IconTournamentCup : cup.icon_id));
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(68f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(82f, 82f);

                string entryTag = cup.entry_fee_coins <= 0 ? "免费报名" : $"报名 {cup.entry_fee_coins:N0} 灵币";
                var info = BuyuUiToolkit.CreateText(row, "CupInfo", _catalog.PrimaryFont,
                    $"{cup.title}  【{entryTag} · 全员 {cup.fair_chips_per_round:N0} 公平筹码】\n" +
                    $"{cup.description}\n" +
                    $"总冠军奖：+{cup.champion_coins:N0}灵币 +{cup.champion_shards}碎片 +{cup.champion_shells}灵贝 +{cup.champion_tier_points}段位分",
                    18, BuyuUiToolkit.DarkInk);
                info.rectTransform.anchorMin = Vector2.zero;
                info.rectTransform.anchorMax = new Vector2(0.76f, 1f);
                info.rectTransform.offsetMin = new Vector2(126f, 6f);
                info.rectTransform.offsetMax = new Vector2(-10f, -6f);

                string cid = cup.id;
                BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "primary", "报名秒开赛",
                    new Vector2(0.89f, 0.5f), Vector2.zero, () =>
                    {
                        CloseAll();
                        _enterTournamentOnline?.Invoke(cid);
                    }, 0.64f);
            }
        }

        // ==================== 23-profile ====================
        public void OpenProfilePanel(string heroTab = null)
        {
            OpenWindow("道友资料与护法名将", true, out var body);
            var prof = _getProfile();

            bool isClassics = _catalog.TryGetClassicsHero(prof.portrait_index, out var activeHero);
            if (string.IsNullOrEmpty(heroTab))
                heroTab = isClassics ? activeHero.Faction : "三国";

            // Left showcase: full-body hero (1024x1024) or animated Dao Child + Guardian Ability Icon!
            if (isClassics)
            {
                var heroGo = new GameObject("ClassicsHeroPreview", typeof(RectTransform), typeof(Image), typeof(BuyuHeroIdleBob));
                heroGo.transform.SetParent(body, false);
                var heroImg = heroGo.GetComponent<Image>();
                heroImg.sprite = _catalog.LoadSprite(activeHero.AssetId);
                heroImg.preserveAspect = true;
                heroImg.raycastTarget = false;
                heroImg.rectTransform.anchorMin = heroImg.rectTransform.anchorMax = new Vector2(0.17f, 0.56f);
                heroImg.rectTransform.sizeDelta = new Vector2(340f, 340f);
            }
            else
            {
                var daoGo = new GameObject("DaoFullAnim", typeof(RectTransform), typeof(Image));
                daoGo.transform.SetParent(body, false);
                var dao = daoGo.GetComponent<Image>();
                dao.preserveAspect = true;
                dao.raycastTarget = false;
                dao.rectTransform.anchorMin = dao.rectTransform.anchorMax = new Vector2(0.17f, 0.58f);
                dao.rectTransform.sizeDelta = new Vector2(250f, 380f);
                var daoPlayer = daoGo.AddComponent<BuyuClipPlayer>();
                daoPlayer.Target = dao;
                daoPlayer.SetClip(_catalog.GetClip("dao-child/idle"), autoPlay: true);
            }

            // Dedicated 416x416 Guardian Ability Icon + active blessing description below standing hero
            var abIcon = BuyuUiToolkit.CreateImage(body, "ActiveAbilityIcon", _catalog.LoadSprite(_catalog.GetAbilityIconId(prof.portrait_index)));
            abIcon.preserveAspect = true;
            abIcon.rectTransform.anchorMin = abIcon.rectTransform.anchorMax = new Vector2(0.06f, 0.14f);
            abIcon.rectTransform.sizeDelta = new Vector2(74f, 74f);

            string blessingLine = isClassics
                ? $"【{activeHero.Name} · {activeHero.BlessingName}】\n{activeHero.BlessingDesc}"
                : "【青云渔仙 · 聚气仙缘】\n捕鱼仙气蓄力 +20%，更快点燃狂暴";
            var heroBadge = BuyuUiToolkit.CreateText(body, "HeroBlessing", _catalog.PrimaryFont, blessingLine, 17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft);
            heroBadge.rectTransform.anchorMin = heroBadge.rectTransform.anchorMax = new Vector2(0.22f, 0.14f);
            heroBadge.rectTransform.sizeDelta = new Vector2(260f, 92f);

            int discovered = prof.encyclopedia != null ? prof.encyclopedia.Count : 0;
            int unlockedCannons = prof.cannons != null ? prof.cannons.Count(c => c.unlocked) : 1;
            var stats = BuyuUiToolkit.CreateText(body, "Stats", _catalog.PrimaryFont,
                $"道号：{prof.display_name}   (ID: {prof.player_id})   ·   图鉴：{discovered}/36   ·   仙炮：{unlockedCannons}/6\n" +
                $"灵币：{prof.coins:N0}   ·   灵玉：{prof.jade:N0}   ·   碎片：{prof.shards}   ·   灵贝：{prof.shells}\n" +
                $"生涯捕鱼：{prof.total_caught} 条   ·   Boss 击杀：{prof.boss_kills} 次   ·   最高爆金：{prof.biggest_catch:N0}",
                19, BuyuUiToolkit.DarkInk);
            stats.rectTransform.anchorMin = new Vector2(0.35f, 0.72f);
            stats.rectTransform.anchorMax = new Vector2(0.98f, 0.98f);
            stats.rectTransform.offsetMin = stats.rectTransform.offsetMax = Vector2.zero;

            var nameInput = BuyuUiToolkit.CreateInputField(body, _catalog, "输入新道号 (最多12字)", prof.display_name,
                new Vector2(0.53f, 0.63f), Vector2.zero, new Vector2(340f, 48f));
            nameInput.characterLimit = 12;
            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "修改道号",
                new Vector2(0.82f, 0.63f), Vector2.zero, () =>
                {
                    string nextName = nameInput.text.Trim();
                    if (string.IsNullOrEmpty(nextName)) { _toast("道号不能为空"); return; }
                    string keepTab = heroTab;
                    _host.StartCoroutine(_metaApi.UpdateProfile(prof.player_id, nextName, prof.portrait_index, r =>
                        HandleProfileReply(r, $"道号已更新为「{nextName}」！", () => OpenProfilePanel(keepTab)), _ =>
                        {
                            prof.display_name = nextName;
                            _setProfile(prof);
                            OpenProfilePanel(keepTab);
                        }));
                }, 0.64f);

            // 4-Faction Hero Roster Tabs: 三国 / 水浒 / 西游 / 仙港渔仙
            string[] factions = { "三国", "水浒", "西游", "仙港" };
            string[] tabLabels = { "三国名将", "水浒好汉", "西游仙将", "仙港渔仙" };
            for (int t = 0; t < factions.Length; t++)
            {
                string fKey = factions[t];
                var tabBtn = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", tabLabels[t],
                    new Vector2(0.43f + t * 0.16f, 0.51f), Vector2.zero, () => OpenProfilePanel(fKey), 0.66f);
                tabBtn.Selected = string.Equals(heroTab, fKey, StringComparison.Ordinal);
            }

            if (string.Equals(heroTab, "仙港", StringComparison.Ordinal))
            {
                for (uint i = 0; i < 6; i++)
                {
                    uint pidx = i;
                    var slotGo = new GameObject($"Avatar_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                    slotGo.transform.SetParent(body, false);
                    var frame = slotGo.GetComponent<Image>();
                    frame.sprite = _catalog.LoadSprite(prof.portrait_index == pidx ? "ui/hud/slot-selected" : "ui/hud/slot-normal");
                    var rt = frame.rectTransform;
                    int col = (int)(i % 3);
                    int row = (int)(i / 3);
                    rt.anchorMin = rt.anchorMax = new Vector2(0.47f + col * 0.19f, 0.34f - row * 0.20f);
                    rt.sizeDelta = new Vector2(118f, 118f);

                    var face = BuyuUiToolkit.CreateImage(rt, "Face", _catalog.LoadSprite(_catalog.GetPortraitId(pidx)));
                    face.preserveAspect = true;
                    face.rectTransform.anchorMin = face.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    face.rectTransform.sizeDelta = new Vector2(92f, 92f);

                    slotGo.GetComponent<Button>().onClick.AddListener(() =>
                    {
                        _host.StartCoroutine(_metaApi.UpdateProfile(prof.player_id, prof.display_name, pidx, r =>
                            HandleProfileReply(r, "已切换仙港渔仙！神通【聚气仙缘】生效", () => OpenProfilePanel("仙港")), _ =>
                            {
                                prof.portrait_index = pidx;
                                _setProfile(prof);
                                OpenProfilePanel("仙港");
                            }));
                    });
                }
                return;
            }

            // Show the 3 Daoist Q-style Classical Heroes of the active faction with dedicated 512x512 Portrait + 416x416 Ability Icon!
            var list = _catalog.ClassicsHeroes.Where(h => string.Equals(h.Faction, heroTab, StringComparison.Ordinal)).ToList();
            for (int i = 0; i < list.Count; i++)
            {
                var h = list[i];
                uint pidx = h.PortraitIndex;
                var cardGo = new GameObject($"HeroCard_{h.Name}", typeof(RectTransform), typeof(Image), typeof(Button));
                cardGo.transform.SetParent(body, false);
                var frame = cardGo.GetComponent<Image>();
                frame.sprite = _catalog.LoadSprite("ui/panels/list-row");
                BuyuUiToolkit.ApplySlicedHeightScale(frame, 88f);
                frame.color = prof.portrait_index == pidx ? new Color(1f, 0.96f, 0.80f, 1f) : Color.white;
                var rt = frame.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.665f, 0.37f - i * 0.145f);
                rt.sizeDelta = new Vector2(690f, 88f);

                var face = BuyuUiToolkit.CreateImage(rt, "HeroPortrait", _catalog.LoadSprite(h.PortraitAssetId));
                face.preserveAspect = true;
                face.rectTransform.anchorMin = face.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                face.rectTransform.anchoredPosition = new Vector2(52f, 0f);
                face.rectTransform.sizeDelta = new Vector2(72f, 72f);

                var hLbl = BuyuUiToolkit.CreateText(rt, "HeroLabel", _catalog.PrimaryFont,
                    $"{h.Name}（{h.Title}）  ·  神通【{h.BlessingName}】\n{h.BlessingDesc}", 17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft);
                hLbl.rectTransform.anchorMin = Vector2.zero;
                hLbl.rectTransform.anchorMax = Vector2.one;
                hLbl.rectTransform.offsetMin = new Vector2(102f, 6f);
                hLbl.rectTransform.offsetMax = new Vector2(-92f, -6f);

                var abilityIcon = BuyuUiToolkit.CreateImage(rt, "AbilityIcon", _catalog.LoadSprite(h.AbilityIconId));
                abilityIcon.preserveAspect = true;
                abilityIcon.rectTransform.anchorMin = abilityIcon.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                abilityIcon.rectTransform.anchoredPosition = new Vector2(-48f, 0f);
                abilityIcon.rectTransform.sizeDelta = new Vector2(64f, 64f);

                string heroName = h.Name;
                string heroBless = h.BlessingDesc;
                string keepTab = heroTab;
                cardGo.GetComponent<Button>().onClick.AddListener(() =>
                {
                    _host.StartCoroutine(_metaApi.UpdateProfile(prof.player_id, prof.display_name, pidx, r =>
                        HandleProfileReply(r, $"护法名将已切换为【{heroName}】！\n神通生效：{heroBless}", () => OpenProfilePanel(keepTab)), _ =>
                        {
                            prof.portrait_index = pidx;
                            _setProfile(prof);
                            OpenProfilePanel(keepTab);
                        }));
                });
            }
        }

        // ==================== 24-settings + 25-help ====================
        public void OpenSettingsPanel(bool helpTab = false)
        {
            OpenWindow(helpTab ? "玩法说明" : "系统设置", true, out var body);
            var t1 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "系统设置",
                new Vector2(0.32f, 0.93f), Vector2.zero, () => OpenSettingsPanel(false), 0.78f);
            t1.Selected = !helpTab;
            var t2 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "玩法说明",
                new Vector2(0.68f, 0.93f), Vector2.zero, () => OpenSettingsPanel(true), 0.78f);
            t2.Selected = helpTab;

            if (helpTab)
            {
                var help = BuyuUiToolkit.CreateText(body, "HelpBody", _catalog.PrimaryFont,
                    "【操作指南】\n" +
                    "1. 点击或长按海面（触屏 / 鼠标 / 空格键）即可旋转炮台并开炮，背包仙符释放冰封/雷网时自动优先免费抵扣。\n" +
                    "2. 支持 4 人同屏实时联机，全桌共享鱼潮、八卦阵型、悬赏目标与海域 Boss 共斗血池，输入房间号即可拉好友同桌。\n" +
                    "3. 【特殊功能鱼】：紫电连锁鱼一网打尽周边鱼群；灵爆震海鱼全屏冲击并破甲 Boss；招财金鱼王双倍爆金并必掉碎片；剑匣灵鱼免费掉落【贯海仙剑】超级武器！\n" +
                    "4. 【同桌合击与灵盾反震】：2~4 人同打 Boss 触发最高 1.45× 同桌合击；Boss 怒态震海预警时开启「护持灵盾」触发反震暴涨仙气与彩金！\n" +
                    "5. 【三界阵营羁绊】：同桌 2~4 人选用三国 / 水浒 / 西游同阵营护法名将，自动激活【三国齐心 / 梁山聚义 / 齐天闹海】全桌增益！\n" +
                    "6. 【贯海仙剑 · 新春大转盘 · 60 秒渔王竞速】：发射贯海仙剑满屏弹射 5 秒后触发终爆清场；击败 Boss 或金鱼王可开启新春 8 格仙缘大转盘并在海面派发同桌沾喜气红包；每 12 波开启 60 秒渔王竞速争夺金冠与奖池！\n" +
                    "7. 【公平晋级大奖赛 & 永久段位】：仙港大厅随时一键报名「青澜新秀杯 / 新春招财大奖赛 / 东海龙王大师杯」，全员等额免费赛场筹码公平竞技，3 轮晋级（海选 4 进 2 → 半决赛 4 进 2 → 东海龙宫 Boss 巅峰决赛），永久累计段位分绝不掉段不清零！",
                    20, BuyuUiToolkit.DarkInk, TextAnchor.UpperLeft);
                help.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
                help.rectTransform.anchorMax = new Vector2(0.95f, 0.82f);
                help.rectTransform.offsetMin = help.rectTransform.offsetMax = Vector2.zero;
                return;
            }

            var audio = BuyuAudioEngine.Instance;
            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.84f), Vector2.zero, Vector2.zero);
            AddSettingRow(list, "icons/music", "背景音乐（五声音阶仙海雅乐）", audio == null || audio.MusicEnabled, v => { if (audio != null) audio.MusicEnabled = v; });
            AddSettingRow(list, "icons/sound", "捕鱼与技能音效", audio == null || audio.SfxEnabled, v => { if (audio != null) audio.SfxEnabled = v; });
            AddSettingRow(list, "icons/vibration", "爆金与 Boss 震海震动反馈（移动端）", audio == null || audio.VibrationEnabled, v => { if (audio != null) audio.VibrationEnabled = v; });
            AddSettingRow(list, "icons/settings", "原生端优先 WebSocket（WebGL/微信小游戏强制 WS）", _getPreferWebSocket(), v => _setPreferWebSocket(v));
        }

        private void AddSettingRow(RectTransform list, string iconId, string title, bool initial, Action<bool> onChanged)
        {
            var row = BuyuUiToolkit.CreateListRow(list, _catalog, 92f);
            var icon = BuyuUiToolkit.CreateImage(row, "Icon", _catalog.LoadSprite(iconId));
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(60f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(56f, 56f);

            var lbl = BuyuUiToolkit.CreateText(row, "Title", _catalog.PrimaryFont, title, 23, BuyuUiToolkit.DarkInk);
            lbl.rectTransform.anchorMin = Vector2.zero;
            lbl.rectTransform.anchorMax = new Vector2(0.76f, 1f);
            lbl.rectTransform.offsetMin = new Vector2(110f, 8f);
            lbl.rectTransform.offsetMax = new Vector2(-10f, -8f);

            BuyuRegisteredControl toggle = null;
            toggle = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "toggle", string.Empty,
                new Vector2(0.89f, 0.5f), Vector2.zero, () => onChanged(toggle.Selected), 0.90f);
            toggle.Selected = initial;
        }

        // ==================== 26-settlement ====================
        public void OpenSettlementPanel(FishingLeaveTableResponse report, Action onDone)
        {
            OpenWindow("本局渔获结算", true, out var body);
            long net = report.CoinsWon - report.CoinsSpent;
            string sign = net >= 0 ? "+" : "";

            var summary = BuyuUiToolkit.CreateText(body, "Summary", _catalog.PrimaryFont,
                $"发射灵弹：{report.ShotsFired} 发   ·   总投入：{report.CoinsSpent:N0}   ·   总收益：{report.CoinsWon:N0}   ·   净盈亏：{sign}{net:N0}\n" +
                $"累计捕获：{report.TotalCaught} 条   ·   获得灵玉碎片：+{report.ShardsGained}   ·   获得灵贝：+{report.ShellsGained}   ·   当前灵币：{report.FinalCoins:N0}",
                22, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            summary.rectTransform.anchorMin = new Vector2(0f, 0.78f);
            summary.rectTransform.anchorMax = new Vector2(1f, 0.98f);
            summary.rectTransform.offsetMin = summary.rectTransform.offsetMax = Vector2.zero;

            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, 0.16f), new Vector2(1f, 0.76f), Vector2.zero, Vector2.zero);
            if (report.Catches.Count == 0)
            {
                BuyuUiToolkit.CreateEmptyState(body, _catalog, "icons/coin-pouch", "本局暂未捕获灵鱼，下次瞄准高倍鱼潮再战！");
            }
            else
            {
                foreach (var c in report.Catches)
                {
                    var row = BuyuUiToolkit.CreateListRow(list, _catalog, 80f);
                    string fishName = _catalog.GetFishDisplayName(c.SpeciesIndex, c.ActorId);
                    var txt = BuyuUiToolkit.CreateText(row, "Catch", _catalog.PrimaryFont,
                        $"#{c.SpeciesIndex:00} {fishName}     捕获 ×{c.Count}     共赢取 +{c.TotalCoins:N0} 灵币",
                        22, BuyuUiToolkit.DarkInk);
                    txt.rectTransform.anchorMin = Vector2.zero;
                    txt.rectTransform.anchorMax = Vector2.one;
                    txt.rectTransform.offsetMin = new Vector2(36f, 6f);
                    txt.rectTransform.offsetMax = new Vector2(-24f, -6f);
                }
            }

            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "返回仙港",
                new Vector2(0.5f, 0.07f), Vector2.zero, () => { CloseAll(); onDone?.Invoke(); }, 0.82f);
        }

        private void HandleProfileReply(MetaProfileResponse resp, string okMsg, Action refresh)
        {
            if (resp == null || resp.code != 0)
            {
                _toast(resp?.error ?? "操作失败");
                return;
            }
            if (resp.profile != null)
                _setProfile(resp.profile);
            BuyuAudioEngine.Instance?.PlayCoin();
            BuyuUiToolkit.ShowRewardPopup(_overlayRoot, _catalog, "操作成功", okMsg);
            refresh?.Invoke();
        }
    }
}
