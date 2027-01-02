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
using BuyuClient.Theme;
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

        public Func<GameplayRotationCatalogDto> GetRotationCatalog { get; set; }
        public ICityPackageGate CityGate { get; set; }
        public Func<int> GetCurrentSeaId { get; set; }
        public Action<ThemeId, Action> RequestTheme { get; set; }
        public Action<UiOrientation, Action> RequestOrientation { get; set; }
        public Func<string, Action, bool> RequestFeature { get; set; }
        public Action<uint> EnterRotationModeOnline { get; set; }
        public Action<DomainSeaZone, bool> CreatePrivateRoomOnline { get; set; }
        public Action<string> ApplyOfflineTableTheme { get; set; }
        public Func<ulong> GetActiveRoomId { get; set; }
        public Action<string> TriggerOfflineCelebration { get; set; }
        public Action OnOpenWorkshopAndBlitzHub { get; set; }
        public Action OnReplayInteractiveTutorial { get; set; }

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
            Transform scope = root.Find("WindowPanel/ContentArea") ?? root.Find("WindowPanel") ?? root;
            var ctrl = scope.GetComponentInChildren<BuyuRegisteredControl>(false);
            if (ctrl != null && ctrl.Interactable && ctrl.isActiveAndEnabled)
            {
                EventSystem.current.SetSelectedGameObject(ctrl.gameObject);
                return;
            }
            var sel = scope.GetComponentInChildren<Selectable>(false);
            if (sel != null && sel.IsInteractable())
                EventSystem.current.SetSelectedGameObject(sel.gameObject);
        }

        // ==================== 04-rooms (2-Column Sea Selector & Live Rooms, matching 04-rooms.png) ====================
        public void OpenRoomsPanel(DomainSeaZone initialSea = DomainSeaZone.ShallowShores)
        {
            if (RequestFeature?.Invoke("rooms", () => OpenRoomsPanel(initialSea)) == true) return;
            OpenWindow("渔场与多人房间", true, out var body);
            var seas = _catalog.PlayableSeas;
            for (int i = 0; i < seas.Count; i++)
            {
                var s = seas[i];
                var btn = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", s.Title,
                    new Vector2(0.13f + i * 0.245f, 0.94f), Vector2.zero, () => OpenRoomsPanel(s.Zone), 0.72f);
                btn.Selected = s.Zone == initialSea;
            }

            var spec = _catalog.GetSeaSpec(initialSea);

            // Left column (0..0.52): Live / quick-join room list (pre-populated with preset tables so NEVER empty!)
            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, 0.14f), new Vector2(0.52f, 0.87f), Vector2.zero, Vector2.zero, 10f);

            var presetTables = new (string title, string sub, bool priv)[]
            {
                ($"{spec.Title} · 快速公开桌（推荐）", $"倍率 {spec.MinBet}-{spec.MaxBet}x · 智能匹配 4 人同桌共斗", false),
                ($"{spec.Title} · 好友私密开黑桌", "不进路人 · 生成房号与一键直达链接邀好友", true),
                ($"{spec.Title} · 仙海 Boss 共斗专桌", $"倍率 {spec.MinBet}-{spec.MaxBet}x · 高频鱼潮与全桌悬赏", false),
            };
            var presetRows = new List<GameObject>();
            for (int i = 0; i < presetTables.Length; i++)
            {
                var p = presetTables[i];
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 104f, selected: i == 0);
                presetRows.Add(row.gameObject);

                var thumb = BuyuUiToolkit.CreateImage(row, "Thumb", _catalog.LoadSprite(_catalog.GetSeaCardPortraitId(spec.Zone)));
                thumb.preserveAspect = true;
                thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                thumb.rectTransform.anchoredPosition = new Vector2(72f, 0f);
                thumb.rectTransform.sizeDelta = new Vector2(106f, 64f);

                var info = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont, $"{p.title}\n{p.sub}", 18, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
                info.rectTransform.anchorMin = Vector2.zero;
                info.rectTransform.anchorMax = new Vector2(0.73f, 1f);
                info.rectTransform.offsetMin = new Vector2(138f, 10f);
                info.rectTransform.offsetMax = new Vector2(-8f, -10f);

                bool isPriv = p.priv;
                BuyuUiToolkit.CreateRegisteredButton(row, _catalog, isPriv ? "secondary" : "primary", isPriv ? "开私密桌" : "立即入桌",
                    new Vector2(0.86f, 0.5f), Vector2.zero, () =>
                    {
                        if (isPriv) OpenCreatePrivateRoomModal(initialSea);
                        else { CloseAll(); _enterSeaOnline(initialSea, 0); }
                    }, 0.52f);
            }

            // Right column (0.54..1.00): Scenic Sea Detail Showcase matching 04-rooms.png
            var detail = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0.54f, 0.14f), new Vector2(1f, 0.87f), Vector2.zero, Vector2.zero);

            var previewCard = BuyuUiToolkit.CreateGridCard(detail, _catalog, false);
            previewCard.anchorMin = new Vector2(0.06f, 0.45f);
            previewCard.anchorMax = new Vector2(0.94f, 0.93f);
            previewCard.offsetMin = previewCard.offsetMax = Vector2.zero;

            var seaHero = BuyuUiToolkit.CreateImage(previewCard, "SeaPreview", _catalog.LoadSprite(_catalog.GetSeaCardPortraitId(spec.Zone)));
            seaHero.preserveAspect = false;
            seaHero.rectTransform.anchorMin = new Vector2(0.04f, 0.06f);
            seaHero.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
            seaHero.rectTransform.offsetMin = seaHero.rectTransform.offsetMax = Vector2.zero;

            var seaTitle = BuyuUiToolkit.CreateText(detail, "DetailSeaTitle", _catalog.DisplayFont,
                $"{spec.Title}   ·   {spec.MinBet}-{spec.MaxBet} 倍炮", 25, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 16);
            seaTitle.rectTransform.anchorMin = new Vector2(0.07f, 0.34f);
            seaTitle.rectTransform.anchorMax = new Vector2(0.93f, 0.44f);
            seaTitle.rectTransform.offsetMin = seaTitle.rectTransform.offsetMax = Vector2.zero;

            uint recCannonIdx = Math.Min((uint)(_catalog.Database.cannons.Length - 1), (uint)initialSea);
            var recCannon = _catalog.Database.cannons[recCannonIdx];
            var med = BuyuUiToolkit.CreateItemMedallion(detail, _catalog, recCannon.barrelAssetId, 78f);
            med.anchorMin = med.anchorMax = new Vector2(0.14f, 0.23f);
            med.anchoredPosition = Vector2.zero;

            var seaDesc = BuyuUiToolkit.CreateText(detail, "DetailSeaDesc", _catalog.PrimaryFont,
                $"{spec.Subtitle}\n推荐仙炮：{recCannon.name} · 支持 4 人实时同屏合击与 Boss 振刀破绽！",
                17, BuyuUiToolkit.MutedInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
            seaDesc.rectTransform.anchorMin = new Vector2(0.26f, 0.16f);
            seaDesc.rectTransform.anchorMax = new Vector2(0.94f, 0.33f);
            seaDesc.rectTransform.offsetMin = seaDesc.rectTransform.offsetMax = Vector2.zero;

            BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "primary", $"进入{spec.Title}",
                new Vector2(0.5f, 0.08f), Vector2.zero, () => { CloseAll(); _enterSeaOnline(initialSea, 0); }, 0.72f);

            // Bottom bar: Direct Room ID input + Join + Private Room
            var roomInput = BuyuUiToolkit.CreateInputField(body, _catalog, "输入好友房号 (如 1001)", "",
                new Vector2(0.15f, 0.06f), Vector2.zero, new Vector2(310f, 52f), InputField.ContentType.IntegerNumber);
            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "secondary", "按房号入桌",
                new Vector2(0.36f, 0.06f), Vector2.zero, () =>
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
                }, 0.62f);
            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "secondary", "开好友私密桌",
                new Vector2(0.53f, 0.06f), Vector2.zero, () => OpenCreatePrivateRoomModal(initialSea), 0.58f);
            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "⚡6位码工坊/90s爽局",
                new Vector2(0.71f, 0.06f), Vector2.zero, () =>
                {
                    CloseAll();
                    OnOpenWorkshopAndBlitzHub?.Invoke();
                }, 0.58f);

            var liveStatus = BuyuUiToolkit.CreateText(body, "LiveRoomStatus", _catalog.PrimaryFont, "正在同步在线公开房间...", 15, BuyuUiToolkit.MutedInk, TextAnchor.MiddleRight);
            liveStatus.rectTransform.anchorMin = new Vector2(0.80f, 0.01f);
            liveStatus.rectTransform.anchorMax = new Vector2(0.99f, 0.11f);
            liveStatus.rectTransform.offsetMin = liveStatus.rectTransform.offsetMax = Vector2.zero;

            _host.StartCoroutine(_gatewayApi.GetRooms((uint)initialSea, resp =>
            {
                if (list == null) return;
                if (resp?.rooms == null || resp.rooms.Length == 0)
                {
                    if (liveStatus != null) liveStatus.text = "当前暂无他人开桌 · 点击上方即刻秒开新桌";
                    return;
                }
                if (liveStatus != null) liveStatus.text = $"实时在线：{resp.rooms.Length} 个公开房间";
                foreach (var go in presetRows)
                    if (go != null) UnityEngine.Object.Destroy(go);

                foreach (var r in resp.rooms)
                {
                    var row = BuyuUiToolkit.CreateListRow(list, _catalog, 96f);
                    var thumb = BuyuUiToolkit.CreateImage(row, "Thumb", _catalog.LoadSprite(_catalog.GetSeaCardPortraitId(spec.Zone)));
                    thumb.preserveAspect = true;
                    thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    thumb.rectTransform.anchoredPosition = new Vector2(72f, 0f);
                    thumb.rectTransform.sizeDelta = new Vector2(104f, 62f);

                    var info = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont,
                        $"房间 #{r.room_id} · {r.sea_name}\n在线 {r.occupied_seats}/{r.max_seats} 人 · 倍率 {r.min_bet}-{r.max_bet}x",
                        19, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
                    info.rectTransform.anchorMin = Vector2.zero;
                    info.rectTransform.anchorMax = new Vector2(0.73f, 1f);
                    info.rectTransform.offsetMin = new Vector2(136f, 8f);
                    info.rectTransform.offsetMax = new Vector2(-8f, -8f);

                    ulong rid = r.room_id;
                    bool full = r.occupied_seats >= r.max_seats;
                    var joinBtn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "primary", full ? "已满" : "加入同桌",
                        new Vector2(0.86f, 0.5f), Vector2.zero, () => { CloseAll(); _enterSeaOnline(initialSea, rid); }, 0.54f);
                    joinBtn.Interactable = !full;
                }
            },
            _ =>
            {
                if (liveStatus != null) liveStatus.text = "离线预览 · 已显示预设推荐桌（启动战斗服后自动同步实时桌）";
            }));
        }

        private void OpenCreatePrivateRoomModal(DomainSeaZone sea)
        {
            CloseSubModal();
            var spec = _catalog.GetSeaSpec(sea);
            _activeSubModal = BuyuUiToolkit.CreateModalWindow(_overlayRoot, _catalog, $"创建好友私密桌 · {spec.Title}", false, CloseSubModal, out var body);
            var desc = BuyuUiToolkit.CreateText(body, "PrivDesc", _catalog.PrimaryFont,
                "好友私密桌不会出现在公共大厅，也不会自动拼进路人。\n开桌后把房间号或一键邀请链接发给好友即可直达同桌；\n若持有轻享卡/支持者 DLC，可在桌内一键切换全桌共享主题！",
                20, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            desc.rectTransform.anchorMin = new Vector2(0.06f, 0.44f);
            desc.rectTransform.anchorMax = new Vector2(0.94f, 0.88f);
            desc.rectTransform.offsetMin = desc.rectTransform.offsetMax = Vector2.zero;

            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "开私密桌（等友时 AI 灵伴陪玩）",
                new Vector2(0.5f, 0.30f), Vector2.zero, () =>
                {
                    CloseAll();
                    if (CreatePrivateRoomOnline != null) CreatePrivateRoomOnline(sea, true);
                    else _enterSeaOnline(sea, 0);
                }, 0.80f);
            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "secondary", "开纯好友私密桌（不补 AI）",
                new Vector2(0.5f, 0.12f), Vector2.zero, () =>
                {
                    CloseAll();
                    if (CreatePrivateRoomOnline != null) CreatePrivateRoomOnline(sea, false);
                    else _enterSeaOnline(sea, 0);
                }, 0.78f);
        }

        // ==================== 06-cannons + 07-upgrade (3x2 Grid + Hero Detail Showcase, matching 06-cannons.png) ====================
        public void OpenCannonsPanel(uint selectedCannonId = 0)
        {
            if (RequestFeature?.Invoke("cannons", () => OpenCannonsPanel(selectedCannonId)) == true) return;
            OpenWindow("炮 台", true, out var body);
            var prof = _getProfile();
            uint activeId = selectedCannonId > 0 ? selectedCannonId : Math.Max(1u, prof.equipped_cannon);
            if (activeId > (uint)_catalog.Database.cannons.Length) activeId = 1u;

            // Left (0..0.54): 3x2 Full-Art 3/4-Angle Hero Cannon Grid (1:1 matching 06-cannons.png!)
            var grid = BuyuUiToolkit.CreateScrollGridContainer(body, new Vector2(0f, 0.02f), new Vector2(0.54f, 0.98f),
                new Vector2(238f, 316f), new Vector2(14f, 16f), 3);

            for (int i = 0; i < _catalog.Database.cannons.Length; i++)
            {
                var art = _catalog.Database.cannons[i];
                uint cid = (uint)(i + 1);
                var st = prof.cannons.FirstOrDefault(c => c.cannon_id == cid) ??
                         new CannonStateDto { cannon_id = cid, name = art.name, unlocked = cid == 1, level = 1 };
                bool isSel = cid == activeId;
                bool isEq = prof.equipped_cannon == cid;

                var card = BuyuUiToolkit.CreateGridCard(grid, _catalog, isSel, () => OpenCannonsPanel(cid));

                // HUGE sculpted 3/4-angle hero cannon filling upper 68% of card!
                var heroArt = BuyuUiToolkit.CreateImage(card, "CannonHero3Q", _catalog.LoadSprite(_catalog.GetCannonHeroAssetId(cid)));
                heroArt.preserveAspect = true;
                heroArt.color = st.unlocked ? Color.white : new Color(0.58f, 0.62f, 0.64f, 0.85f);
                heroArt.rectTransform.anchorMin = heroArt.rectTransform.anchorMax = new Vector2(0.5f, 0.63f);
                heroArt.rectTransform.sizeDelta = new Vector2(182f, 182f);

                if (!st.unlocked)
                {
                    var lockIc = BuyuUiToolkit.CreateImage(heroArt.rectTransform, "LockOverlay", _catalog.LoadSprite("icons/lock"));
                    lockIc.preserveAspect = true;
                    lockIc.rectTransform.anchorMin = lockIc.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    lockIc.rectTransform.sizeDelta = new Vector2(56f, 56f);
                }

                var nameLbl = BuyuUiToolkit.CreateText(card, "Name", _catalog.DisplayFont, art.name, 24, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                nameLbl.rectTransform.anchorMin = new Vector2(0.06f, 0.19f);
                nameLbl.rectTransform.anchorMax = new Vector2(0.94f, 0.31f);
                nameLbl.rectTransform.offsetMin = nameLbl.rectTransform.offsetMax = Vector2.zero;

                var statusPill = BuyuUiToolkit.CreateImage(card, "StatusPill",
                    _catalog.LoadSprite(isEq ? BuyuArtCatalog.V3TablePillJade : BuyuArtCatalog.V3RowCleanIvory));
                BuyuUiToolkit.ApplySlicedHeightScale(statusPill, 32f);
                statusPill.rectTransform.anchorMin = statusPill.rectTransform.anchorMax = new Vector2(0.5f, 0.105f);
                statusPill.rectTransform.sizeDelta = new Vector2(142f, 32f);
                string statusText = isEq ? "已装备" : (st.unlocked ? $"{st.level} 级" : "未解锁");
                var sTxt = BuyuUiToolkit.CreateText(statusPill.rectTransform, "Txt", _catalog.DisplayFont, statusText, 17,
                    isEq ? BuyuUiToolkit.LightCream : BuyuUiToolkit.MutedInk, TextAnchor.MiddleCenter);
                if (isEq) BuyuUiToolkit.AddTextShadow(sTxt, 0.80f);
                BuyuUiToolkit.StretchFull(sTxt.rectTransform);
            }

            // Right (0.56..1.00): 1:1 Hero Cannon Showcase + 4 Stat Cards + Twin Big CTAs (matching 06-cannons.png!)
            var selArt = _catalog.Database.cannons[(int)(activeId - 1)];
            var selSt = prof.cannons.FirstOrDefault(c => c.cannon_id == activeId) ??
                        new CannonStateDto { cannon_id = activeId, name = selArt.name, unlocked = activeId == 1, level = 1 };
            bool selEq = prof.equipped_cannon == activeId;

            var detail = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0.56f, 0.02f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero);

            var dTitle = BuyuUiToolkit.CreateText(detail, "DetailName", _catalog.DisplayFont, selArt.name, 36, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            dTitle.rectTransform.anchorMin = new Vector2(0.14f, 0.85f);
            dTitle.rectTransform.anchorMax = new Vector2(0.76f, 0.95f);
            dTitle.rectTransform.offsetMin = dTitle.rectTransform.offsetMax = Vector2.zero;

            var eqBadge = BuyuUiToolkit.CreateImage(detail, "HeroStatusBadge",
                _catalog.LoadSprite(selEq ? BuyuArtCatalog.V3TablePillJade : BuyuArtCatalog.V3RowCleanIvory));
            BuyuUiToolkit.ApplySlicedHeightScale(eqBadge, 36f);
            eqBadge.rectTransform.anchorMin = eqBadge.rectTransform.anchorMax = new Vector2(0.84f, 0.90f);
            eqBadge.rectTransform.sizeDelta = new Vector2(118f, 36f);
            var eqTxt = BuyuUiToolkit.CreateText(eqBadge.rectTransform, "Txt", _catalog.DisplayFont,
                selEq ? "已装备" : (selSt.unlocked ? $"Lv.{selSt.level}" : "未解锁"), 18,
                selEq ? BuyuUiToolkit.LightCream : BuyuUiToolkit.MutedInk, TextAnchor.MiddleCenter);
            if (selEq) BuyuUiToolkit.AddTextShadow(eqTxt, 0.80f);
            BuyuUiToolkit.StretchFull(eqTxt.rectTransform);

            // MASSIVE 3/4-angle hero cannon resting on luminous celadon-gold halo dais!
            var heroStage = BuyuUiToolkit.CreateHeroShowcaseBackdrop(detail, _catalog, _catalog.GetCannonHeroAssetId(activeId), 360f, 310f);
            heroStage.anchorMin = heroStage.anchorMax = new Vector2(0.5f, 0.61f);
            heroStage.anchoredPosition = Vector2.zero;

            // 4 Crisp Stat Cards (攻击力 / 射速 / 威力加成 / 碎片) matching 06-cannons.png!
            var stats = new (string icon, string label, string val)[]
            {
                ("icons/cannon",     "威力",   $"+{selSt.power_pct}%"),
                ("icons/thunder",    "射速",   $"{1.1f + activeId * 0.08f:0.0}×"),
                ("icons/net",        "范围",   $"{55 + activeId * 5}"),
                ("icons/jade-shard", "碎片",   $"{prof.shards}"),
            };
            for (int s = 0; s < stats.Length; s++)
            {
                var stCard = BuyuUiToolkit.CreateGridCard(detail, _catalog, false);
                float x0 = 0.05f + s * 0.228f;
                stCard.anchorMin = new Vector2(x0, 0.23f);
                stCard.anchorMax = new Vector2(x0 + 0.214f, 0.355f);
                stCard.offsetMin = stCard.offsetMax = Vector2.zero;

                var ic = BuyuUiToolkit.CreateImage(stCard, "Ic", _catalog.LoadSprite(stats[s].icon));
                ic.preserveAspect = true;
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.24f, 0.5f);
                ic.rectTransform.sizeDelta = new Vector2(36f, 36f);

                var l1 = BuyuUiToolkit.CreateText(stCard, "L", _catalog.PrimaryFont, stats[s].label, 15, BuyuUiToolkit.MutedInk, TextAnchor.MiddleLeft);
                l1.rectTransform.anchorMin = new Vector2(0.42f, 0.52f);
                l1.rectTransform.anchorMax = new Vector2(0.95f, 0.88f);
                l1.rectTransform.offsetMin = l1.rectTransform.offsetMax = Vector2.zero;

                var l2 = BuyuUiToolkit.CreateText(stCard, "V", _catalog.DisplayFont, stats[s].val, 22, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft);
                l2.rectTransform.anchorMin = new Vector2(0.42f, 0.12f);
                l2.rectTransform.anchorMax = new Vector2(0.95f, 0.52f);
                l2.rectTransform.offsetMin = l2.rectTransform.offsetMax = Vector2.zero;
            }

            if (!selSt.unlocked)
            {
                BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "primary", "解锁并装备",
                    new Vector2(0.5f, 0.105f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.UnlockCannon(prof.player_id, activeId, r => HandleProfileReply(r, $"已解锁并装备 {selArt.name}！", () => OpenCannonsPanel(activeId)), e => _toast(e)));
                    }, 0.84f);
            }
            else
            {
                var eqBtn = BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "primary", selEq ? "已装备" : "装 备",
                    new Vector2(0.28f, 0.105f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.UnlockCannon(prof.player_id, activeId, r => HandleProfileReply(r, $"已切换 {selArt.name}", () => OpenCannonsPanel(activeId)), _ =>
                        {
                            prof.equipped_cannon = activeId;
                            _setProfile(prof);
                            OpenCannonsPanel(activeId);
                        }));
                    }, 0.78f);
                eqBtn.Interactable = !selEq;

                BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "secondary", $"升阶 Lv.{selSt.level + 1}",
                    new Vector2(0.72f, 0.105f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.UpgradeCannon(prof.player_id, activeId, r => HandleProfileReply(r, $"{selArt.name} 升阶成功！", () => OpenCannonsPanel(activeId)), e => _toast(e)));
                    }, 0.78f);
            }
        }

        // ==================== 08-skills (HUGE Circular Orbs + Hero Halo Showcase, matching 08-skills.png 1:1) ====================
        public void OpenSkillsPanel(int selectedIdx = 0)
        {
            OpenWindow("技 能", true, out var body);
            var prof = _getProfile();
            var skills = _catalog.Skills;
            int sel = Mathf.Clamp(selectedIdx, 0, Math.Max(0, skills.Count - 1));

            string[] descs =
            {
                "全桌 4 人同步冰封鱼群 5 秒，Boss 与大鱼停止游动！",
                "释放道家雷网，连锁电击并结算多条高倍灵鱼！",
                "召唤「聚鱼灵阵」阵型鱼潮，全桌齐射大丰收！",
                "开启黄金追踪锁鱼环，炮弹穿透小鱼精准锁定！",
                "展开护持灵盾 10 秒，格挡 Boss 震海并振刀反震！",
                "激流奔涌冲击大范围鱼群，清场并重创 Boss！",
            };

            // Left Top (0..0.52, y=0.28..0.98): 3x2 HUGE Circular Skill Medallions
            var grid = BuyuUiToolkit.CreateScrollGridContainer(body, new Vector2(0f, 0.28f), new Vector2(0.52f, 0.98f),
                new Vector2(226f, 234f), new Vector2(14f, 14f), 3);

            for (int i = 0; i < skills.Count; i++)
            {
                var sk = skills[i];
                int capI = i;
                bool isSel = i == sel;
                var card = BuyuUiToolkit.CreateGridCard(grid, _catalog, isSel, () => OpenSkillsPanel(capI));

                var ring = BuyuUiToolkit.CreateImage(card, "Ring", _catalog.LoadSprite(isSel ? BuyuArtCatalog.V3HudCircleActive : BuyuArtCatalog.V3HudCircleIvory));
                ring.preserveAspect = true;
                ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.60f);
                ring.rectTransform.sizeDelta = new Vector2(152f, 152f);

                var ic = BuyuUiToolkit.CreateImage(ring.rectTransform, "Icon", _catalog.LoadSprite(sk.IconAssetId));
                ic.preserveAspect = true;
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                ic.rectTransform.sizeDelta = new Vector2(120f, 120f);

                var nameLbl = BuyuUiToolkit.CreateText(card, "Name", _catalog.DisplayFont, sk.Title, 24,
                    isSel ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                nameLbl.rectTransform.anchorMin = new Vector2(0.06f, 0.06f);
                nameLbl.rectTransform.anchorMax = new Vector2(0.94f, 0.22f);
                nameLbl.rectTransform.offsetMin = nameLbl.rectTransform.offsetMax = Vector2.zero;
            }

            // Left Bottom (0..0.52, y=0.02..0.26): Equipped Quick-Bar Strip matching 08-skills.png
            var equipBox = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0f, 0.02f), new Vector2(0.52f, 0.26f), Vector2.zero, Vector2.zero);
            var rib = BuyuUiToolkit.CreateSectionRibbon(equipBox, _catalog, "装备技能", 250f, 40f);
            rib.anchorMin = rib.anchorMax = new Vector2(0.5f, 1f);
            rib.anchoredPosition = new Vector2(0f, -6f);

            for (int i = 0; i < Math.Min(4, skills.Count); i++)
            {
                var sk = skills[i];
                int capI = i;
                var slotBtnGo = new GameObject($"QuickSkill_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                slotBtnGo.transform.SetParent(equipBox, false);
                var sBg = slotBtnGo.GetComponent<Image>();
                sBg.sprite = _catalog.LoadSprite(i == sel ? BuyuArtCatalog.V3HudCircleActive : BuyuArtCatalog.V3HudCircleIvory);
                sBg.rectTransform.anchorMin = sBg.rectTransform.anchorMax = new Vector2(0.14f + i * 0.24f, 0.44f);
                sBg.rectTransform.sizeDelta = new Vector2(82f, 82f);
                var sIc = BuyuUiToolkit.CreateImage(sBg.rectTransform, "Ic", _catalog.LoadSprite(sk.IconAssetId));
                sIc.preserveAspect = true;
                sIc.rectTransform.anchorMin = sIc.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                sIc.rectTransform.sizeDelta = new Vector2(62f, 62f);
                var sTxt = BuyuUiToolkit.CreateText(sBg.rectTransform, "Lbl", _catalog.DisplayFont, sk.Title, 17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                sTxt.rectTransform.anchorMin = sTxt.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                sTxt.rectTransform.anchoredPosition = new Vector2(0f, -15f);
                sTxt.rectTransform.sizeDelta = new Vector2(88f, 24f);
                slotBtnGo.GetComponent<Button>().onClick.AddListener(() => OpenSkillsPanel(capI));
            }

            // Right (0.54..1.00): Selected Skill Hero Showcase with Giant Halo matching 08-skills.png!
            var cur = skills[sel];
            uint bagCount = prof.bag != null && prof.bag.TryGetValue(cur.Key, out var cnt) ? cnt : 0;
            var detail = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0.54f, 0.02f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero);

            var dTitle = BuyuUiToolkit.CreateText(detail, "SkillHeroTitle", _catalog.DisplayFont, cur.Title, 40, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            dTitle.rectTransform.anchorMin = new Vector2(0.08f, 0.84f);
            dTitle.rectTransform.anchorMax = new Vector2(0.92f, 0.95f);
            dTitle.rectTransform.offsetMin = dTitle.rectTransform.offsetMax = Vector2.zero;

            var heroHalo = BuyuUiToolkit.CreateHeroShowcaseBackdrop(detail, _catalog, cur.IconAssetId, 340f, 248f);
            heroHalo.anchorMin = heroHalo.anchorMax = new Vector2(0.5f, 0.60f);
            heroHalo.anchoredPosition = Vector2.zero;

            var dDesc = BuyuUiToolkit.CreateText(detail, "SkillDesc", _catalog.DisplayFont, descs[sel % descs.Length], 23, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 16);
            dDesc.rectTransform.anchorMin = new Vector2(0.08f, 0.27f);
            dDesc.rectTransform.anchorMax = new Vector2(0.92f, 0.39f);
            dDesc.rectTransform.offsetMin = dDesc.rectTransform.offsetMax = Vector2.zero;

            var statPill = BuyuUiToolkit.CreateImage(detail, "StatPill", _catalog.LoadSprite(BuyuArtCatalog.V3RowCleanIvory));
            BuyuUiToolkit.ApplySlicedHeightScale(statPill, 60f);
            statPill.rectTransform.anchorMin = statPill.rectTransform.anchorMax = new Vector2(0.5f, 0.185f);
            statPill.rectTransform.sizeDelta = new Vector2(440f, 60f);
            var statTxt = BuyuUiToolkit.CreateText(statPill.rectTransform, "StatTxt", _catalog.DisplayFont,
                $"消耗：{cur.CostCoins} 灵币   ·   冷却 {cur.CooldownSec:0} 秒", 23, BuyuUiToolkit.InkAmber, TextAnchor.MiddleCenter);
            BuyuUiToolkit.StretchFull(statTxt.rectTransform);

            var bagPill = BuyuUiToolkit.CreateImage(detail, "BagTalismanPill", _catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade));
            BuyuUiToolkit.ApplySlicedHeightScale(bagPill, 44f);
            bagPill.rectTransform.anchorMin = bagPill.rectTransform.anchorMax = new Vector2(0.5f, 0.085f);
            bagPill.rectTransform.sizeDelta = new Vector2(410f, 44f);
            var bagTxt = BuyuUiToolkit.CreateText(bagPill.rectTransform, "BagTxt", _catalog.DisplayFont,
                bagCount > 0 ? $"背包仙符 ×{bagCount}（释放优先免费抵扣）" : "渔场技能栏一键施放 · 零氪畅玩",
                18, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextShadow(bagTxt, 0.80f);
            BuyuUiToolkit.StretchFull(bagTxt.rectTransform);
        }

        // ==================== 09-encyclopedia + 10-fish-detail (4-Col Fish Grid + Live Right Detail Card, matching 09-encyclopedia.png) ====================
        public void OpenEncyclopediaPanel(string filter = "all", uint selectedSpecies = 0)
        {
            if (RequestFeature?.Invoke("codex", () => OpenEncyclopediaPanel(filter, selectedSpecies)) == true) return;
            OpenWindow("三十六鱼图鉴", true, out var body);
            var prof = _getProfile();
            var mon = _getMonetization?.Invoke() ?? BuyuMetaApiClient.CreateOfflineMonetizationCatalog();
            int discoveredCount = prof.encyclopedia != null ? prof.encyclopedia.Values.Count(e => e != null && e.caught_count > 0) : 0;

            // Top Left: 4 Rarity Filter Tabs
            var filters = new (string key, string label)[] { ("all", "全部"), ("common", "常见"), ("rare", "珍稀"), ("boss", "传说") };
            for (int f = 0; f < filters.Length; f++)
            {
                string fk = filters[f].key;
                var tb = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", filters[f].label,
                    new Vector2(0.08f + f * 0.135f, 0.94f), Vector2.zero, () => OpenEncyclopediaPanel(fk, 0), 0.56f);
                tb.Selected = string.Equals(filter, fk, StringComparison.Ordinal);
            }

            // Top Right: Discovery Counter + Compact 3-Milestone Free Cosmetic Buttons
            var countPill = BuyuUiToolkit.CreateImage(body, "CodexCountPill", _catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade));
            BuyuUiToolkit.ApplySlicedHeightScale(countPill, 34f);
            countPill.rectTransform.anchorMin = countPill.rectTransform.anchorMax = new Vector2(0.635f, 0.94f);
            countPill.rectTransform.sizeDelta = new Vector2(168f, 34f);
            var countTxt = BuyuUiToolkit.CreateText(countPill.rectTransform, "CountTxt", _catalog.DisplayFont, $"已发现 {discoveredCount}/36", 16, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextShadow(countTxt, 0.80f);
            BuyuUiToolkit.StretchFull(countTxt.rectTransform);

            var milestones = mon.codex_milestones != null && mon.codex_milestones.Count > 0
                ? mon.codex_milestones
                : BuyuMetaApiClient.CreateOfflineMonetizationCatalog().codex_milestones;
            for (int m = 0; m < Math.Min(3, milestones.Count); m++)
            {
                var ms = milestones[m];
                bool claimed = prof.codex_milestones_claimed != null && prof.codex_milestones_claimed.Contains(ms.target_species);
                bool ready = !claimed && discoveredCount >= ms.target_species;
                string btnLabel = claimed ? $"{ms.target_species}种✓" : (ready ? $"领{ms.target_species}种礼" : $"{ms.target_species}种礼");
                int capTarget = ms.target_species;
                var capMs = ms;
                var mBtn = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, ready ? "primary" : "secondary", btnLabel,
                    new Vector2(0.755f + m * 0.095f, 0.94f), Vector2.zero, () =>
                    {
                        if (claimed) { _toast($"已领取【{capMs.title}】免费纯外观！"); return; }
                        if (!ready)
                        {
                            _toast($"再发现 {capMs.target_species - discoveredCount} 种新灵鱼即可免费领取【{capMs.title}】（0 数值永久外观 + {capMs.reward_coins:N0}灵币）！");
                            return;
                        }
                        _host.StartCoroutine(_metaApi.ClaimCodexMilestone(prof.player_id, capTarget, r =>
                        {
                            HandleProfileReply(r, r?.message ?? $"达成 {capTarget} 种图鉴里程碑，免费纯外观已入库！", () => OpenEncyclopediaPanel(filter, selectedSpecies));
                        }, e => _toast(e)));
                    }, 0.42f);
                mBtn.Selected = claimed;
            }

            // Build filtered species list
            var swims = _catalog.FishSwimClips;
            var visible = new List<(uint spIdx, ArtClip clip)>();
            for (int i = 0; i < swims.Count; i++)
            {
                uint spIdx = (uint)(i + 1);
                bool ok = filter == "all"
                    || (filter == "common" && spIdx < 20)
                    || (filter == "rare" && spIdx >= 20 && spIdx < 34)
                    || (filter == "boss" && spIdx >= 34);
                if (ok) visible.Add((spIdx, swims[i]));
            }
            if (visible.Count == 0 && swims.Count > 0) visible.Add((1u, swims[0]));

            uint activeSp = selectedSpecies > 0 && visible.Any(v => v.spIdx == selectedSpecies) ? selectedSpecies : visible[0].spIdx;

            // Left (0..0.63): 4-Column Fish Card Grid
            var grid = BuyuUiToolkit.CreateScrollGridContainer(body, new Vector2(0f, 0f), new Vector2(0.63f, 0.87f),
                new Vector2(206f, 198f), new Vector2(12f, 12f), 4);

            ArtClip selectedClip = visible[0].clip;
            foreach (var item in visible)
            {
                uint spIdx = item.spIdx;
                var clip = item.clip;
                if (spIdx == activeSp) selectedClip = clip;

                EncyclopediaEntryDto entry = null;
                prof.encyclopedia?.TryGetValue(spIdx, out entry);
                bool discovered = entry != null && entry.caught_count > 0;
                bool canClaim = discovered && !entry.claimed_first;

                var card = BuyuUiToolkit.CreateGridCard(grid, _catalog, spIdx == activeSp, () => OpenEncyclopediaPanel(filter, spIdx));

                var icon = BuyuUiToolkit.CreateImage(card, "FishThumb", BuyuArtLoader.LoadSprite(clip.frames[0]));
                icon.preserveAspect = true;
                // Keep vivid full-color silhouette (gently softened for undiscovered, never ugly black charcoal blobs!)
                icon.color = discovered ? Color.white : new Color(0.82f, 0.88f, 0.90f, 0.90f);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
                icon.rectTransform.sizeDelta = new Vector2(168f, 118f);

                string fishName = clip.name.Replace("·游动", "");
                var nameLbl = BuyuUiToolkit.CreateText(card, "FishName", _catalog.DisplayFont, fishName, 20, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 14);
                nameLbl.rectTransform.anchorMin = new Vector2(0.06f, 0.19f);
                nameLbl.rectTransform.anchorMax = new Vector2(0.94f, 0.34f);
                nameLbl.rectTransform.offsetMin = nameLbl.rectTransform.offsetMax = Vector2.zero;

                string stars = spIdx >= 34 ? "★★★" : (spIdx >= 20 ? "★★☆" : "★☆☆");
                var starLbl = BuyuUiToolkit.CreateText(card, "Stars", _catalog.DisplayFont,
                    canClaim ? "★ 领首捕奖" : stars, 18,
                    canClaim ? BuyuUiToolkit.CrimsonInk : BuyuUiToolkit.InkAmber, TextAnchor.MiddleCenter);
                starLbl.rectTransform.anchorMin = new Vector2(0.06f, 0.05f);
                starLbl.rectTransform.anchorMax = new Vector2(0.94f, 0.20f);
                starLbl.rectTransform.offsetMin = starLbl.rectTransform.offsetMax = Vector2.zero;
            }

            // Right (0.65..1.00): 1:1 Fish Hero Showcase matching 09-encyclopedia.png!
            EncyclopediaEntryDto selEntry = null;
            prof.encyclopedia?.TryGetValue(activeSp, out selEntry);
            bool selDisc = selEntry != null && selEntry.caught_count > 0;

            var detail = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0.65f, 0f), new Vector2(1f, 0.87f), Vector2.zero, Vector2.zero);

            string selName = selectedClip.name.Replace("·游动", "");
            string rarityShort = activeSp >= 34 ? "传说" : (activeSp >= 20 ? "珍稀" : "常见");
            var nameRibbon = BuyuUiToolkit.CreateSectionRibbon(detail, _catalog, selName, 310f, 52f);
            nameRibbon.anchorMin = nameRibbon.anchorMax = new Vector2(0.42f, 0.915f);
            nameRibbon.anchoredPosition = Vector2.zero;

            var rarityPill = BuyuUiToolkit.CreateImage(detail, "RarityPill", _catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade));
            BuyuUiToolkit.ApplySlicedHeightScale(rarityPill, 34f);
            rarityPill.rectTransform.anchorMin = rarityPill.rectTransform.anchorMax = new Vector2(0.84f, 0.915f);
            rarityPill.rectTransform.sizeDelta = new Vector2(88f, 34f);
            var rTxt = BuyuUiToolkit.CreateText(rarityPill.rectTransform, "Txt", _catalog.DisplayFont, rarityShort, 17, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextShadow(rTxt, 0.80f);
            BuyuUiToolkit.StretchFull(rTxt.rectTransform);

            var stageFrame = BuyuUiToolkit.CreateGridCard(detail, _catalog, false);
            stageFrame.anchorMin = new Vector2(0.06f, 0.44f);
            stageFrame.anchorMax = new Vector2(0.94f, 0.85f);
            stageFrame.offsetMin = stageFrame.offsetMax = Vector2.zero;

            var seaZone = activeSp >= 34 ? DomainSeaZone.DragonKingPalace : activeSp >= 24 ? DomainSeaZone.AbyssTrench : activeSp >= 14 ? DomainSeaZone.SpiritCoral : DomainSeaZone.ShallowShores;
            var habitatBg = BuyuUiToolkit.CreateImage(stageFrame, "HabitatBg", _catalog.LoadSprite(_catalog.GetSeaCardPortraitId(seaZone)));
            habitatBg.color = new Color(1f, 1f, 1f, 0.88f);
            habitatBg.rectTransform.anchorMin = new Vector2(0.04f, 0.06f);
            habitatBg.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
            habitatBg.rectTransform.offsetMin = habitatBg.rectTransform.offsetMax = Vector2.zero;

            var bigFish = BuyuUiToolkit.CreateImage(stageFrame, "FishBig", BuyuArtLoader.LoadSprite(selectedClip.frames[0]));
            bigFish.preserveAspect = true;
            bigFish.color = selDisc ? Color.white : new Color(0.90f, 0.95f, 0.96f, 0.96f);
            bigFish.rectTransform.anchorMin = bigFish.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            bigFish.rectTransform.sizeDelta = new Vector2(315f, 215f);

            string habitatName = activeSp >= 34 ? "东海龙宫" : activeSp >= 24 ? "玄渊深海" : activeSp >= 14 ? "灵珊瑚礁" : "青澜浅海";
            string starStr = activeSp >= 34 ? "★★★" : (activeSp >= 20 ? "★★☆" : "★☆☆");
            var infoRows = new (string k, string v, Color c)[]
            {
                ("栖息地", habitatName, BuyuUiToolkit.DarkInk),
                ("稀有度", $"{starStr}  {rarityShort}", BuyuUiToolkit.InkAmber),
                ("已捕获", selDisc ? $"{selEntry.caught_count} 次（最高 +{selEntry.best_reward:N0}）" : "0 次（首捕 +15 灵玉）", BuyuUiToolkit.JadeHighlight),
            };
            for (int r = 0; r < infoRows.Length; r++)
            {
                float yTop = 0.415f - r * 0.082f;
                var rowBg = BuyuUiToolkit.CreateImage(detail, $"InfoRow_{r}", _catalog.LoadSprite(BuyuArtCatalog.V3RowCleanIvory));
                BuyuUiToolkit.ApplySlicedHeightScale(rowBg, 44f);
                rowBg.rectTransform.anchorMin = new Vector2(0.06f, yTop - 0.072f);
                rowBg.rectTransform.anchorMax = new Vector2(0.94f, yTop);
                rowBg.rectTransform.offsetMin = rowBg.rectTransform.offsetMax = Vector2.zero;

                var kLbl = BuyuUiToolkit.CreateText(rowBg.rectTransform, "K", _catalog.DisplayFont, infoRows[r].k, 19, BuyuUiToolkit.MutedInk, TextAnchor.MiddleLeft);
                kLbl.rectTransform.anchorMin = new Vector2(0.06f, 0f);
                kLbl.rectTransform.anchorMax = new Vector2(0.34f, 1f);
                kLbl.rectTransform.offsetMin = kLbl.rectTransform.offsetMax = Vector2.zero;

                var vLbl = BuyuUiToolkit.CreateText(rowBg.rectTransform, "V", _catalog.DisplayFont, infoRows[r].v, 19, infoRows[r].c, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 13);
                vLbl.rectTransform.anchorMin = new Vector2(0.35f, 0f);
                vLbl.rectTransform.anchorMax = new Vector2(0.96f, 1f);
                vLbl.rectTransform.offsetMin = vLbl.rectTransform.offsetMax = Vector2.zero;
            }

            if (selDisc && !selEntry.claimed_first)
            {
                BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "primary", "领首捕奖 (+15玉)",
                    new Vector2(0.5f, 0.095f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimEncyclopediaFirst(prof.player_id, activeSp, r =>
                        {
                            HandleProfileReply(r, "领取图鉴首捕奖：+15 灵玉，+1500 灵币！", () => OpenEncyclopediaPanel(filter, activeSp));
                        }, e => _toast(e)));
                    }, 0.78f);
            }
            else
            {
                BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "primary", selDisc ? "已收录图鉴" : "前往捕捞",
                    new Vector2(0.5f, 0.095f), Vector2.zero, CloseAll, 0.78f);
            }
        }

        // ==================== 11-bag + 12-item-use (Top Category Tabs + Square Full-Fill Slots + Giant Hero Halo, matching 11-bag.png 1:1!) ====================
        public void OpenBagPanel(string selectedItemKey = null) => OpenBagPanelCategory("all", selectedItemKey);

        private void OpenBagPanelCategory(string category, string selectedItemKey)
        {
            if (RequestFeature?.Invoke("bag", () => OpenBagPanelCategory(category, selectedItemKey)) == true) return;
            OpenWindow("背 包", true, out var body);
            var prof = _getProfile();

            var allItems = new (string key, string cat, string title, string desc, string icon, bool usable)[]
            {
                ("coin-pouch",  "item", "灵币钱袋",   "打开立即获得 2,500 灵币，助你畅玩各海域。", "icons/coin-pouch", true),
                ("chest",       "item", "仙海宝箱",   "开启必得 6,000 灵币 + 12 灵玉碎片（绝无空箱）。", "icons/chest", true),
                ("pearl",       "mat",  "东海灵珠",   "炼化后获得 25 灵玉，可用于明码直购纯外观。", "icons/pearl", true),
                ("cannon-skin", "mat",  "仙炮流光印", "转化获得 50 灵玉碎片，用于仙炮升阶。", "icons/cannon-skin", true),
                ("jade-shard",  "mat",  "灵玉碎片",   "解锁与升阶六大仙炮的核心免费材料。", "icons/jade-shard", false),
                ("shell",       "mat",  "东海灵贝",   "在蓬莱仙市免费兑换灵海纯外观与宝箱。", "icons/shell", false),
                ("ice",         "item", "冰封仙符",   "渔场释放「冰封」技能时自动优先免费抵扣。", "icons/ice", false),
                ("thunder",     "item", "雷网仙符",   "渔场释放「雷网」技能时自动优先免费抵扣。", "icons/thunder", false),
                ("net",         "item", "金丝渔网",   "仙海捕鱼增益道具，助你稳定斩获高倍灵鱼。", "icons/net", false),
                ("key",         "item", "龙宫秘钥",   "开启得 4,500 灵币 + 20 灵玉 + 10 碎片。", "icons/key", true),
            };

            // Top Category Tabs matching 11-bag.png ("全部" / "道具" / "材料")
            var bagTabs = new (string k, string lbl)[] { ("all", "全 部"), ("item", "道 具"), ("mat", "材 料") };
            for (int t = 0; t < bagTabs.Length; t++)
            {
                string ck = bagTabs[t].k;
                var tb = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", bagTabs[t].lbl,
                    new Vector2(0.095f + t * 0.165f, 0.94f), Vector2.zero, () => OpenBagPanelCategory(ck, null), 0.64f);
                tb.Selected = string.Equals(category, ck, StringComparison.Ordinal);
            }

            var items = allItems.Where(it => category == "all" || it.cat == category).ToArray();
            if (items.Length == 0) items = allItems;

            string activeKey = selectedItemKey;
            if (string.IsNullOrEmpty(activeKey) || !items.Any(i => i.key == activeKey))
            {
                foreach (var it in items)
                {
                    if (prof.bag != null && prof.bag.TryGetValue(it.key, out var c) && c > 0)
                    {
                        activeKey = it.key;
                        break;
                    }
                }
                activeKey ??= items[0].key;
            }

            // Left (0..0.57, y=0.02..0.87): 5x3 Square Full-Fill Slots (HUGE icons + crisp corner stack count, ZERO cramped slot label!)
            var grid = BuyuUiToolkit.CreateScrollGridContainer(body, new Vector2(0f, 0.02f), new Vector2(0.57f, 0.87f),
                new Vector2(142f, 142f), new Vector2(12f, 12f), 5);

            var selItem = items[0];
            uint selCount = 0;
            for (int i = 0; i < 15; i++)
            {
                if (i < items.Length)
                {
                    var it = items[i];
                    uint count = prof.bag != null && prof.bag.TryGetValue(it.key, out var c) ? c : 0;
                    bool isSel = string.Equals(it.key, activeKey, StringComparison.Ordinal);
                    if (isSel) { selItem = it; selCount = count; }

                    var slotGo = new GameObject($"BagSlot_{it.key}", typeof(RectTransform), typeof(Image), typeof(Button));
                    slotGo.transform.SetParent(grid, false);
                    var slotBg = slotGo.GetComponent<Image>();
                    slotBg.sprite = _catalog.LoadSprite(isSel ? "ui/hud/slot-selected" : (count > 0 ? "ui/hud/slot-normal" : "ui/hud/slot-empty"));
                    slotBg.type = Image.Type.Simple;

                    var ic = BuyuUiToolkit.CreateImage(slotBg.rectTransform, "Icon", _catalog.LoadSprite(it.icon));
                    ic.preserveAspect = true;
                    ic.color = count > 0 ? Color.white : new Color(0.55f, 0.58f, 0.56f, 0.45f);
                    ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.52f);
                    ic.rectTransform.sizeDelta = new Vector2(104f, 104f);

                    if (count > 0)
                    {
                        var cTxt = BuyuUiToolkit.CreateText(slotBg.rectTransform, "Cnt", _catalog.DisplayFont, $"{count}", 24, BuyuUiToolkit.LightCream, TextAnchor.LowerRight);
                        BuyuUiToolkit.AddTextOutline(cTxt, 0.95f);
                        cTxt.rectTransform.anchorMin = new Vector2(0.30f, 0.06f);
                        cTxt.rectTransform.anchorMax = new Vector2(0.90f, 0.34f);
                        cTxt.rectTransform.offsetMin = cTxt.rectTransform.offsetMax = Vector2.zero;
                    }

                    string capKey = it.key;
                    slotGo.GetComponent<Button>().onClick.AddListener(() => OpenBagPanelCategory(category, capKey));
                }
                else
                {
                    var empty = BuyuUiToolkit.CreateImage(grid, $"EmptySlot_{i}", _catalog.LoadSprite("ui/hud/slot-empty"));
                    empty.type = Image.Type.Simple;
                }
            }

            // Right (0.59..1.00): 1:1 Hero Item Showcase matching 11-bag.png!
            var detail = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0.59f, 0.02f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);

            var heroHalo = BuyuUiToolkit.CreateHeroShowcaseBackdrop(detail, _catalog, selItem.icon, 290f, 204f);
            heroHalo.anchorMin = heroHalo.anchorMax = new Vector2(0.5f, 0.72f);
            heroHalo.anchoredPosition = Vector2.zero;

            var dTitle = BuyuUiToolkit.CreateText(detail, "ItemTitle", _catalog.DisplayFont, selItem.title, 36, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            dTitle.rectTransform.anchorMin = new Vector2(0.08f, 0.37f);
            dTitle.rectTransform.anchorMax = new Vector2(0.92f, 0.47f);
            dTitle.rectTransform.offsetMin = dTitle.rectTransform.offsetMax = Vector2.zero;

            var dDesc = BuyuUiToolkit.CreateText(detail, "ItemDesc", _catalog.PrimaryFont, selItem.desc, 20, BuyuUiToolkit.MutedInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 15);
            dDesc.rectTransform.anchorMin = new Vector2(0.08f, 0.25f);
            dDesc.rectTransform.anchorMax = new Vector2(0.92f, 0.37f);
            dDesc.rectTransform.offsetMin = dDesc.rectTransform.offsetMax = Vector2.zero;

            var dCount = BuyuUiToolkit.CreateText(detail, "ItemCount", _catalog.DisplayFont, $"数量：{selCount}", 26,
                selCount > 0 ? BuyuUiToolkit.CrimsonInk : BuyuUiToolkit.MutedInk, TextAnchor.MiddleCenter);
            dCount.rectTransform.anchorMin = new Vector2(0.08f, 0.17f);
            dCount.rectTransform.anchorMax = new Vector2(0.92f, 0.25f);
            dCount.rectTransform.offsetMin = dCount.rectTransform.offsetMax = Vector2.zero;

            if (selItem.usable)
            {
                string capK = selItem.key;
                string capT = selItem.title;
                var useBtn = BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "primary", selCount > 0 ? "使 用" : "数量不足",
                    new Vector2(0.29f, 0.095f), Vector2.zero, () =>
                    {
                        BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "道具使用", $"确认使用 1 个 {capT}？", () =>
                        {
                            _host.StartCoroutine(_metaApi.UseBagItem(prof.player_id, capK, 1, r =>
                                HandleProfileReply(r, r?.message ?? "道具使用成功", () => OpenBagPanelCategory(category, capK)), e => _toast(e)));
                        });
                    }, 0.78f);
                useBtn.Interactable = selCount > 0;

                BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "secondary", "获 取",
                    new Vector2(0.72f, 0.095f), Vector2.zero, () => OpenShopPanel("supplies"), 0.78f);
            }
            else
            {
                BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "primary", "前往商城兑换",
                    new Vector2(0.5f, 0.095f), Vector2.zero, () => OpenShopPanel("supplies"), 0.80f);
            }

            if (prof.coins < 500)
            {
                int rem = Math.Max(0, 21 - prof.relief_claims_this_week);
                var reliefBtn = BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "secondary",
                    rem > 0 ? $"灵泉救济 +3,000（剩{rem}次）" : "本周救济已领完",
                    new Vector2(0.5f, 0.02f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimDailyRelief(prof.player_id, r =>
                            HandleProfileReply(r, r?.message ?? "已领取 +3,000 救济灵币！", () => OpenBagPanelCategory(category, activeKey)), e => _toast(e)));
                    }, 0.56f);
                reliefBtn.Interactable = rem > 0;
            }
        }

        // ==================== 13-tasks + 14-achievements (Sidebar + Progress-Bar Rows & Reward Chips, matching 13-tasks-v2.png) ====================
        public void OpenTasksPanel(bool achievementsTab = false)
        {
            OpenWindow(achievementsTab ? "仙渔生涯成就" : "本周轻松目标", true, out var body);
            var prof = _getProfile();
            var items = achievementsTab ? prof.achievements : prof.daily_tasks;
            int doneCount = items != null ? items.Count(t => t.current >= t.target) : 0;
            int totalCount = items != null ? items.Count : 0;

            // Left Vertical Sidebar (0..0.20)
            var sideGo = new GameObject("TasksSidebar", typeof(RectTransform), typeof(VerticalLayoutGroup));
            sideGo.transform.SetParent(body, false);
            var sideRt = sideGo.GetComponent<RectTransform>();
            sideRt.anchorMin = new Vector2(0f, 0.52f);
            sideRt.anchorMax = new Vector2(0.20f, 0.98f);
            sideRt.offsetMin = sideRt.offsetMax = Vector2.zero;
            var sideVlg = sideGo.GetComponent<VerticalLayoutGroup>();
            sideVlg.spacing = 14f;
            sideVlg.childControlWidth = true;
            sideVlg.childControlHeight = false;
            sideVlg.childForceExpandWidth = true;
            sideVlg.childForceExpandHeight = false;
            sideVlg.padding = new RectOffset(4, 6, 8, 8);

            BuyuUiToolkit.CreateSidebarTab(sideRt, _catalog, "icons/task", "本周目标", !achievementsTab, () => OpenTasksPanel(false), 260f, 82f);
            BuyuUiToolkit.CreateSidebarTab(sideRt, _catalog, "icons/achievement", "生涯成就", achievementsTab, () => OpenTasksPanel(true), 260f, 82f);

            var summaryCard = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0f, 0.02f), new Vector2(0.20f, 0.50f), Vector2.zero, Vector2.zero);
            var daoImg = BuyuUiToolkit.CreateImage(summaryCard, "DaoCompanion", _catalog.LoadSprite("characters/portraits/fisher"));
            daoImg.preserveAspect = true;
            daoImg.rectTransform.anchorMin = daoImg.rectTransform.anchorMax = new Vector2(0.5f, 0.72f);
            daoImg.rectTransform.sizeDelta = new Vector2(118f, 118f);

            var sumTitle = BuyuUiToolkit.CreateText(summaryCard, "SumTitle", _catalog.DisplayFont,
                achievementsTab ? $"已达成 {doneCount}/{totalCount}" : $"本周进度 {doneCount}/{totalCount}", 21, BuyuUiToolkit.JadeHighlight, TextAnchor.MiddleCenter);
            sumTitle.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            sumTitle.rectTransform.anchorMax = new Vector2(0.92f, 0.48f);
            sumTitle.rectTransform.offsetMin = sumTitle.rectTransform.offsetMax = Vector2.zero;

            var sumNote = BuyuUiToolkit.CreateText(summaryCard, "SumNote", _catalog.PrimaryFont,
                achievementsTab ? "永久累计 · 随时解锁\n奖励含灵币与灵玉碎片" : "每周一 05:00 自动刷新\n有空就玩 · 不逼每日打卡",
                15, BuyuUiToolkit.MutedInk, TextAnchor.MiddleCenter);
            sumNote.rectTransform.anchorMin = new Vector2(0.08f, 0.08f);
            sumNote.rectTransform.anchorMax = new Vector2(0.92f, 0.34f);
            sumNote.rectTransform.offsetMin = sumNote.rectTransform.offsetMax = Vector2.zero;

            // Right (0.22..1.00): Task Rows with Real Progress Bars + Twin Reward Chips
            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0.22f, 0.02f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero, 12f);

            foreach (var t in items)
            {
                bool ready = !t.claimed && t.current >= t.target;
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 114f, selected: ready);

                var med = BuyuUiToolkit.CreateItemMedallion(row, _catalog, achievementsTab ? "ornaments/medal-gold" : "icons/task", 78f);
                med.anchorMin = med.anchorMax = new Vector2(0f, 0.5f);
                med.anchoredPosition = new Vector2(60f, 0f);

                var titleTxt = BuyuUiToolkit.CreateText(row, "Title", _catalog.DisplayFont, t.title, 22, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 15);
                titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.54f);
                titleTxt.rectTransform.anchorMax = new Vector2(0.46f, 0.90f);
                titleTxt.rectTransform.offsetMin = new Vector2(114f, 0f);
                titleTxt.rectTransform.offsetMax = new Vector2(-6f, 0f);

                var descTxt = BuyuUiToolkit.CreateText(row, "Desc", _catalog.PrimaryFont, t.description, 15, BuyuUiToolkit.MutedInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
                descTxt.rectTransform.anchorMin = new Vector2(0f, 0.28f);
                descTxt.rectTransform.anchorMax = new Vector2(0.46f, 0.56f);
                descTxt.rectTransform.offsetMin = new Vector2(114f, 0f);
                descTxt.rectTransform.offsetMax = new Vector2(-6f, 0f);

                // Visual progress bar + numeric readout
                var track = BuyuUiToolkit.CreateImage(row, "ProgTrack", _catalog.LoadSprite("ui/hud/progress-track"));
                BuyuUiToolkit.ApplySlicedHeightScale(track, 16f);
                track.rectTransform.anchorMin = new Vector2(0f, 0.11f);
                track.rectTransform.anchorMax = new Vector2(0.41f, 0.25f);
                track.rectTransform.offsetMin = new Vector2(114f, 0f);
                track.rectTransform.offsetMax = new Vector2(-6f, 0f);

                var fill = BuyuUiToolkit.CreateImage(track.rectTransform, "ProgFill", _catalog.LoadSprite("ui/hud/progress-fill"));
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fill.fillAmount = Mathf.Clamp01((float)Math.Min(t.current, t.target) / Math.Max(1u, t.target));
                BuyuUiToolkit.StretchFull(fill.rectTransform);

                var progLbl = BuyuUiToolkit.CreateText(row, "ProgNum", _catalog.PrimaryFont, $"{Math.Min(t.current, t.target)}/{t.target}", 15, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft);
                progLbl.rectTransform.anchorMin = new Vector2(0.42f, 0.08f);
                progLbl.rectTransform.anchorMax = new Vector2(0.53f, 0.30f);
                progLbl.rectTransform.offsetMin = progLbl.rectTransform.offsetMax = Vector2.zero;

                // Twin Reward Chips (Coins + Shards)
                var coinIc = BuyuUiToolkit.CreateImage(row, "RewCoinIc", _catalog.LoadSprite("icons/coin"));
                coinIc.preserveAspect = true;
                coinIc.rectTransform.anchorMin = coinIc.rectTransform.anchorMax = new Vector2(0.59f, 0.62f);
                coinIc.rectTransform.sizeDelta = new Vector2(46f, 46f);
                var coinLbl = BuyuUiToolkit.CreateText(row, "RewCoinTxt", _catalog.DisplayFont, $"×{t.reward_coins:N0}", 15, BuyuUiToolkit.InkAmber, TextAnchor.MiddleCenter);
                coinLbl.rectTransform.anchorMin = coinLbl.rectTransform.anchorMax = new Vector2(0.59f, 0.24f);
                coinLbl.rectTransform.sizeDelta = new Vector2(90f, 24f);

                var shardIc = BuyuUiToolkit.CreateImage(row, "RewShardIc", _catalog.LoadSprite("icons/jade-shard"));
                shardIc.preserveAspect = true;
                shardIc.rectTransform.anchorMin = shardIc.rectTransform.anchorMax = new Vector2(0.70f, 0.62f);
                shardIc.rectTransform.sizeDelta = new Vector2(44f, 44f);
                var shardLbl = BuyuUiToolkit.CreateText(row, "RewShardTxt", _catalog.DisplayFont, $"×{t.reward_shards}", 15, BuyuUiToolkit.JadeHighlight, TextAnchor.MiddleCenter);
                shardLbl.rectTransform.anchorMin = shardLbl.rectTransform.anchorMax = new Vector2(0.70f, 0.24f);
                shardLbl.rectTransform.sizeDelta = new Vector2(80f, 24f);

                string tid = t.id;
                long rewCoins = t.reward_coins;
                var btn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, ready ? "primary" : "secondary",
                    t.claimed ? "已领取" : ready ? "领取奖励" : "进行中",
                    new Vector2(0.88f, 0.5f), Vector2.zero, () =>
                    {
                        var call = achievementsTab
                            ? _metaApi.ClaimAchievement(prof.player_id, tid, r => HandleProfileReply(r, $"成就奖励已到账：+{rewCoins:N0} 灵币", () => OpenTasksPanel(true)), e => _toast(e))
                            : _metaApi.ClaimTask(prof.player_id, tid, r => HandleProfileReply(r, $"任务奖励已到账：+{rewCoins:N0} 灵币", () => OpenTasksPanel(false)), e => _toast(e));
                        _host.StartCoroutine(call);
                    }, 0.58f);
                btn.Interactable = ready;
            }
        }

        // ==================== 15-signin (Hero Pier Vignette + 4+3 Seven-Day Treasure Cards, matching 15-signin-v2.png; ZERO daily check-in anxiety!) ====================
        public void OpenSignInPanel()
        {
            if (RequestFeature?.Invoke("signin", () => OpenSignInPanel()) == true) return;
            OpenWindow("七日迎新见面礼", true, out var body);
            var prof = _getProfile();

            // Left (0..0.34): Scenic DaoChild + Bunny Pier Fishing Hero + Cumulative Counter Plaque
            var leftPanel = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0f, 0.02f), new Vector2(0.34f, 0.98f), Vector2.zero, Vector2.zero);

            var heroArt = BuyuUiToolkit.CreateImage(leftPanel, "SigninFishingHero",
                _catalog.LoadSprite(_catalog.HasAsset(BuyuArtCatalog.V4SigninFishingHero) ? BuyuArtCatalog.V4SigninFishingHero : "scenes/scene-harbor"));
            heroArt.preserveAspect = true;
            heroArt.rectTransform.anchorMin = new Vector2(0.05f, 0.34f);
            heroArt.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            heroArt.rectTransform.offsetMin = heroArt.rectTransform.offsetMax = Vector2.zero;

            var progCard = BuyuUiToolkit.CreateGridCard(leftPanel, _catalog, true);
            progCard.anchorMin = new Vector2(0.10f, 0.10f);
            progCard.anchorMax = new Vector2(0.90f, 0.31f);
            progCard.offsetMin = progCard.offsetMax = Vector2.zero;

            var progTitle = BuyuUiToolkit.CreateText(progCard, "ProgTitle", _catalog.DisplayFont,
                $"已领迎新礼：{prof.signin_days_done} / 7 份", 24, BuyuUiToolkit.JadeHighlight, TextAnchor.MiddleCenter);
            progTitle.rectTransform.anchorMin = new Vector2(0.06f, 0.48f);
            progTitle.rectTransform.anchorMax = new Vector2(0.94f, 0.86f);
            progTitle.rectTransform.offsetMin = progTitle.rectTransform.offsetMax = Vector2.zero;

            var progSub = BuyuUiToolkit.CreateText(progCard, "ProgSub", _catalog.PrimaryFont,
                "累计上线即可领 · 永不断签无需补签", 15, BuyuUiToolkit.MutedInk, TextAnchor.MiddleCenter);
            progSub.rectTransform.anchorMin = new Vector2(0.06f, 0.14f);
            progSub.rectTransform.anchorMax = new Vector2(0.94f, 0.48f);
            progSub.rectTransform.offsetMin = progSub.rectTransform.offsetMax = Vector2.zero;

            // Right (0.36..1.00): 4-Card Top Row (Days 1-4) + 3-Card Bottom Row (Days 5-6 + Grand Day 7 Gold Card!)
            var days = prof.signin ?? new List<SignInDayDto>();
            SignInDayDto nextClaimable = null;

            Action<SignInDayDto, Vector2, Vector2, bool> buildDayCard = (d, aMin, aMax, isGrand) =>
            {
                bool canClaim = !d.claimed && d.day == prof.signin_days_done + 1;
                if (canClaim) nextClaimable = d;
                int capDay = d.day;
                Action onCardClick = canClaim
                    ? () => _host.StartCoroutine(_metaApi.ClaimSignIn(prof.player_id, capDay, r => HandleProfileReply(r, $"第 {capDay} 份迎新礼已到账！", OpenSignInPanel), e => _toast(e)))
                    : null;

                var card = isGrand
                    ? BuyuUiToolkit.CreateGrandCard(body, _catalog, onCardClick)
                    : BuyuUiToolkit.CreateGridCard(body, _catalog, canClaim, onCardClick);
                card.anchorMin = aMin;
                card.anchorMax = aMax;
                card.offsetMin = card.offsetMax = Vector2.zero;

                var hdrPill = BuyuUiToolkit.CreateImage(card, "DayHdr", _catalog.LoadSprite(canClaim || isGrand ? BuyuArtCatalog.V3TablePillJade : BuyuArtCatalog.V3RowCleanIvory));
                BuyuUiToolkit.ApplySlicedHeightScale(hdrPill, 32f);
                hdrPill.rectTransform.anchorMin = new Vector2(0.10f, 0.80f);
                hdrPill.rectTransform.anchorMax = new Vector2(0.90f, 0.93f);
                hdrPill.rectTransform.offsetMin = hdrPill.rectTransform.offsetMax = Vector2.zero;
                var dayTxt = BuyuUiToolkit.CreateText(hdrPill.rectTransform, "DayTxt", _catalog.DisplayFont, $"第 {d.day} 份", 17,
                    canClaim || isGrand ? BuyuUiToolkit.LightCream : BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                if (canClaim || isGrand) BuyuUiToolkit.AddTextShadow(dayTxt, 0.80f);
                BuyuUiToolkit.StretchFull(dayTxt.rectTransform);

                string icId = string.IsNullOrEmpty(d.icon_id) ? (isGrand ? "icons/chest" : "icons/coin") : d.icon_id;
                var ic = BuyuUiToolkit.CreateImage(card, "GiftIcon", _catalog.LoadSprite(icId));
                ic.preserveAspect = true;
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.52f);
                ic.rectTransform.sizeDelta = isGrand ? new Vector2(126f, 126f) : new Vector2(94f, 94f);

                if (d.claimed)
                {
                    var chk = BuyuUiToolkit.CreateImage(card, "ClaimedCheck", _catalog.LoadSprite("icons/check"));
                    chk.preserveAspect = true;
                    chk.rectTransform.anchorMin = chk.rectTransform.anchorMax = new Vector2(0.82f, 0.34f);
                    chk.rectTransform.sizeDelta = new Vector2(36f, 36f);
                }

                string rewardLine = d.coins > 0 ? $"灵币 ×{d.coins:N0}"
                    : d.shards > 0 ? $"灵玉碎片 ×{d.shards}"
                    : d.item_count > 0 ? $"{d.title}" : d.title;
                if (d.coins > 0 && d.shards > 0) rewardLine = $"{d.coins:N0}币+{d.shards}碎";
                var rewLbl = BuyuUiToolkit.CreateText(card, "RewLbl", _catalog.DisplayFont,
                    d.claimed ? "已领取" : rewardLine, 17,
                    d.claimed ? BuyuUiToolkit.MutedInk : (isGrand ? BuyuUiToolkit.InkAmber : BuyuUiToolkit.DarkInk),
                    TextAnchor.MiddleCenter, bestFit: true, minBestFit: 12);
                rewLbl.rectTransform.anchorMin = new Vector2(0.08f, 0.08f);
                rewLbl.rectTransform.anchorMax = new Vector2(0.92f, 0.24f);
                rewLbl.rectTransform.offsetMin = rewLbl.rectTransform.offsetMax = Vector2.zero;
            };

            // Row 1: Days 1-4 (x = 0.36..1.00, 4 equal cards)
            float rowW = 0.64f;
            float gap = 0.014f;
            float cardW4 = (rowW - 3f * gap) / 4f;
            for (int i = 0; i < Math.Min(4, days.Count); i++)
            {
                float x0 = 0.36f + i * (cardW4 + gap);
                buildDayCard(days[i], new Vector2(x0, 0.56f), new Vector2(x0 + cardW4, 0.98f), false);
            }
            // Row 2: Days 5-6 + Wide Grand Day 7 (2 normal + 1 double-wide gold chest card!)
            if (days.Count >= 5) buildDayCard(days[4], new Vector2(0.36f, 0.14f), new Vector2(0.36f + cardW4, 0.53f), false);
            if (days.Count >= 6) buildDayCard(days[5], new Vector2(0.36f + cardW4 + gap, 0.14f), new Vector2(0.36f + 2f * cardW4 + gap, 0.53f), false);
            if (days.Count >= 7) buildDayCard(days[6], new Vector2(0.36f + 2f * (cardW4 + gap), 0.14f), new Vector2(1.00f, 0.53f), true);

            // Bottom Prominent Emerald Claim CTA
            var claimBtn = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, nextClaimable != null ? "primary" : "secondary",
                nextClaimable != null ? "领取迎新礼" : "已全部领完",
                new Vector2(0.68f, 0.06f), Vector2.zero, () =>
                {
                    if (nextClaimable == null) return;
                    int dNum = nextClaimable.day;
                    _host.StartCoroutine(_metaApi.ClaimSignIn(prof.player_id, dNum, r =>
                        HandleProfileReply(r, $"第 {dNum} 份迎新礼已到账！", OpenSignInPanel), e => _toast(e)));
                }, 0.78f);
            claimBtn.Interactable = nextClaimable != null;
        }

        // ==================== 16-events + 17-event-detail + Never-Expiring Travel Pass Bookshelf (Left Sidebar + Framed Banner, matching 16-events.png) ====================
        public void OpenEventsPanel(bool travelPassTab = false, string selectedBookId = null)
        {
            if (RequestFeature?.Invoke("events", () => OpenEventsPanel(travelPassTab, selectedBookId)) == true) return;
            OpenWindow(travelPassTab ? "游历书架 · 永不过期" : "四海寻宝活动", true, out var body);
            var prof = _getProfile();

            // Left Vertical Sidebar (0..0.20) matching 16-events.png
            var sideGo = new GameObject("EventsSidebar", typeof(RectTransform), typeof(VerticalLayoutGroup));
            sideGo.transform.SetParent(body, false);
            var sideRt = sideGo.GetComponent<RectTransform>();
            sideRt.anchorMin = new Vector2(0f, 0.42f);
            sideRt.anchorMax = new Vector2(0.20f, 0.98f);
            sideRt.offsetMin = sideRt.offsetMax = Vector2.zero;
            var sideVlg = sideGo.GetComponent<VerticalLayoutGroup>();
            sideVlg.spacing = 14f;
            sideVlg.childControlWidth = true;
            sideVlg.childControlHeight = false;
            sideVlg.childForceExpandWidth = true;
            sideVlg.childForceExpandHeight = false;
            sideVlg.padding = new RectOffset(4, 6, 8, 8);

            BuyuUiToolkit.CreateSidebarTab(sideRt, _catalog, "icons/shell", "灵海寻宝", !travelPassTab, () => OpenEventsPanel(false), 260f, 82f);
            BuyuUiToolkit.CreateSidebarTab(sideRt, _catalog, BuyuArtCatalog.IconTravelPassEmblem, "游历书架", travelPassTab, () => OpenEventsPanel(true, selectedBookId), 260f, 82f);
            BuyuUiToolkit.CreateSidebarTab(sideRt, _catalog, BuyuArtCatalog.IconTournamentCup, "公平大奖赛", false, () => OpenTournamentPanel(false), 260f, 82f);

            var rightHostGo = new GameObject("EventsRightHost", typeof(RectTransform));
            rightHostGo.transform.SetParent(body, false);
            var rightHost = rightHostGo.GetComponent<RectTransform>();
            rightHost.anchorMin = new Vector2(0.22f, 0f);
            rightHost.anchorMax = new Vector2(1f, 1f);
            rightHost.offsetMin = rightHost.offsetMax = Vector2.zero;

            if (travelPassTab)
            {
                RenderNeverExpiringTravelPassTab(rightHost, prof, selectedBookId);
                return;
            }

            // Top Framed Hero Banner matching 16-events.png
            var bannerCard = BuyuUiToolkit.CreateGridCard(rightHost, _catalog, false);
            bannerCard.anchorMin = new Vector2(0f, 0.54f);
            bannerCard.anchorMax = new Vector2(1f, 0.98f);
            bannerCard.offsetMin = bannerCard.offsetMax = Vector2.zero;

            var banner = BuyuUiToolkit.CreateImage(bannerCard, "EventBanner", _catalog.LoadSprite("illustrations/event-banner"));
            banner.preserveAspect = false;
            banner.rectTransform.anchorMin = new Vector2(0.025f, 0.06f);
            banner.rectTransform.anchorMax = new Vector2(0.975f, 0.94f);
            banner.rectTransform.offsetMin = banner.rectTransform.offsetMax = Vector2.zero;

            var rib = BuyuUiToolkit.CreateSectionRibbon(rightHost, _catalog, $"寻宝里程碑 · 累计 {prof.total_caught} 条", 440f, 44f);
            rib.anchorMin = rib.anchorMax = new Vector2(0.5f, 0.49f);
            rib.anchoredPosition = Vector2.zero;

            var list = BuyuUiToolkit.CreateScrollContainer(rightHost, new Vector2(0f, 0.01f), new Vector2(1f, 0.44f), Vector2.zero, Vector2.zero, 10f);
            foreach (var n in prof.event_nodes)
            {
                bool ready = !n.claimed && prof.total_caught >= n.required_fish;
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 90f, selected: ready);
                var marker = BuyuUiToolkit.CreateImage(row, "Marker", _catalog.LoadSprite(n.claimed ? "icons/check" : ready ? "ornaments/stage-marker" : "icons/lock"));
                marker.preserveAspect = true;
                marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                marker.rectTransform.anchoredPosition = new Vector2(52f, 0f);
                marker.rectTransform.sizeDelta = new Vector2(52f, 52f);

                var txt = BuyuUiToolkit.CreateText(row, "Node", _catalog.PrimaryFont,
                    $"节点 {n.node_id} · {n.title}   ({Math.Min(prof.total_caught, n.required_fish)}/{n.required_fish} 条)\n+{n.reward_coins:N0} 灵币 · +{n.reward_shards} 碎片 · +{n.reward_shells} 灵贝",
                    18, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.76f, 1f);
                txt.rectTransform.offsetMin = new Vector2(96f, 6f);
                txt.rectTransform.offsetMax = new Vector2(-8f, -6f);

                int nid = n.node_id;
                string nTitle = n.title;
                var btn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, ready ? "primary" : "secondary",
                    n.claimed ? "已领取" : ready ? "领取宝藏" : "未达成",
                    new Vector2(0.88f, 0.5f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimEventNode(prof.player_id, nid, r =>
                            HandleProfileReply(r, $"寻宝节点 {nTitle} 奖励已领取！", () => OpenEventsPanel(false)), e => _toast(e)));
                    }, 0.56f);
                btn.Interactable = ready;
            }
        }

        private void RenderNeverExpiringTravelPassTab(RectTransform body, PlayerProfileDto prof, string selectedBookId = null)
        {
            var mon = _getMonetization?.Invoke() ?? BuyuMetaApiClient.CreateOfflineMonetizationCatalog();
            var books = mon.travel_pass_books != null && mon.travel_pass_books.Count > 0
                ? mon.travel_pass_books
                : new List<TravelPassBookDto>
                {
                    new()
                    {
                        id = "pass_spring_fortune", volume_number = 1, title = "第 1 卷 · 新春招财游历手记",
                        subtitle = "终奖：全桌共享「新春聚宝海宴」主题", icon_id = BuyuArtCatalog.IconTravelPassEmblem,
                        deluxe_price_jade = 120, price_display = "120 灵玉 / ¥12 永不过期", max_xp = 1200,
                        never_expires = true, legacy_entitlement = "travel_pass_deluxe", tiers = mon.travel_pass
                    }
                };

            string activeBookId = string.IsNullOrEmpty(prof.active_travel_pass_id) ? books[0].id : prof.active_travel_pass_id;
            string viewId = string.IsNullOrEmpty(selectedBookId) ? activeBookId : selectedBookId;
            var book = books.FirstOrDefault(b => b.id == viewId) ?? books[0];

            // Bookshelf horizontal volume strip (up to 5 never-expiring volumes, 0-cost free switch!)
            int count = Math.Min(books.Count, 5);
            for (int i = 0; i < count; i++)
            {
                var b = books[i];
                bool isAct = b.id == activeBookId;
                string shortTitle = $"第{b.volume_number}卷{(isAct ? "★" : "")}";
                float xNorm = count == 1 ? 0.5f : (0.12f + i * (0.76f / (count - 1)));
                var tab = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", shortTitle,
                    new Vector2(xNorm, 0.84f), Vector2.zero, () => OpenEventsPanel(true, b.id), 0.56f);
                tab.Selected = b.id == book.id;
            }

            uint bookXp = 0;
            if (prof.travel_pass_book_xp != null && prof.travel_pass_book_xp.TryGetValue(book.id, out var bxp))
                bookXp = bxp;
            else if (book.id == "pass_spring_fortune")
                bookXp = prof.travel_pass_xp;

            bool hasDeluxe = (prof.travel_pass_book_deluxe_owned != null && prof.travel_pass_book_deluxe_owned.TryGetValue(book.id, out var ownB) && ownB) ||
                             (!string.IsNullOrEmpty(book.legacy_entitlement) && prof.entitlements != null && prof.entitlements.TryGetValue(book.legacy_entitlement, out var ownL) && ownL);
            bool isViewingActive = book.id == activeBookId;
            bool allowIap = mon.compliance == null || mon.compliance.allow_iap;
            bool allowGift = mon.compliance == null || mon.compliance.allow_gifting;

            var emblem = BuyuUiToolkit.CreateImage(body, "PassEmblem", _catalog.LoadSprite(string.IsNullOrEmpty(book.icon_id) ? BuyuArtCatalog.IconTravelPassEmblem : book.icon_id));
            emblem.preserveAspect = true;
            emblem.rectTransform.anchorMin = emblem.rectTransform.anchorMax = new Vector2(0.07f, 0.71f);
            emblem.rectTransform.sizeDelta = new Vector2(82f, 82f);

            var hdr = BuyuUiToolkit.CreateText(body, "PassHeader", _catalog.PrimaryFont,
                $"{book.title}   ·   进度 {bookXp}/{book.max_xp} XP {(isViewingActive ? "【当前在研】" : "【可随时免费切入】")}\n" +
                $"{book.subtitle} · 永不过期/满卷自动顺延下一卷 · 典藏：{(hasDeluxe ? "已永久解锁" : book.price_display)}",
                17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
            hdr.rectTransform.anchorMin = new Vector2(0.14f, 0.63f);
            hdr.rectTransform.anchorMax = new Vector2(0.67f, 0.78f);
            hdr.rectTransform.offsetMin = hdr.rectTransform.offsetMax = Vector2.zero;

            string capBookId = book.id;
            if (!isViewingActive)
            {
                BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "secondary", "设为在研(免费)",
                    new Vector2(0.75f, 0.71f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.SelectActiveTravelPass(prof.player_id, capBookId, r =>
                            HandleProfileReply(r, r?.message ?? $"已切换在研卷宗为「{book.title}」！", () => OpenEventsPanel(true, capBookId)),
                            e => _toast(e)));
                    }, 0.52f);
            }
            else if (allowGift)
            {
                BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "secondary", "赠好友本卷",
                    new Vector2(0.75f, 0.71f), Vector2.zero, () =>
                        OpenGiftTargetModal(prof, capBookId, $"{book.title} 典藏轨", book.deluxe_price_jade, "灵玉", () => OpenEventsPanel(true, capBookId)), 0.52f);
            }

            if (!hasDeluxe && allowIap)
            {
                BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", $"解锁典藏({book.deluxe_price_jade}玉)",
                    new Vector2(0.90f, 0.71f), Vector2.zero, () =>
                    {
                        BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, book.title,
                            $"消耗 {book.deluxe_price_jade} 灵玉永久解锁「{book.title}」典藏轨？\n承诺：永不过期、先玩后买、0 数值加成。", () =>
                            {
                                _host.StartCoroutine(_metaApi.UnlockTravelPassBook(prof.player_id, capBookId, r =>
                                    HandleProfileReply(r, r?.message ?? $"已永久解锁「{book.title}」典藏轨！", () => OpenEventsPanel(true, capBookId)),
                                    e => _toast(e)));
                            }, "确认解锁");
                    }, 0.54f);
            }

            List<int> freeClaimedList = null;
            List<int> deluxeClaimedList = null;
            prof.travel_pass_book_free_claimed?.TryGetValue(book.id, out freeClaimedList);
            prof.travel_pass_book_deluxe_claimed?.TryGetValue(book.id, out deluxeClaimedList);
            if (freeClaimedList == null && book.id == "pass_spring_fortune") freeClaimedList = prof.travel_pass_free_claimed;
            if (deluxeClaimedList == null && book.id == "pass_spring_fortune") deluxeClaimedList = prof.travel_pass_deluxe_claimed;

            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.61f), Vector2.zero, Vector2.zero);
            foreach (var tier in book.tiers)
            {
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 96f);
                bool reached = bookXp >= tier.required_xp;
                bool freeClaimed = freeClaimedList != null && freeClaimedList.Contains(tier.tier);
                bool deluxeClaimed = deluxeClaimedList != null && deluxeClaimedList.Contains(tier.tier);

                var info = BuyuUiToolkit.CreateText(row, "TierInfo", _catalog.PrimaryFont,
                    $"第 {tier.tier} 档（{tier.required_xp} XP） · 免费轨：{tier.free_title}\n" +
                    $"典藏轨（0 数值纯外观）：{tier.deluxe_title}",
                    18, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
                info.rectTransform.anchorMin = Vector2.zero;
                info.rectTransform.anchorMax = new Vector2(0.64f, 1f);
                info.rectTransform.offsetMin = new Vector2(28f, 6f);
                info.rectTransform.offsetMax = new Vector2(-8f, -6f);

                int tierNum = tier.tier;
                var freeBtn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, reached && !freeClaimed ? "primary" : "secondary",
                    freeClaimed ? "免费已领" : reached ? "领免费奖" : "未达",
                    new Vector2(0.74f, 0.5f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimTravelPassBook(prof.player_id, capBookId, tierNum, false, r =>
                            HandleProfileReply(r, r?.message ?? "免费游历奖励已到账！", () => OpenEventsPanel(true, capBookId)), e => _toast(e)));
                    }, 0.52f);
                freeBtn.Interactable = reached && !freeClaimed;

                var delBtn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, hasDeluxe && reached && !deluxeClaimed ? "primary" : "secondary",
                    deluxeClaimed ? "典藏已领" : hasDeluxe ? (reached ? "领典藏奖" : "未达") : "需典藏轨",
                    new Vector2(0.90f, 0.5f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.ClaimTravelPassBook(prof.player_id, capBookId, tierNum, true, r =>
                            HandleProfileReply(r, r?.message ?? "典藏纯外观奖励已到账！", () => OpenEventsPanel(true, capBookId)), e => _toast(e)));
                    }, 0.52f);
                delBtn.Interactable = hasDeluxe && reached && !deluxeClaimed;
            }
        }

        // ==================== 18-shop + 19-purchase (1:1 Commercial Shop matching 18-shop.png!) ====================
        public void OpenShopPanel(string tab = "supplies")
        {
            if (RequestFeature?.Invoke("shop", () => OpenShopPanel(tab)) == true) return;
            string winTitle = tab == "cosmetics" ? "纯外观 · 0数值" : tab == "fair" ? "良心权益" : "商 城";
            OpenWindow(winTitle, true, out var body);
            var prof = _getProfile();

            // Clean Left Sidebar (0..0.19): 3 Bold Tabs + subtle 0-P2W seal at bottom (matching 18-shop.png!)
            var sideGo = new GameObject("ShopSidebar", typeof(RectTransform), typeof(VerticalLayoutGroup));
            sideGo.transform.SetParent(body, false);
            var sideRt = sideGo.GetComponent<RectTransform>();
            sideRt.anchorMin = new Vector2(0f, 0.44f);
            sideRt.anchorMax = new Vector2(0.19f, 0.98f);
            sideRt.offsetMin = sideRt.offsetMax = Vector2.zero;
            var sideVlg = sideGo.GetComponent<VerticalLayoutGroup>();
            sideVlg.spacing = 16f;
            sideVlg.childControlWidth = true;
            sideVlg.childControlHeight = false;
            sideVlg.childForceExpandWidth = true;
            sideVlg.childForceExpandHeight = false;
            sideVlg.padding = new RectOffset(4, 6, 8, 8);

            bool isPortraitShop = BuyuThemeManager.Instance.ActiveOrientation == UiOrientation.Portrait;
            float sideW = isPortraitShop ? 156f : 248f;
            float sideH = isPortraitShop ? 74f : 88f;
            BuyuUiToolkit.CreateSidebarTab(sideRt, _catalog, "icons/shop", "仙港物资", tab == "supplies", () => OpenShopPanel("supplies"), sideW, sideH);
            BuyuUiToolkit.CreateSidebarTab(sideRt, _catalog, "icons/cannon-skin", "纯外观", tab == "cosmetics", () => OpenShopPanel("cosmetics"), sideW, sideH);
            BuyuUiToolkit.CreateSidebarTab(sideRt, _catalog, BuyuArtCatalog.IconAdFreeCard, "良心权益", tab == "fair", () => OpenShopPanel("fair"), sideW, sideH);

            var pledgePill = BuyuUiToolkit.CreateImage(body, "ZeroGachaSeal", _catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade));
            BuyuUiToolkit.ApplySlicedHeightScale(pledgePill, 40f);
            pledgePill.rectTransform.anchorMin = pledgePill.rectTransform.anchorMax = new Vector2(0.105f, 0.08f);
            pledgePill.rectTransform.sizeDelta = new Vector2(isPortraitShop ? 156f : 230f, 40f);
            var pTxt = BuyuUiToolkit.CreateText(pledgePill.rectTransform, "Txt", _catalog.DisplayFont, "0数值 · 绝不抽卡", isPortraitShop ? 14 : 17, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextShadow(pTxt, 0.80f);
            BuyuUiToolkit.StretchFull(pTxt.rectTransform);

            // Top-Right Currency Bar inside Modal matching 18-shop.png (灵币 + 灵玉 + 灵贝)
            float rightX0 = isPortraitShop ? 0.23f : 0.21f;
            var curBar = BuyuUiToolkit.CreateImage(body, "ShopCurrencyBar", _catalog.LoadSprite(BuyuArtCatalog.V3RowCleanIvory));
            BuyuUiToolkit.ApplySlicedHeightScale(curBar, 48f);
            curBar.rectTransform.anchorMin = new Vector2(rightX0, 0.915f);
            curBar.rectTransform.anchorMax = new Vector2(1f, 0.99f);
            curBar.rectTransform.offsetMin = curBar.rectTransform.offsetMax = Vector2.zero;

            var curSpecs = new (string icon, string label, long val, float x)[]
            {
                ("icons/coin",  "灵币", prof.coins,  0.04f),
                ("icons/jade",  "灵玉", prof.jade,   0.37f),
                ("icons/shell", "灵贝", prof.shells, 0.70f),
            };
            for (int c = 0; c < curSpecs.Length; c++)
            {
                var cIc = BuyuUiToolkit.CreateImage(curBar.rectTransform, $"CurIc_{c}", _catalog.LoadSprite(curSpecs[c].icon));
                cIc.preserveAspect = true;
                cIc.rectTransform.anchorMin = cIc.rectTransform.anchorMax = new Vector2(curSpecs[c].x + 0.03f, 0.5f);
                cIc.rectTransform.sizeDelta = new Vector2(32f, 32f);

                var cLbl = BuyuUiToolkit.CreateText(curBar.rectTransform, $"CurLbl_{c}", _catalog.DisplayFont,
                    $"{curSpecs[c].label}  {curSpecs[c].val:N0}", 21, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft);
                cLbl.rectTransform.anchorMin = new Vector2(curSpecs[c].x + 0.065f, 0f);
                cLbl.rectTransform.anchorMax = new Vector2(curSpecs[c].x + 0.31f, 1f);
                cLbl.rectTransform.offsetMin = cLbl.rectTransform.offsetMax = Vector2.zero;
            }

            // Right Content Panel (rightX0..1.00, y=0..0.90)
            var rightHostGo = new GameObject("ShopRightHost", typeof(RectTransform));
            rightHostGo.transform.SetParent(body, false);
            var rightHost = rightHostGo.GetComponent<RectTransform>();
            rightHost.anchorMin = new Vector2(rightX0, 0f);
            rightHost.anchorMax = new Vector2(1f, 0.90f);
            rightHost.offsetMin = rightHost.offsetMax = Vector2.zero;

            if (tab == "cosmetics")
            {
                RenderCosmeticsShopTab(rightHost, prof);
                return;
            }
            if (tab == "fair")
            {
                RenderFairEntitlementsTab(rightHost, prof);
                return;
            }

            var shop = _getShop();
            if (shop == null || shop.Count == 0)
            {
                BuyuUiToolkit.CreateEmptyState(rightHost, _catalog, "icons/shop", "商城货架刷新中，请先连接独立服务端。");
                return;
            }

            var grid = BuyuUiToolkit.CreateScrollGridContainer(rightHost, Vector2.zero, Vector2.one,
                isPortraitShop ? new Vector2(284f, 278f) : new Vector2(352f, 294f),
                new Vector2(14f, 12f),
                isPortraitShop ? 2 : 3);

            foreach (var item in shop)
            {
                var card = BuyuUiToolkit.CreateGridCard(grid, _catalog, false);
                var med = BuyuUiToolkit.CreateHeroShowcaseBackdrop(card, _catalog, item.icon_id, 138f, 122f);
                med.anchorMin = med.anchorMax = new Vector2(0.5f, 0.70f);
                med.anchoredPosition = Vector2.zero;

                var titleLbl = BuyuUiToolkit.CreateText(card, "Title", _catalog.DisplayFont, item.title, 23, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                titleLbl.rectTransform.anchorMin = new Vector2(0.06f, 0.37f);
                titleLbl.rectTransform.anchorMax = new Vector2(0.94f, 0.49f);
                titleLbl.rectTransform.offsetMin = titleLbl.rectTransform.offsetMax = Vector2.zero;

                string curIcon = item.currency == "jade" ? "icons/jade" : item.currency == "shells" ? "icons/shell" : "icons/coin";
                string curLabel = item.currency == "jade" ? "灵玉" : item.currency == "shells" ? "灵贝" : "灵币";
                var pIc = BuyuUiToolkit.CreateImage(card, "PriceIc", _catalog.LoadSprite(curIcon));
                pIc.preserveAspect = true;
                pIc.rectTransform.anchorMin = pIc.rectTransform.anchorMax = new Vector2(0.32f, 0.295f);
                pIc.rectTransform.sizeDelta = new Vector2(26f, 26f);

                var pLbl = BuyuUiToolkit.CreateText(card, "Price", _catalog.DisplayFont, $"{item.price:N0} {curLabel}", 20, BuyuUiToolkit.InkAmber, TextAnchor.MiddleLeft);
                pLbl.rectTransform.anchorMin = new Vector2(0.40f, 0.235f);
                pLbl.rectTransform.anchorMax = new Vector2(0.90f, 0.355f);
                pLbl.rectTransform.offsetMin = pLbl.rectTransform.offsetMax = Vector2.zero;

                var captured = item;
                BuyuUiToolkit.CreateRegisteredButton(card, _catalog, "primary", "购 买",
                    new Vector2(0.5f, 0.125f), Vector2.zero, () =>
                    {
                        BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "购买确认",
                            $"消耗 {captured.price:N0} {curLabel} 购买 {captured.title}？", () =>
                            {
                                _host.StartCoroutine(_metaApi.BuyShopItem(prof.player_id, captured.id, 1, r =>
                                    HandleProfileReply(r, $"已购入 {captured.title}！", () => OpenShopPanel("supplies")), e => _toast(e)));
                            }, "确认购买");
                    }, 0.66f);
            }
        }

        private string ResolveShopHeroArtId(string itemId, string fallbackIconId)
        {
            if (string.IsNullOrEmpty(itemId)) return fallbackIconId;
            if (itemId.Contains("pet") && !string.IsNullOrEmpty(fallbackIconId) && _catalog.HasAsset(fallbackIconId))
                return fallbackIconId;
            if (itemId.Contains("choice") && _catalog.HasAsset(BuyuArtCatalog.V6ShopChoiceBox))
                return BuyuArtCatalog.V6ShopChoiceBox;
            if (itemId.Contains("weapon") || itemId.Contains("sword") || itemId.Contains("ruyi") || itemId.Contains("spear"))
                return _catalog.HasAsset(BuyuArtCatalog.V6ShopWeaponSkinBox) ? BuyuArtCatalog.V6ShopWeaponSkinBox : fallbackIconId;
            if (itemId.Contains("room") || itemId.Contains("banquet") || itemId.Contains("theme") || itemId.Contains("celebrat") || itemId.Contains("dlc"))
                return _catalog.HasAsset(BuyuArtCatalog.V6ShopThemeScroll) ? BuyuArtCatalog.V6ShopThemeScroll : fallbackIconId;
            if (itemId.Contains("bundle") && _catalog.HasAsset(BuyuArtCatalog.V6ShopBundleGift))
                return BuyuArtCatalog.V6ShopBundleGift;
            return fallbackIconId;
        }

        private void RenderCosmeticsShopTab(RectTransform body, PlayerProfileDto prof)
        {
            var mon = _getMonetization?.Invoke() ?? BuyuMetaApiClient.CreateOfflineMonetizationCatalog();
            bool allowIap = mon.compliance == null || mon.compliance.allow_iap;
            bool allowGift = mon.compliance == null || mon.compliance.allow_gifting;
            bool allowAd = mon.compliance == null || mon.compliance.allow_voluntary_ad;
            bool hasAdFree = prof.entitlements != null && prof.entitlements.TryGetValue("ad_free_forever", out var af) && af;
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            bool hasLightCard = prof.light_card_expires_at_ms > nowMs;

            bool isPortraitCos = BuyuThemeManager.Instance.ActiveOrientation == UiOrientation.Portrait;
            var grid = BuyuUiToolkit.CreateScrollGridContainer(body, Vector2.zero, Vector2.one,
                isPortraitCos ? new Vector2(284f, 278f) : new Vector2(352f, 294f),
                new Vector2(14f, 12f),
                isPortraitCos ? 2 : 3);

            // 0. Seasonal 4-Choose-1 Choice Boxes (unique crimson-gold chest art, clean 1-line button!)
            if (allowIap && mon.choice_boxes != null)
            {
                foreach (var box in mon.choice_boxes)
                {
                    int bought = 0;
                    prof.choice_box_bought?.TryGetValue(box.id, out bought);
                    bool soldOut = box.limit_count > 0 && bought >= box.limit_count;
                    var card = BuyuUiToolkit.CreateGridCard(grid, _catalog, !soldOut);

                    var tag = BuyuUiToolkit.CreateText(card, "Tag", _catalog.DisplayFont, $"四选一自选匣 · 限购 {bought}/{box.limit_count}", 15, BuyuUiToolkit.CrimsonInk, TextAnchor.MiddleCenter);
                    tag.rectTransform.anchorMin = new Vector2(0.06f, 0.87f);
                    tag.rectTransform.anchorMax = new Vector2(0.94f, 0.96f);
                    tag.rectTransform.offsetMin = tag.rectTransform.offsetMax = Vector2.zero;

                    var med = BuyuUiToolkit.CreateHeroShowcaseBackdrop(card, _catalog, ResolveShopHeroArtId(box.id, box.icon_id), 132f, 120f);
                    med.anchorMin = med.anchorMax = new Vector2(0.5f, 0.66f);
                    med.anchoredPosition = Vector2.zero;

                    var title = BuyuUiToolkit.CreateText(card, "Title", _catalog.DisplayFont, "新春四选一外观匣", 21, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                    title.rectTransform.anchorMin = new Vector2(0.06f, 0.36f);
                    title.rectTransform.anchorMax = new Vector2(0.94f, 0.46f);
                    title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

                    var pIc = BuyuUiToolkit.CreateImage(card, "PIc", _catalog.LoadSprite("icons/jade"));
                    pIc.preserveAspect = true;
                    pIc.rectTransform.anchorMin = pIc.rectTransform.anchorMax = new Vector2(0.32f, 0.285f);
                    pIc.rectTransform.sizeDelta = new Vector2(24f, 24f);
                    var pLbl = BuyuUiToolkit.CreateText(card, "PLbl", _catalog.DisplayFont, $"{box.price} 灵玉", 19, BuyuUiToolkit.InkAmber, TextAnchor.MiddleLeft);
                    pLbl.rectTransform.anchorMin = new Vector2(0.39f, 0.225f);
                    pLbl.rectTransform.anchorMax = new Vector2(0.90f, 0.345f);
                    pLbl.rectTransform.offsetMin = pLbl.rectTransform.offsetMax = Vector2.zero;

                    var capBox = box;
                    var cBtn = BuyuUiToolkit.CreateRegisteredButton(card, _catalog, soldOut ? "secondary" : "primary",
                        soldOut ? "已购满" : "任选 1 件",
                        new Vector2(0.5f, 0.125f), Vector2.zero, () => OpenChoiceBoxPickerModal(prof, mon, capBox), 0.62f);
                    cBtn.Interactable = !soldOut;
                }
            }

            // 1. Discounted 0-Stat Pure Cosmetic Bundles (unique Codex artwork per bundle!)
            if (mon.bundles != null)
            {
                int bIdx = 0;
                foreach (var bundle in mon.bundles)
                {
                    int ownedCount = 0;
                    if (bundle.cosmetic_ids != null && prof.owned_cosmetics != null)
                        foreach (var cid in bundle.cosmetic_ids)
                            if (prof.owned_cosmetics.Contains(cid)) ownedCount++;
                    bool allOwned = bundle.cosmetic_ids != null && bundle.cosmetic_ids.Count > 0 && ownedCount >= bundle.cosmetic_ids.Count;
                    string curLabel = bundle.currency == "shells" ? "灵贝" : "灵玉";
                    string curIcon = bundle.currency == "shells" ? "icons/shell" : "icons/jade";

                    string artKey = bIdx == 0 ? BuyuArtCatalog.V6ShopBundleGift
                        : bIdx == 1 ? BuyuArtCatalog.V6ShopThemeScroll
                        : BuyuArtCatalog.V6ShopWeaponSkinBox;
                    bIdx++;
                    if (!_catalog.HasAsset(artKey)) artKey = bundle.icon_id;

                    var card = BuyuUiToolkit.CreateGridCard(grid, _catalog, false);

                    string foldText = bundle.discount_pct == 15 ? "8.5折缺口补齐" : $"{(100 - bundle.discount_pct) / 10.0:0.#}折组合包";
                    var tag = BuyuUiToolkit.CreateText(card, "Tag", _catalog.DisplayFont, $"{foldText} · 战力 +0", 15, BuyuUiToolkit.JadeHighlight, TextAnchor.MiddleCenter);
                    tag.rectTransform.anchorMin = new Vector2(0.06f, 0.87f);
                    tag.rectTransform.anchorMax = new Vector2(0.94f, 0.96f);
                    tag.rectTransform.offsetMin = tag.rectTransform.offsetMax = Vector2.zero;

                    string heroBundleArt = bundle.id.Contains("pet") && _catalog.HasAsset(bundle.icon_id) ? bundle.icon_id : artKey;
                    var med = BuyuUiToolkit.CreateHeroShowcaseBackdrop(card, _catalog, heroBundleArt, 132f, 120f);
                    med.anchorMin = med.anchorMax = new Vector2(0.5f, 0.66f);
                    med.anchoredPosition = Vector2.zero;

                    string shortTitle = bundle.title.Replace("（8折）", "").Replace("(8折)", "").Replace("（8.5 折缺口补齐）", "");
                    var title = BuyuUiToolkit.CreateText(card, "Title", _catalog.DisplayFont, shortTitle, 20, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 15);
                    title.rectTransform.anchorMin = new Vector2(0.06f, 0.36f);
                    title.rectTransform.anchorMax = new Vector2(0.94f, 0.46f);
                    title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

                    var pIc = BuyuUiToolkit.CreateImage(card, "PIc", _catalog.LoadSprite(curIcon));
                    pIc.preserveAspect = true;
                    pIc.rectTransform.anchorMin = pIc.rectTransform.anchorMax = new Vector2(0.30f, 0.285f);
                    pIc.rectTransform.sizeDelta = new Vector2(24f, 24f);
                    var pLbl = BuyuUiToolkit.CreateText(card, "PLbl", _catalog.DisplayFont, $"{bundle.bundle_price} {curLabel}", 19, BuyuUiToolkit.InkAmber, TextAnchor.MiddleLeft);
                    pLbl.rectTransform.anchorMin = new Vector2(0.37f, 0.225f);
                    pLbl.rectTransform.anchorMax = new Vector2(0.90f, 0.345f);
                    pLbl.rectTransform.offsetMin = pLbl.rectTransform.offsetMax = Vector2.zero;

                    var capBundle = bundle;
                    var bBtn = BuyuUiToolkit.CreateRegisteredButton(card, _catalog, allOwned ? "secondary" : "primary",
                        allOwned ? "已齐套" : "补齐直购",
                        new Vector2(0.5f, 0.125f), Vector2.zero, () =>
                        {
                            _host.StartCoroutine(_metaApi.GetBundleQuote(prof.player_id, capBundle.id, qResp =>
                            {
                                var q = qResp?.quote;
                                long quoted = q != null ? q.quoted_price : capBundle.bundle_price;
                                string sig = q != null ? q.quote_signature : "";
                                BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "Steam 式缺口折算报价确认",
                                    $"购入「{capBundle.title}」？\n已拥单品自动扣减后实付：{quoted:N0} {curLabel}（原总价 {capBundle.original_price:N0}，战力加成 = {capBundle.combat_bonus}，含防并发报价签名）。", () =>
                                    {
                                        _host.StartCoroutine(_metaApi.BuyCosmeticBundleWithQuote(prof.player_id, capBundle.id, quoted, sig, r =>
                                            HandleProfileReply(r, r?.message ?? $"已补齐「{capBundle.title}」！", () => OpenShopPanel("cosmetics")),
                                            e => _toast(e)));
                                    }, "确认补齐");
                            }, _ =>
                            {
                                BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "纯外观组合包确认",
                                    $"购入「{capBundle.title}」（已拥自动折减差价，战力加成 = {capBundle.combat_bonus}）？", () =>
                                    {
                                        _host.StartCoroutine(_metaApi.BuyCosmeticBundle(prof.player_id, capBundle.id, r =>
                                            HandleProfileReply(r, r?.message ?? $"已购入组合包「{capBundle.title}」！", () => OpenShopPanel("cosmetics")),
                                            e => _toast(e)));
                                    }, "确认购入");
                            }));
                        }, 0.62f);
                    bBtn.Interactable = !allOwned;
                }
            }

            // 2. Individual 0-Stat Pure Cosmetics & Companion Pets Cards (Axis ① 1-match free trial + Axis ③ Friend Gifting)
            foreach (var cos in mon.cosmetics)
            {
                bool isFreeDefaultPet = cos.price <= 0 || cos.id == "cos_pet_default_xuangui";
                bool owned = isFreeDefaultPet || (prof.owned_cosmetics != null && prof.owned_cosmetics.Contains(cos.id));
                string eqId = null;
                prof.equipped_cosmetics?.TryGetValue(cos.slot, out eqId);
                if (string.IsNullOrEmpty(eqId) && cos.slot == "companion_pet") eqId = "cos_pet_default_xuangui";
                bool equipped = owned && string.Equals(eqId, cos.id, StringComparison.Ordinal);
                long trialExp = 0;
                prof.active_cosmetic_trials?.TryGetValue(cos.id, out trialExp);
                bool inMatchTrial = !owned && prof.active_match_trial_list != null && prof.active_match_trial_list.Any(e => e != null && e.cosmetic_id == cos.id);
                bool matchTrialUsed = prof.match_trial_used != null && prof.match_trial_used.Contains(cos.id);
                bool inTrial = !owned && (inMatchTrial || trialExp > nowMs);
                bool trialUsed = matchTrialUsed && (prof.cosmetic_trial_used != null && prof.cosmetic_trial_used.Contains(cos.id));
                string curLabel = cos.currency == "shells" ? "灵贝" : "灵玉";
                string curIcon = cos.currency == "shells" ? "icons/shell" : "icons/jade";

                var card = BuyuUiToolkit.CreateGridCard(grid, _catalog, equipped || inMatchTrial);

                string badgeText = isFreeDefaultPet ? "全员免费伴宠 · 0数值"
                    : equipped ? "★ 已佩戴 · 0数值"
                    : inMatchTrial ? "★ 本局免费试带中（结算回收）"
                    : (cos.shared_for_table ? "全桌共享 · 0数值" : (inTrial ? $"试用中 剩{Math.Max(1L, (trialExp - nowMs) / 60000L)}分" : "明码直购 · 0数值"));
                var tag = BuyuUiToolkit.CreateText(card, "Tag", _catalog.DisplayFont, badgeText, 15,
                    equipped || inMatchTrial || cos.shared_for_table || isFreeDefaultPet ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.InkAmber, TextAnchor.MiddleCenter);
                tag.rectTransform.anchorMin = new Vector2(0.06f, 0.87f);
                tag.rectTransform.anchorMax = new Vector2(0.94f, 0.96f);
                tag.rectTransform.offsetMin = tag.rectTransform.offsetMax = Vector2.zero;

                var med = BuyuUiToolkit.CreateHeroShowcaseBackdrop(card, _catalog, ResolveShopHeroArtId(cos.id, cos.icon_id), 130f, 118f);
                med.anchorMin = med.anchorMax = new Vector2(0.5f, 0.66f);
                med.anchoredPosition = Vector2.zero;

                var title = BuyuUiToolkit.CreateText(card, "Title", _catalog.DisplayFont, cos.title, 20, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 15);
                title.rectTransform.anchorMin = new Vector2(0.06f, 0.36f);
                title.rectTransform.anchorMax = new Vector2(0.94f, 0.46f);
                title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

                var pIc = BuyuUiToolkit.CreateImage(card, "PIc", _catalog.LoadSprite(curIcon));
                pIc.preserveAspect = true;
                pIc.rectTransform.anchorMin = pIc.rectTransform.anchorMax = new Vector2(0.32f, 0.285f);
                pIc.rectTransform.sizeDelta = new Vector2(24f, 24f);
                var pLbl = BuyuUiToolkit.CreateText(card, "PLbl", _catalog.DisplayFont, isFreeDefaultPet ? "全员免费赠送" : $"{cos.price} {curLabel}", 19, BuyuUiToolkit.InkAmber, TextAnchor.MiddleLeft);
                pLbl.rectTransform.anchorMin = new Vector2(0.39f, 0.225f);
                pLbl.rectTransform.anchorMax = new Vector2(0.94f, 0.345f);
                pLbl.rectTransform.offsetMin = pLbl.rectTransform.offsetMax = Vector2.zero;

                var captured = cos;
                if (!owned)
                {
                    bool canMatchTrial = !matchTrialUsed;
                    bool useAdRetrial = !canMatchTrial && trialUsed && !hasLightCard && allowAd;
                    string trialLbl = inTrial ? "试带中" : canMatchTrial ? "试带1局" : useAdRetrial ? (hasAdFree ? "免广续" : "激励试") : "试穿1h";
                    var trialBtn = BuyuUiToolkit.CreateRegisteredButton(card, _catalog, "secondary", trialLbl,
                        new Vector2(0.28f, 0.125f), Vector2.zero, () =>
                        {
                            if (canMatchTrial)
                            {
                                _host.StartCoroutine(_metaApi.StartMatchTrial(prof.player_id, captured.id, r =>
                                    HandleProfileReply(r, r?.message ?? $"已开启「{captured.title}」1 局免费试带（结算自动回收）！", () => OpenShopPanel("cosmetics")), e => _toast(e)));
                            }
                            else if (useAdRetrial)
                            {
                                var plat = PlatformServiceRegistry.Active;
                                if (hasAdFree || plat.MonetizationTier == PlatformMonetizationTier.BuyToPlayPlusDlc)
                                {
                                    _host.StartCoroutine(_metaApi.ClaimVoluntaryAdPlacement(prof.player_id, "cosmetic_trial_1h", captured.id, r =>
                                        HandleProfileReply(r, r?.message ?? $"已开启「{captured.title}」1 小时试用！", () => OpenShopPanel("cosmetics")), e => _toast(e)));
                                }
                                else
                                {
                                    plat.ShowVoluntaryRewardedAd("cosmetic_trial_1h", (ok, _) =>
                                    {
                                        if (!ok) { _toast("未完成激励视频，未开启试穿"); return; }
                                        _host.StartCoroutine(_metaApi.ClaimVoluntaryAdPlacement(prof.player_id, "cosmetic_trial_1h", captured.id, r =>
                                            HandleProfileReply(r, r?.message ?? $"已开启「{captured.title}」1 小时试用！", () => OpenShopPanel("cosmetics")), e => _toast(e)));
                                    });
                                }
                            }
                            else
                            {
                                _host.StartCoroutine(_metaApi.StartCosmeticTrial(prof.player_id, captured.id, r =>
                                    HandleProfileReply(r, r?.message ?? $"已开启「{captured.title}」1 小时免费试穿！", () => OpenShopPanel("cosmetics")), e => _toast(e)));
                            }
                        }, 0.48f);
                    trialBtn.Interactable = !inTrial;

                    BuyuUiToolkit.CreateRegisteredButton(card, _catalog, "primary", "购 买",
                        new Vector2(0.72f, 0.125f), Vector2.zero, () =>
                        {
                            BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "纯外观明码直购",
                                $"消耗 {captured.price:N0} {curLabel} 直接购买「{captured.title}」？\n承诺：combat_bonus == {captured.combat_bonus}，绝无抽卡。", () =>
                                {
                                    _host.StartCoroutine(_metaApi.BuyCosmetic(prof.player_id, captured.id, r =>
                                        HandleProfileReply(r, r?.message ?? $"已购买并佩戴「{captured.title}」！", () => OpenShopPanel("cosmetics")),
                                        e => _toast(e)));
                                }, "确认直购");
                        }, 0.48f);
                }
                else
                {
                    bool canGift = allowGift && !isFreeDefaultPet;
                    if (canGift)
                    {
                        BuyuUiToolkit.CreateRegisteredButton(card, _catalog, "secondary", "赠好友",
                            new Vector2(0.28f, 0.125f), Vector2.zero, () =>
                                OpenGiftTargetModal(prof, captured.id, captured.title, captured.price, curLabel, () => OpenShopPanel("cosmetics")), 0.48f);
                    }
                    BuyuUiToolkit.CreateRegisteredButton(card, _catalog, equipped ? "secondary" : "primary",
                        equipped ? (isFreeDefaultPet ? "默认伴宠" : "卸 下") : "佩 戴",
                        new Vector2(canGift ? 0.72f : 0.50f, 0.125f), Vector2.zero, () =>
                        {
                            string nextId = equipped && !isFreeDefaultPet ? "" : captured.id;
                            _host.StartCoroutine(_metaApi.EquipCosmetic(prof.player_id, captured.slot, nextId, r =>
                                HandleProfileReply(r, r?.message ?? "外观状态已更新！", () => OpenShopPanel("cosmetics")),
                                e => _toast(e)));
                        }, 0.50f);
                }
            }
        }

        private void OpenChoiceBoxPickerModal(PlayerProfileDto prof, MonetizationCatalogDto mon, SeasonalChoiceBoxDto box)
        {
            CloseSubModal();
            _activeSubModal = BuyuUiToolkit.CreateModalWindow(_overlayRoot, _catalog, $"{box.title} · 任选 1 件", false, CloseSubModal, out var body);
            FocusFirstSelectable(_activeSubModal);

            var hdr = BuyuUiToolkit.CreateText(body, "PickerHdr", _catalog.PrimaryFont,
                $"特惠 {box.price} 灵玉（原价 {box.original_price}）· 选定后直接永久解锁并佩戴（0 数值加成，免二次开箱）：",
                18, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            hdr.rectTransform.anchorMin = new Vector2(0.04f, 0.80f);
            hdr.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            hdr.rectTransform.offsetMin = hdr.rectTransform.offsetMax = Vector2.zero;

            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.78f), Vector2.zero, Vector2.zero);
            for (int i = 0; i < box.choice_ids.Count; i++)
            {
                int idx = i;
                string cid = box.choice_ids[i];
                var cos = mon.cosmetics?.FirstOrDefault(c => c.id == cid);
                string title = cos != null ? cos.title : cid;
                string desc = cos != null ? cos.description : "0 数值纯外观";
                bool owned = prof.owned_cosmetics != null && prof.owned_cosmetics.Contains(cid);

                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 92f);
                var icon = BuyuUiToolkit.CreateImage(row, "ChoiceIcon", _catalog.LoadSprite(cos != null ? cos.icon_id : box.icon_id));
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(58f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(64f, 64f);

                var txt = BuyuUiToolkit.CreateText(row, "ChoiceTxt", _catalog.PrimaryFont, $"{title}\n{desc}", 16, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.72f, 1f);
                txt.rectTransform.offsetMin = new Vector2(106f, 8f);
                txt.rectTransform.offsetMax = new Vector2(-8f, -8f);

                var pickBtn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, owned ? "secondary" : "primary",
                    owned ? "已拥有" : $"选它({box.price}玉)",
                    new Vector2(0.86f, 0.5f), Vector2.zero, () =>
                    {
                        _host.StartCoroutine(_metaApi.BuyChoiceBox(prof.player_id, box.id, idx, r =>
                        {
                            CloseSubModal();
                            HandleProfileReply(r, r?.message ?? $"已自选解锁「{title}」！", () => OpenShopPanel("cosmetics"));
                        }, e => _toast(e)));
                    }, 0.54f);
                pickBtn.Interactable = !owned;
            }
        }

        private void OpenGiftTargetModal(PlayerProfileDto prof, string targetId, string targetTitle, long price, string curLabel, Action onDone)
        {
            CloseSubModal();
            _activeSubModal = BuyuUiToolkit.CreateModalWindow(_overlayRoot, _catalog, $"好友赠礼 · {targetTitle}", false, CloseSubModal, out var body);
            FocusFirstSelectable(_activeSubModal);

            ulong defaultFriend = (prof.friend_ids != null && prof.friend_ids.Count > 0)
                ? prof.friend_ids[0]
                : (prof.player_id == 10001 ? 10002UL : 10001UL);

            var desc = BuyuUiToolkit.CreateText(body, "GiftDesc", _catalog.PrimaryFont,
                $"消耗 {price:N0} {curLabel} 向好友赠送「{targetTitle}」（0 数值加成，不破坏公平）\n好友将自动解锁入库并收到飞书贺礼邮件：",
                19, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            desc.rectTransform.anchorMin = desc.rectTransform.anchorMax = new Vector2(0.5f, 0.74f);
            desc.rectTransform.sizeDelta = new Vector2(640f, 84f);

            var friendInput = BuyuUiToolkit.CreateInputField(body, _catalog, "输入受赠好友 ID", defaultFriend.ToString(),
                new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(400f, 52f), InputField.ContentType.IntegerNumber);
            var greetInput = BuyuUiToolkit.CreateInputField(body, _catalog, "新春赠礼寄语", "祝道友新春招财、同桌爆金！",
                new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(480f, 52f));

            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", $"确认赠礼 ({price}{curLabel})",
                new Vector2(0.5f, 0.14f), Vector2.zero, () =>
                {
                    if (!ulong.TryParse(friendInput.text.Trim(), out ulong recipId) || recipId == 0 || recipId == prof.player_id)
                    {
                        _toast("请输入有效的其他好友 ID");
                        return;
                    }
                    string greeting = greetInput.text.Trim();
                    _host.StartCoroutine(_metaApi.GiftCosmetic(prof.player_id, recipId, targetId, greeting, r =>
                    {
                        CloseSubModal();
                        HandleProfileReply(r, r?.message ?? $"已向好友 #{recipId} 赠出「{targetTitle}」！", onDone);
                    }, e => _toast(e)));
                }, 0.80f);
        }

        private void RenderFairEntitlementsTab(RectTransform body, PlayerProfileDto prof)
        {
            var mon = _getMonetization?.Invoke() ?? BuyuMetaApiClient.CreateOfflineMonetizationCatalog();
            var platform = PlatformServiceRegistry.Active;
            bool allowIap = mon.compliance == null || mon.compliance.allow_iap;
            bool allowAd = (mon.compliance == null || mon.compliance.allow_voluntary_ad) && platform.MonetizationTier != PlatformMonetizationTier.BuyToPlayPlusDlc;
            bool hasAdFree = prof.entitlements != null && prof.entitlements.TryGetValue("ad_free_forever", out var af) && af;
            int weeklyCap = Math.Max(1, mon.voluntary_ad_weekly_cap > 0 ? mon.voluntary_ad_weekly_cap : 35);
            int adRem = Math.Max(0, weeklyCap - prof.voluntary_ad_claims_this_week);
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            int lightCardDays = prof.light_card_expires_at_ms > nowMs ? (int)((prof.light_card_expires_at_ms - nowMs) / 86400000L) : 0;

            string tierSummary = !allowIap
                ? $"当前端：{platform.DisplayName}（合规纯自愿激励模式 · 隐藏真钱内购 · 周池 {weeklyCap} 次无每日打卡）"
                : !allowAd
                    ? $"当前端：{platform.DisplayName}（PC/主机买断制 · 零广告 · 支持一人买断全桌共享主题 DLC）"
                    : $"当前端：{platform.DisplayName}（零强制插屏 · 周池 {weeklyCap} 次自愿激励 + 轻享卡/免广告特权）";
            string lcLine = lightCardDays > 0 ? $" · 轻享卡生效中（剩 {lightCardDays} 天，本周试穿 {prof.light_card_trial_used}/3）" : "";
            var policyTxt = BuyuUiToolkit.CreateText(body, "PolicyBanner", _catalog.PrimaryFont,
                $"{tierSummary}{lcLine}\n{mon.policy?.summary ?? "不肝不氪不打卡 · 零数值售卖 · 零强制插屏"}",
                17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
            policyTxt.rectTransform.anchorMin = new Vector2(0.03f, 0.72f);
            policyTxt.rectTransform.anchorMax = new Vector2(allowAd ? 0.56f : 0.97f, 0.85f);
            policyTxt.rectTransform.offsetMin = policyTxt.rectTransform.offsetMax = Vector2.zero;

            if (allowAd)
            {
                Action<string, string> claimPlacement = (placement, okFallback) =>
                {
                    if (hasAdFree)
                    {
                        _host.StartCoroutine(_metaApi.ClaimVoluntaryAdPlacement(prof.player_id, placement, "", r =>
                            HandleProfileReply(r, r?.message ?? okFallback, () => OpenShopPanel("fair")), e => _toast(e)));
                    }
                    else
                    {
                        platform.ShowVoluntaryRewardedAd(placement, (ok, _) =>
                        {
                            if (!ok) { _toast("未完成激励视频，未发放奖励"); return; }
                            _host.StartCoroutine(_metaApi.ClaimVoluntaryAdPlacement(prof.player_id, placement, "", r =>
                                HandleProfileReply(r, r?.message ?? okFallback, () => OpenShopPanel("fair")), e => _toast(e)));
                        });
                    }
                };
                var btn1 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, adRem > 0 ? "primary" : "secondary",
                    hasAdFree ? $"免广福礼({adRem})" : $"周池福礼({adRem})",
                    new Vector2(0.68f, 0.78f), Vector2.zero, () => claimPlacement("harbor_bonus", "福礼 +1,500 灵币已到账！"), 0.52f);
                btn1.Interactable = adRem > 0;

                var btn2 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, adRem > 0 ? "secondary" : "secondary",
                    hasAdFree ? "免广加码+3000" : "灵泉加码+3000",
                    new Vector2(0.88f, 0.78f), Vector2.zero, () => claimPlacement("relief_double", "灵泉加码 +3,000 灵币已到账！"), 0.52f);
                btn2.Interactable = adRem > 0;
            }

            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.70f), Vector2.zero, Vector2.zero);

            // Light Card Monthly / Quarterly Plans (0 daily check-in!)
            if (allowIap && mon.light_cards != null)
            {
                foreach (var lc in mon.light_cards)
                {
                    var row = BuyuUiToolkit.CreateListRow(list, _catalog, 108f);
                    var icon = BuyuUiToolkit.CreateImage(row, "LcIcon", _catalog.LoadSprite(lc.icon_id));
                    icon.preserveAspect = true;
                    icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    icon.rectTransform.anchoredPosition = new Vector2(66f, 0f);
                    icon.rectTransform.sizeDelta = new Vector2(72f, 72f);

                    var txt = BuyuUiToolkit.CreateText(row, "LcInfo", _catalog.PrimaryFont,
                        $"【零打卡轻享卡】{lc.title}  ·  {lc.price_display}\n{lc.description}",
                        17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
                    txt.rectTransform.anchorMin = Vector2.zero;
                    txt.rectTransform.anchorMax = new Vector2(0.75f, 1f);
                    txt.rectTransform.offsetMin = new Vector2(118f, 8f);
                    txt.rectTransform.offsetMax = new Vector2(-10f, -8f);

                    var capLc = lc;
                    BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "primary", lightCardDays > 0 ? "续期叠加" : "开通轻享",
                        new Vector2(0.89f, 0.5f), Vector2.zero, () =>
                        {
                            BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, capLc.title,
                                $"消耗 {capLc.price_jade} 灵玉开通「{capLc.title}」？\n立即一次性直赠 +{capLc.instant_bonus_jade} 灵玉 + 每周 {capLc.weekly_free_trials} 次随心试穿（0 数值、绝无每日打卡）。", () =>
                                {
                                    _host.StartCoroutine(_metaApi.BuyLightCard(prof.player_id, capLc.id, r =>
                                        HandleProfileReply(r, r?.message ?? $"已开通「{capLc.title}」！", () => OpenShopPanel("fair")), e => _toast(e)));
                                }, "确认开通");
                        }, 0.60f);
                }
            }

            if (allowIap && mon.entitlements != null)
            {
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
                        : offer.tier_scope == "pc_console_dlc" ? (offer.shares_for_table ? "【Steam/PC 一人买全桌同游】" : "【PC/主机 DLC】") : "【全端永不过期】";
                    var txt = BuyuUiToolkit.CreateText(row, "Info", _catalog.PrimaryFont,
                        $"{offer.title} {scopeTag}   ·   {offer.price_display}\n{offer.description}",
                        17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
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
                        }, 0.60f);
                    btn.Interactable = !owned;
                }
            }
        }

        // ==================== Table Celebration Fireworks Modal (4-Player Social Spectacle) ====================
        public void OpenTableCelebrationModal(ulong activeRoomId)
        {
            OpenWindow("同桌请客 · 财神烟花与茶席", false, out var body);
            var prof = _getProfile();
            var mon = _getMonetization?.Invoke() ?? BuyuMetaApiClient.CreateOfflineMonetizationCatalog();

            var hdr = BuyuUiToolkit.CreateText(body, "CelHdr", _catalog.PrimaryFont,
                $"当前灵玉：{prof.jade:N0} · 一人燃放全桌 4 人共享满屏特效并派发喜气红包（0 数值 · 每人周领上限 {mon.celebration_weekly_recv_cap:N0} 灵币防蹲点）",
                17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            hdr.rectTransform.anchorMin = new Vector2(0.04f, 0.80f);
            hdr.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            hdr.rectTransform.offsetMin = hdr.rectTransform.offsetMax = Vector2.zero;

            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.78f), Vector2.zero, Vector2.zero);
            var items = mon.table_celebrations ?? new List<TableCelebrationItemDto>();
            foreach (var cel in items)
            {
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 108f);
                var icon = BuyuUiToolkit.CreateImage(row, "CelIcon", _catalog.LoadSprite(cel.icon_id));
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(60f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(68f, 68f);

                var txt = BuyuUiToolkit.CreateText(row, "CelTxt", _catalog.PrimaryFont,
                    $"{cel.title}  ·  {cel.price_jade} 灵玉\n{cel.description}",
                    16, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.73f, 1f);
                txt.rectTransform.offsetMin = new Vector2(108f, 8f);
                txt.rectTransform.offsetMax = new Vector2(-8f, -8f);

                var capCel = cel;
                BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "primary", $"请全桌({cel.price_jade}玉)",
                    new Vector2(0.87f, 0.5f), Vector2.zero, () =>
                    {
                        if (activeRoomId == 0 && TriggerOfflineCelebration != null)
                        {
                            CloseAll();
                            TriggerOfflineCelebration(capCel.id);
                            return;
                        }
                        _host.StartCoroutine(_metaApi.TriggerTableCelebration(prof.player_id, activeRoomId, capCel.id, r =>
                        {
                            if (r == null || r.code != 0) { _toast(r?.error ?? "燃放失败"); return; }
                            if (r.profile != null) _setProfile(r.profile);
                            CloseAll();
                            _toast(r.message ?? $"已燃放「{capCel.title}」！");
                        }, e => _toast(e)));
                    }, 0.56f);
            }
        }

        public void OpenThemePackageSelectorModal()
        {
            OpenWindow("美术画风版本 · 按需拉取切换", true, out var body);
            var tm = BuyuThemeManager.Instance;
            var prof = _getProfile();
            int sea = GetCurrentSeaId?.Invoke() ?? CityPackageGate.Harbor;
            bool isPortrait = tm.ActiveOrientation == UiOrientation.Portrait;

            string defaultName = BuyuThemeManager.ToThemeDisplayName(tm.DefaultPriorityTheme);
            var hdr = BuyuUiToolkit.CreateText(body, "ThemePkgHdr", _catalog.PrimaryFont,
                tm.IsSingleThemeLocked
                    ? $"当前出包默认优先版本：【{defaultName}】（单版本锁定构建，其余版本未发布）"
                    : $"当前出包默认优先版本：【{defaultName}】 · 非优先版本不打入首包，选择目标版本后按需拉取远端资源包即可热切换",
                isPortrait ? 17 : 19, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            hdr.rectTransform.anchorMin = new Vector2(0.04f, 0.84f);
            hdr.rectTransform.anchorMax = new Vector2(0.96f, 0.97f);
            hdr.rectTransform.offsetMin = hdr.rectTransform.offsetMax = Vector2.zero;

            var versions = new (ThemeId id, string title, string styleDesc, string iconId)[]
            {
                (ThemeId.DaoQ, "道家Q版国风版 (dao_q)", "朱砂鎏金宣纸雕花 UI · 道家Q版护法灵宠 · 仙山龙宫海域", "icons/cannon-skin"),
                (ThemeId.CocCartoon, "欧美奇幻卡通版 (coc_cartoon)", "暖木石砖黄铜立体 UI · 部落风原创大头Q版伴宠 · 明亮翡翠海湾", "icons/chest"),
                (ThemeId.Native, "深海琉璃幻海版 (native)", "珍珠母贝珊瑚琉璃 UI · 晶莹海洋精灵伴宠 · 海底水晶珊瑚宫", "icons/shell"),
            };

            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, 0.14f), new Vector2(1f, 0.82f), Vector2.zero, Vector2.zero, 12f);
            foreach (var v in versions)
            {
                bool isCurrent = tm.ActiveTheme == v.id;
                bool isBuildDefault = tm.DefaultPriorityTheme == v.id;
                bool lockedOut = tm.IsSingleThemeLocked && !isCurrent;
                bool readyLocally = isCurrent || CityGate == null || CityGate.IsThemeReadyLocally(v.id, sea);
                long pendingBytes = readyLocally ? 0L : (CityGate?.EstimatePendingThemeBytes(v.id, sea) ?? -1L);

                string pkgBadge = isBuildDefault ? "【出包默认优先包】" : "【远端按需资源包】";
                string stateLine = isCurrent
                    ? "状态：当前正在使用"
                    : lockedOut
                        ? "状态：当前渠道单包已锁定关闭其他版本"
                        : readyLocally
                            ? "状态：本地资源已就绪（点击 0 等待秒切）"
                            : pendingBytes > 0
                                ? $"状态：未占用首包 · 需按需拉取 {pendingBytes / 1048576f:F1} MiB 远端资源包"
                                : "状态：未占用首包 · 点击按需拉取远端资源包并校验切换";

                var row = BuyuUiToolkit.CreateListRow(list, _catalog, isPortrait ? 132f : 114f, isCurrent);
                var icon = BuyuUiToolkit.CreateImage(row, "VerIc", _catalog.LoadSprite(v.iconId));
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(isPortrait ? 52f : 64f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(64f, 64f);

                var txt = BuyuUiToolkit.CreateText(row, "VerTxt", _catalog.PrimaryFont,
                    $"{v.title}  {pkgBadge}\n{v.styleDesc}\n{stateLine}",
                    isPortrait ? 17 : 19, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(isPortrait ? 0.70f : 0.76f, 1f);
                txt.rectTransform.offsetMin = new Vector2(isPortrait ? 96f : 116f, 6f);
                txt.rectTransform.offsetMax = new Vector2(-8f, -6f);

                string btnLabel = isCurrent ? "当前版本"
                                : lockedOut ? "已锁定"
                                : readyLocally ? "立即切换"
                                : "拉取并切换";
                ThemeId targetId = v.id;
                BuyuUiToolkit.CreateRegisteredButton(row, _catalog,
                    (isCurrent || lockedOut) ? "secondary" : "primary",
                    btnLabel,
                    new Vector2(isPortrait ? 0.85f : 0.88f, 0.5f), Vector2.zero, () =>
                    {
                        if (isCurrent) { _toast($"当前已是【{BuyuThemeManager.ToThemeDisplayName(targetId)}】"); return; }
                        if (lockedOut) { _toast("当前构建包已配置锁定单版本"); return; }
                        RequestTheme?.Invoke(targetId, () =>
                        {
                            if (prof != null)
                                _host.StartCoroutine(_metaApi.UpdateTutorialAndPrefs(prof.player_id, "", 0, tm.ActiveThemeKey, "", _ => { }, _ => { }));
                            _toast($"资源就绪，已切换至【{BuyuThemeManager.ToThemeDisplayName(targetId)}】");
                            OpenThemePackageSelectorModal();
                        });
                    }, isPortrait ? 0.56f : 0.64f);
            }

            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "secondary", "返回设置",
                new Vector2(0.5f, 0.06f), Vector2.zero, () => OpenSettingsPanel(false), 0.66f);
        }

        // ==================== Live 4-Player Shared Room Theme Switcher ====================
        public void OpenTableThemeSwitcherModal(ulong activeRoomId)
        {
            OpenWindow("同桌共享主题 · 局内切换", true, out var body);
            var prof = _getProfile();
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            bool hasLightCard = prof.light_card_expires_at_ms > nowMs;
            bool hasHostDlc = (prof.entitlement_list != null && (prof.entitlement_list.Contains("dlc_host_party_pack") || prof.entitlement_list.Contains("dlc_spring_palace_pack")))
                              || (prof.entitlements != null && ((prof.entitlements.TryGetValue("dlc_host_party_pack", out var d1) && d1) || (prof.entitlements.TryGetValue("dlc_spring_palace_pack", out var d2) && d2)));

            var hdr = BuyuUiToolkit.CreateText(body, "ThemeHdr", _catalog.PrimaryFont,
                $"一人开启全桌 4 位好友即时共享氛围（0 数值加成） · 权限：已拥有主题 / 1小时试穿 / 轻享卡{(hasLightCard ? "【已激活】" : "")} / 支持者DLC{(hasHostDlc ? "【已拥有】" : "")}",
                19, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            hdr.rectTransform.anchorMin = new Vector2(0.05f, 0.84f);
            hdr.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            hdr.rectTransform.offsetMin = hdr.rectTransform.offsetMax = Vector2.zero;

            var options = new (string themeId, string title, string desc, string iconId)[]
            {
                ("cos_room_spring_banquet", "新春聚宝海宴", "暖金招财祥云福灯，红火喜庆同桌贺岁（全桌 4 人共享）", "icons/multiplayer-v3/table-red-packet"),
                ("cos_room_dragon_palace_feast", "东海龙宫盛宴", "碧玉龙宫华灯氛围，一人拥有带免费好友全桌同游", "scenes/scene-palace"),
                ("", "还原默认海景", "恢复当前海域原生清爽水景界面", "icons/shell"),
            };

            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, 0.16f), new Vector2(1f, 0.82f), Vector2.zero, Vector2.zero);
            foreach (var opt in options)
            {
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 102f);
                var icon = BuyuUiToolkit.CreateImage(row, "ThemeIc", _catalog.LoadSprite(opt.iconId));
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(64f, 0f);
                icon.rectTransform.sizeDelta = new Vector2(66f, 66f);

                var txt = BuyuUiToolkit.CreateText(row, "ThemeTxt", _catalog.PrimaryFont, $"{opt.title}\n{opt.desc}", 20, BuyuUiToolkit.DarkInk);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = new Vector2(0.75f, 1f);
                txt.rectTransform.offsetMin = new Vector2(118f, 8f);
                txt.rectTransform.offsetMax = new Vector2(-10f, -8f);

                string capTheme = opt.themeId;
                string capTitle = opt.title;
                BuyuUiToolkit.CreateRegisteredButton(row, _catalog, string.IsNullOrEmpty(capTheme) ? "secondary" : "primary", "全桌切换",
                    new Vector2(0.88f, 0.5f), Vector2.zero, () =>
                    {
                        if (activeRoomId == 0)
                        {
                            ApplyOfflineTableTheme?.Invoke(capTheme);
                            CloseAll();
                            _toast($"离线预览已切换主题为【{capTitle}】！");
                            return;
                        }
                        _host.StartCoroutine(_metaApi.SetRoomSharedTheme(prof.player_id, activeRoomId, capTheme, r =>
                        {
                            if (r == null || r.code != 0) { _toast(r?.error ?? "切换主题失败"); return; }
                            CloseAll();
                            _toast(r.message ?? $"已为全桌切换主题【{capTitle}】！");
                        }, e => _toast(e)));
                    }, 0.62f);
            }

            if (activeRoomId > 0)
            {
                BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "复制邀友链接",
                    new Vector2(0.5f, 0.07f), Vector2.zero, () =>
                    {
                        PlatformServiceRegistry.Active.TriggerFriendInvite(activeRoomId, "好友开黑桌", _toast);
                    }, 0.74f);
            }
        }

        // ==================== Weekly WuXing Tide, Free 4-Choose-1 Sea Seal & Rotation Modes ====================
        public void OpenRotationAndSealPanel()
        {
            OpenWindow("五行潮汐 · 免费海印", true, out var body);
            var prof = _getProfile();
            var rot = GetRotationCatalog?.Invoke() ?? BuyuMetaApiClient.CreateOfflineRotationCatalog();
            var tide = rot.weekly_tides?.FirstOrDefault(t => t.affix_id == rot.active_tide_affix_id) ?? rot.weekly_tides?.FirstOrDefault();

            var hdr = BuyuUiToolkit.CreateText(body, "RotHdr", _catalog.PrimaryFont,
                tide != null
                    ? $"【本周潮汐 · {tide.title}】增益：{tide.positive_desc}  |  挑战：{tide.challenge_desc}\n{rot.fair_rule_note}"
                    : rot.fair_rule_note,
                17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
            hdr.rectTransform.anchorMin = new Vector2(0.03f, 0.80f);
            hdr.rectTransform.anchorMax = new Vector2(0.97f, 0.96f);
            hdr.rectTransform.offsetMin = hdr.rectTransform.offsetMax = Vector2.zero;

            var list = BuyuUiToolkit.CreateScrollContainer(body, Vector2.zero, new Vector2(1f, 0.78f), Vector2.zero, Vector2.zero);

            // Section 1: Free 4-Choose-1 Sea Seal (0 P2W, 0 RNG)
            if (rot.sea_seals != null)
            {
                foreach (var seal in rot.sea_seals)
                {
                    bool active = prof.equipped_sea_seal == seal.seal_id;
                    var row = BuyuUiToolkit.CreateListRow(list, _catalog, 92f);
                    var icon = BuyuUiToolkit.CreateImage(row, "SealIcon", _catalog.LoadSprite(seal.icon_id));
                    icon.preserveAspect = true;
                    icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    icon.rectTransform.anchoredPosition = new Vector2(58f, 0f);
                    icon.rectTransform.sizeDelta = new Vector2(62f, 62f);

                    var txt = BuyuUiToolkit.CreateText(row, "SealTxt", _catalog.PrimaryFont,
                        $"【免费海印 · {seal.title}】({seal.tag})  ·  {seal.description}\n共鸣：{seal.resonance_desc}",
                        16, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
                    txt.rectTransform.anchorMin = Vector2.zero;
                    txt.rectTransform.anchorMax = new Vector2(0.75f, 1f);
                    txt.rectTransform.offsetMin = new Vector2(106f, 6f);
                    txt.rectTransform.offsetMax = new Vector2(-8f, -6f);

                    uint sid = seal.seal_id;
                    var btn = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, active ? "secondary" : "primary",
                        active ? "已佩戴" : "免费切换",
                        new Vector2(0.88f, 0.5f), Vector2.zero, () =>
                        {
                            _host.StartCoroutine(_metaApi.EquipSeaSeal(prof.player_id, sid, r =>
                                HandleProfileReply(r, r?.message ?? $"已免费切换「{seal.title}」！", OpenRotationAndSealPanel), _ =>
                                {
                                    prof.equipped_sea_seal = sid;
                                    _setProfile(prof);
                                    OpenRotationAndSealPanel();
                                }));
                        }, 0.56f);
                    btn.Interactable = !active;
                }
            }

            // Section 2: 4 Weekly Rotation Fun Modes
            if (rot.rotation_modes != null)
            {
                foreach (var mode in rot.rotation_modes)
                {
                    var row = BuyuUiToolkit.CreateListRow(list, _catalog, 102f);
                    var icon = BuyuUiToolkit.CreateImage(row, "ModeIcon", _catalog.LoadSprite(mode.icon_id));
                    icon.preserveAspect = true;
                    icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    icon.rectTransform.anchoredPosition = new Vector2(58f, 0f);
                    icon.rectTransform.sizeDelta = new Vector2(66f, 66f);

                    string feat = mode.is_featured ? "【本周主推】" : "";
                    var txt = BuyuUiToolkit.CreateText(row, "ModeTxt", _catalog.PrimaryFont,
                        $"{feat}{mode.title}  ·  {mode.subtitle}\n{mode.description}",
                        16, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
                    txt.rectTransform.anchorMin = Vector2.zero;
                    txt.rectTransform.anchorMax = new Vector2(0.75f, 1f);
                    txt.rectTransform.offsetMin = new Vector2(106f, 6f);
                    txt.rectTransform.offsetMax = new Vector2(-8f, -6f);

                    uint mid = mode.mode_id;
                    BuyuUiToolkit.CreateRegisteredButton(row, _catalog, mode.is_featured ? "primary" : "secondary", "开黑入桌",
                        new Vector2(0.88f, 0.5f), Vector2.zero, () =>
                        {
                            CloseAll();
                            EnterRotationModeOnline?.Invoke(mid);
                        }, 0.56f);
                }
            }
        }

        // ==================== 20-mail (2-Column Inbox + Attachment Reader, matching 20-mail.png) ====================
        public void OpenMailPanel(ulong selectedMailId = 0)
        {
            OpenWindow("仙港飞书邮件", true, out var body);
            var prof = _getProfile();
            var mails = (prof.mails != null && prof.mails.Count > 0)
                ? prof.mails
                : new List<MailItemDto>
                {
                    new()
                    {
                        mail_id = 0,
                        title = "灵海驿站 · 开港迎新通知",
                        body = "道友安好！欢迎来到《灵海仙渔》。参与 4 人同桌 Boss 共斗、公平晋级大奖赛或收到好友赠礼时，所有战利品与分红都将通过仙港飞书自动送达此处，随时上线即可领取！",
                        reward_coins = 800,
                        reward_shards = 3,
                        reward_shells = 5,
                        claimed = true,
                    }
                };

            var selMail = mails.FirstOrDefault(m => m.mail_id == selectedMailId) ?? mails[0];
            bool hasUnclaimed = mails.Any(m => m.mail_id > 0 && !m.claimed);

            // Left (0..0.38): Inbox List + Bottom Claim-All CTA
            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, 0.14f), new Vector2(0.38f, 0.98f), Vector2.zero, Vector2.zero, 10f);
            foreach (var m in mails)
            {
                bool isSel = m.mail_id == selMail.mail_id;
                var row = BuyuUiToolkit.CreateListRow(list, _catalog, 96f, selected: isSel);
                var rowBtn = row.gameObject.AddComponent<Button>();
                ulong capMid = m.mail_id;
                rowBtn.onClick.AddListener(() => OpenMailPanel(capMid));

                var ic = BuyuUiToolkit.CreateImage(row, "Icon", _catalog.LoadSprite(m.claimed ? "icons/check" : "icons/mail"));
                ic.preserveAspect = true;
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                ic.rectTransform.anchoredPosition = new Vector2(52f, 0f);
                ic.rectTransform.sizeDelta = new Vector2(52f, 52f);

                string badge = m.claimed ? "已查收" : "★ 含未领附件";
                var txt = BuyuUiToolkit.CreateText(row, "MailTitle", _catalog.DisplayFont, $"{m.title}\n{badge}", 18,
                    isSel ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
                txt.rectTransform.anchorMin = Vector2.zero;
                txt.rectTransform.anchorMax = Vector2.one;
                txt.rectTransform.offsetMin = new Vector2(92f, 10f);
                txt.rectTransform.offsetMax = new Vector2(-18f, -10f);
            }

            var claimAll = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, hasUnclaimed ? "primary" : "secondary", "一键领取全部",
                new Vector2(0.19f, 0.06f), Vector2.zero, () =>
                {
                    _host.StartCoroutine(_metaApi.ClaimMail(prof.player_id, 0, r =>
                        HandleProfileReply(r, "全部邮件附件已领完！", () => OpenMailPanel(0)), e => _toast(e)));
                }, 0.72f);
            claimAll.Interactable = hasUnclaimed;

            // Right (0.40..1.00): Letter Reader + Attachment Cards
            var reader = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0.40f, 0.02f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero);

            var rTitle = BuyuUiToolkit.CreateText(reader, "LetterTitle", _catalog.DisplayFont, selMail.title, 28, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 18);
            rTitle.rectTransform.anchorMin = new Vector2(0.06f, 0.84f);
            rTitle.rectTransform.anchorMax = new Vector2(0.94f, 0.94f);
            rTitle.rectTransform.offsetMin = rTitle.rectTransform.offsetMax = Vector2.zero;

            var rSender = BuyuUiToolkit.CreateText(reader, "LetterSender", _catalog.PrimaryFont, "寄件人：灵海驿站   ·   永久保存不清理", 16, BuyuUiToolkit.MutedInk, TextAnchor.MiddleLeft);
            rSender.rectTransform.anchorMin = new Vector2(0.06f, 0.77f);
            rSender.rectTransform.anchorMax = new Vector2(0.94f, 0.84f);
            rSender.rectTransform.offsetMin = rSender.rectTransform.offsetMax = Vector2.zero;

            var rBody = BuyuUiToolkit.CreateText(reader, "LetterBody", _catalog.PrimaryFont, selMail.body, 20, BuyuUiToolkit.DarkInk, TextAnchor.UpperLeft, bestFit: true, minBestFit: 14);
            rBody.rectTransform.anchorMin = new Vector2(0.06f, 0.52f);
            rBody.rectTransform.anchorMax = new Vector2(0.94f, 0.74f);
            rBody.rectTransform.offsetMin = rBody.rectTransform.offsetMax = Vector2.zero;

            var rib = BuyuUiToolkit.CreateSectionRibbon(reader, _catalog, "附件奖励", 240f, 40f);
            rib.anchorMin = rib.anchorMax = new Vector2(0.5f, 0.46f);
            rib.anchoredPosition = Vector2.zero;

            // 3 Attachment Cards
            var attachments = new List<(string icon, string label)>();
            if (selMail.reward_coins > 0) attachments.Add(("icons/coin-pouch", $"灵币 ×{selMail.reward_coins:N0}"));
            if (selMail.reward_shards > 0) attachments.Add(("icons/jade-shard", $"灵玉碎片 ×{selMail.reward_shards}"));
            if (selMail.reward_shells > 0) attachments.Add(("icons/shell", $"东海灵贝 ×{selMail.reward_shells}"));
            for (int i = 0; i < attachments.Count; i++)
            {
                float cx = 0.5f + (i - (attachments.Count - 1) * 0.5f) * 0.28f;
                var aCard = BuyuUiToolkit.CreateGridCard(reader, _catalog, false);
                aCard.anchorMin = aCard.anchorMax = new Vector2(cx, 0.29f);
                aCard.sizeDelta = new Vector2(180f, 162f);

                var aIc = BuyuUiToolkit.CreateImage(aCard, "AttIc", _catalog.LoadSprite(attachments[i].icon));
                aIc.preserveAspect = true;
                aIc.rectTransform.anchorMin = aIc.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
                aIc.rectTransform.sizeDelta = new Vector2(80f, 80f);

                var aLbl = BuyuUiToolkit.CreateText(aCard, "AttLbl", _catalog.DisplayFont, attachments[i].label, 16, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                aLbl.rectTransform.anchorMin = new Vector2(0.08f, 0.10f);
                aLbl.rectTransform.anchorMax = new Vector2(0.92f, 0.28f);
                aLbl.rectTransform.offsetMin = aLbl.rectTransform.offsetMax = Vector2.zero;
            }

            bool canClaimThis = selMail.mail_id > 0 && !selMail.claimed;
            ulong selId = selMail.mail_id;
            var claimBtn = BuyuUiToolkit.CreateRegisteredButton(reader, _catalog, canClaimThis ? "primary" : "secondary",
                canClaimThis ? "领取附件" : "已查收",
                new Vector2(0.5f, 0.09f), Vector2.zero, () =>
                {
                    _host.StartCoroutine(_metaApi.ClaimMail(prof.player_id, selId, r =>
                        HandleProfileReply(r, "邮件附件已领取！", () => OpenMailPanel(selId)), e => _toast(e)));
                }, 0.72f);
            claimBtn.Interactable = canClaimThis;
        }

        // ==================== 21-friends (2-Column Roster + Scenic Pier Friend Showcase, matching 21-friends-v2.png) ====================
        public void OpenFriendsPanel(ulong selectedFriendId = 0)
        {
            if (RequestFeature?.Invoke("friends", () => OpenFriendsPanel(selectedFriendId)) == true) return;
            OpenWindow("道友与同桌组队", true, out var body);
            var prof = _getProfile();

            // Top bar: Add Friend ID + Private Room
            ulong suggestedId = prof.player_id == 10001 ? 10002UL : 10001UL;
            var idInput = BuyuUiToolkit.CreateInputField(body, _catalog, $"输入道友 ID (如 {suggestedId})", suggestedId.ToString(),
                new Vector2(0.16f, 0.94f), Vector2.zero, new Vector2(310f, 52f), InputField.ContentType.IntegerNumber);
            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "添加道友",
                new Vector2(0.38f, 0.94f), Vector2.zero, () =>
                {
                    if (!ulong.TryParse(idInput.text.Trim(), out ulong fid) || fid == 0 || fid == prof.player_id)
                    {
                        _toast("请输入有效的其他道友 ID");
                        return;
                    }
                    _host.StartCoroutine(_metaApi.AddFriend(prof.player_id, fid, _ =>
                    {
                        _toast($"已添加道友 #{fid}！");
                        OpenFriendsPanel(fid);
                    }, e => _toast(e)));
                }, 0.62f);
            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "secondary", "开好友私密桌",
                new Vector2(0.60f, 0.94f), Vector2.zero, () => OpenCreatePrivateRoomModal(DomainSeaZone.ShallowShores), 0.64f);

            // Left (0..0.44): Friend Roster List; Right (0.46..1.00): Selected Friend Detail Showcase
            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, 0.02f), new Vector2(0.44f, 0.87f), Vector2.zero, Vector2.zero, 10f);
            var detailHostGo = new GameObject("FriendDetailHost", typeof(RectTransform));
            detailHostGo.transform.SetParent(body, false);
            var detailHost = detailHostGo.GetComponent<RectTransform>();
            detailHost.anchorMin = new Vector2(0.46f, 0.02f);
            detailHost.anchorMax = new Vector2(1f, 0.87f);
            detailHost.offsetMin = detailHost.offsetMax = Vector2.zero;

            var renderedRows = new List<GameObject>();
            Action<List<FriendEntryDto>, ulong> renderFriends = null;
            renderFriends = (friendsList, activeFid) =>
            {
                foreach (var go in renderedRows) if (go != null) UnityEngine.Object.Destroy(go);
                renderedRows.Clear();
                for (int i = detailHost.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.Destroy(detailHost.GetChild(i).gameObject);

                if (friendsList == null || friendsList.Count == 0) return;
                var sel = friendsList.FirstOrDefault(x => x.player_id == activeFid) ?? friendsList[0];

                foreach (var f in friendsList)
                {
                    bool isSel = f.player_id == sel.player_id;
                    var row = BuyuUiToolkit.CreateListRow(list, _catalog, 102f, selected: isSel);
                    renderedRows.Add(row.gameObject);
                    var rBtn = row.gameObject.AddComponent<Button>();
                    ulong capFid = f.player_id;
                    var capList = friendsList;
                    rBtn.onClick.AddListener(() => renderFriends(capList, capFid));

                    var med = BuyuUiToolkit.CreateItemMedallion(row, _catalog, _catalog.GetPortraitId(f.portrait_index), 74f);
                    med.anchorMin = med.anchorMax = new Vector2(0f, 0.5f);
                    med.anchoredPosition = new Vector2(56f, 0f);

                    string statusText = f.online && f.room_id > 0 ? $"● 捕鱼中 · #{f.room_id}" : (f.online ? "● 在线 · 仙港大厅" : "○ 离线");
                    var txt = BuyuUiToolkit.CreateText(row, "Info", _catalog.DisplayFont, $"{f.display_name} (#{f.player_id})\n{statusText}", 18,
                        isSel ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
                    txt.rectTransform.anchorMin = Vector2.zero;
                    txt.rectTransform.anchorMax = Vector2.one;
                    txt.rectTransform.offsetMin = new Vector2(106f, 10f);
                    txt.rectTransform.offsetMax = new Vector2(-16f, -10f);
                }

                // Build Right Detail Panel matching 21-friends-v2.png
                var detail = BuyuUiToolkit.CreateDetailPanel(detailHost, _catalog, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var avMed = BuyuUiToolkit.CreateItemMedallion(detail, _catalog, _catalog.GetPortraitId(sel.portrait_index), 124f);
                avMed.anchorMin = avMed.anchorMax = new Vector2(0.16f, 0.82f);
                avMed.anchoredPosition = Vector2.zero;

                var fName = BuyuUiToolkit.CreateText(detail, "FName", _catalog.DisplayFont, $"{sel.display_name}  (#{sel.player_id})", 26, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 16);
                fName.rectTransform.anchorMin = new Vector2(0.30f, 0.83f);
                fName.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
                fName.rectTransform.offsetMin = fName.rectTransform.offsetMax = Vector2.zero;

                string seaTitle = _catalog.GetSeaSpec((DomainSeaZone)Math.Max(1u, sel.sea_zone)).Title;
                string fStat = sel.online && sel.room_id > 0 ? $"● 捕鱼中  ·  {seaTitle}（房间 #{sel.room_id}）" : (sel.online ? "● 在线  ·  仙港大厅待机" : "○ 离线  ·  可发私密桌邀请");
                var fSub = BuyuUiToolkit.CreateText(detail, "FSub", _catalog.PrimaryFont, fStat, 18,
                    sel.online ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.MutedInk, TextAnchor.MiddleLeft);
                fSub.rectTransform.anchorMin = new Vector2(0.30f, 0.74f);
                fSub.rectTransform.anchorMax = new Vector2(0.94f, 0.83f);
                fSub.rectTransform.offsetMin = fSub.rectTransform.offsetMax = Vector2.zero;

                var sceneCard = BuyuUiToolkit.CreateGridCard(detail, _catalog, false);
                sceneCard.anchorMin = new Vector2(0.06f, 0.22f);
                sceneCard.anchorMax = new Vector2(0.94f, 0.69f);
                sceneCard.offsetMin = sceneCard.offsetMax = Vector2.zero;

                var pierImg = BuyuUiToolkit.CreateImage(sceneCard, "PierArt",
                    _catalog.LoadSprite(_catalog.HasAsset(BuyuArtCatalog.V4SigninFishingHero) ? BuyuArtCatalog.V4SigninFishingHero : "scenes/scene-harbor"));
                pierImg.preserveAspect = true;
                pierImg.rectTransform.anchorMin = new Vector2(0.04f, 0.06f);
                pierImg.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
                pierImg.rectTransform.offsetMin = pierImg.rectTransform.offsetMax = Vector2.zero;

                ulong joinRid = sel.room_id;
                var joinSea = (DomainSeaZone)Math.Max(1u, sel.sea_zone);
                BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "primary",
                    sel.online && joinRid > 0 ? "一键跟桌同游" : "邀友开私密桌",
                    new Vector2(0.33f, 0.11f), Vector2.zero, () =>
                    {
                        if (sel.online && joinRid > 0) { CloseAll(); _enterSeaOnline(joinSea, joinRid); }
                        else OpenCreatePrivateRoomModal(joinSea);
                    }, 0.68f);
                BuyuUiToolkit.CreateRegisteredButton(detail, _catalog, "secondary", "复制邀友链接",
                    new Vector2(0.71f, 0.11f), Vector2.zero, () =>
                    {
                        ulong curRoom = GetActiveRoomId != null ? GetActiveRoomId() : 0;
                        PlatformServiceRegistry.Active.TriggerFriendInvite(curRoom, "好友开黑桌", _toast);
                    }, 0.64f);
            };

            // Pre-populate with friendly Daoist companions so offline view matches 21-friends-v2.png cleanly
            var fallbackFriends = new List<FriendEntryDto>
            {
                new() { player_id = 20001, display_name = "渔舟客", portrait_index = 0, online = true, room_id = 1001, sea_zone = 1 },
                new() { player_id = 20002, display_name = "天蓬招财君", portrait_index = 13, online = true, room_id = 0, sea_zone = 2 },
                new() { player_id = 20003, display_name = "风火小哪吒", portrait_index = 14, online = false, room_id = 0, sea_zone = 3 },
            };
            renderFriends(fallbackFriends, selectedFriendId);

            _host.StartCoroutine(_metaApi.ListFriends(prof.player_id, resp =>
            {
                if (list == null) return;
                if (resp?.friends != null && resp.friends.Count > 0)
                    renderFriends(resp.friends, selectedFriendId);
            }, _ => { }));
        }

        // ==================== 22-ranking (Ranked List + 1:1 Champion Podium Showcase, matching 22-ranking.png) ====================
        public void OpenRankingPanel(string tab = "coins")
        {
            if (RequestFeature?.Invoke("ranking", () => OpenRankingPanel(tab)) == true) return;
            OpenWindow("灵海仙渔排行榜", true, out var body);
            var prof = _getProfile();
            var t1 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "灵币财富榜",
                new Vector2(0.13f, 0.94f), Vector2.zero, () => OpenRankingPanel("coins"), 0.66f);
            t1.Selected = tab == "coins";
            var t2 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "捕鱼战绩榜",
                new Vector2(0.37f, 0.94f), Vector2.zero, () => OpenRankingPanel("captures"), 0.66f);
            t2.Selected = tab == "captures";
            var t3 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "单次爆金榜",
                new Vector2(0.62f, 0.94f), Vector2.zero, () => OpenRankingPanel("biggest"), 0.66f);
            t3.Selected = tab == "biggest";
            var t4 = BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "tab", "赛事段位榜",
                new Vector2(0.87f, 0.94f), Vector2.zero, () => OpenRankingPanel("tournament"), 0.66f);
            t4.Selected = tab == "tournament";

            string unit = tab == "captures" ? " 条" : tab == "tournament" ? " 分" : " 灵币";
            string tabHeading = tab == "captures" ? "本周渔获" : tab == "biggest" ? "单次爆金" : tab == "tournament" ? "赛事段位" : "仙囊灵币";

            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, 0.02f), new Vector2(0.57f, 0.87f), Vector2.zero, Vector2.zero, 10f);
            var podiumHostGo = new GameObject("ChampionPodiumHost", typeof(RectTransform));
            podiumHostGo.transform.SetParent(body, false);
            var podiumHost = podiumHostGo.GetComponent<RectTransform>();
            podiumHost.anchorMin = new Vector2(0.59f, 0.02f);
            podiumHost.anchorMax = new Vector2(1f, 0.87f);
            podiumHost.offsetMin = podiumHost.offsetMax = Vector2.zero;

            var renderedRows = new List<GameObject>();
            Action<List<RankEntryDto>> renderRanking = entries =>
            {
                foreach (var go in renderedRows) if (go != null) UnityEngine.Object.Destroy(go);
                renderedRows.Clear();
                for (int i = podiumHost.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.Destroy(podiumHost.GetChild(i).gameObject);

                if (entries == null || entries.Count == 0) return;

                foreach (var e in entries)
                {
                    bool isMe = e.player_id == prof.player_id;
                    var row = BuyuUiToolkit.CreateListRow(list, _catalog, 88f, selected: isMe);
                    renderedRows.Add(row.gameObject);

                    if (e.rank <= 3)
                    {
                        string medal = e.rank == 1 ? "ornaments/medal-gold" : e.rank == 2 ? "ornaments/medal-silver" : "ornaments/medal-bronze";
                        var mImg = BuyuUiToolkit.CreateImage(row, "Medal", _catalog.LoadSprite(medal));
                        mImg.preserveAspect = true;
                        mImg.rectTransform.anchorMin = mImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                        mImg.rectTransform.anchoredPosition = new Vector2(48f, 0f);
                        mImg.rectTransform.sizeDelta = new Vector2(52f, 52f);
                    }
                    else
                    {
                        var rTxt = BuyuUiToolkit.CreateText(row, "RankNum", _catalog.DisplayFont, $"#{e.rank}", 22, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                        rTxt.rectTransform.anchorMin = rTxt.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                        rTxt.rectTransform.anchoredPosition = new Vector2(48f, 0f);
                        rTxt.rectTransform.sizeDelta = new Vector2(56f, 36f);
                    }

                    var pImg = BuyuUiToolkit.CreateImage(row, "Portrait", _catalog.LoadSprite(_catalog.GetPortraitId(e.portrait_index)));
                    pImg.preserveAspect = true;
                    pImg.rectTransform.anchorMin = pImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    pImg.rectTransform.anchoredPosition = new Vector2(110f, 0f);
                    pImg.rectTransform.sizeDelta = new Vector2(54f, 54f);

                    var nameLbl = BuyuUiToolkit.CreateText(row, "Name", _catalog.DisplayFont,
                        isMe ? $"{e.display_name}（我）" : e.display_name, 20,
                        isMe ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 13);
                    nameLbl.rectTransform.anchorMin = Vector2.zero;
                    nameLbl.rectTransform.anchorMax = new Vector2(0.62f, 1f);
                    nameLbl.rectTransform.offsetMin = new Vector2(150f, 8f);
                    nameLbl.rectTransform.offsetMax = new Vector2(-6f, -8f);

                    var scoreLbl = BuyuUiToolkit.CreateText(row, "Score", _catalog.DisplayFont, $"{e.score:N0}{unit}", 20, BuyuUiToolkit.InkAmber, TextAnchor.MiddleRight, bestFit: true, minBestFit: 13);
                    scoreLbl.rectTransform.anchorMin = new Vector2(0.62f, 0f);
                    scoreLbl.rectTransform.anchorMax = Vector2.one;
                    scoreLbl.rectTransform.offsetMin = new Vector2(6f, 8f);
                    scoreLbl.rectTransform.offsetMax = new Vector2(-28f, -8f);
                }

                // Right 1:1 Champion Podium Showcase driven strictly by BuyuUiFidelityV4Layout.rankingChampionPodium!
                var champ = entries[0];
                var pLayout = BuyuUiFidelityV4Layout.Load().rankingChampionPodium;
                var podRootGo = new GameObject("RankingChampionPodium", typeof(RectTransform));
                podRootGo.transform.SetParent(podiumHost, false);
                var podRt = podRootGo.GetComponent<RectTransform>();
                podRt.anchorMin = podRt.anchorMax = new Vector2(0.5f, 0.52f);
                podRt.sizeDelta = new Vector2(pLayout.size[0], pLayout.size[1]);

                // 1) Mount #1 Champion portrait behind the transparent crown hole
                var avMask = new GameObject("ChampAvatarSocket", typeof(RectTransform), typeof(RectMask2D));
                avMask.transform.SetParent(podRt, false);
                var avMaskRt = avMask.GetComponent<RectTransform>();
                BuyuUiToolkit.PlaceTopLeftRect(avMaskRt, pLayout.avatarSocketRect);

                var avBg = BuyuUiToolkit.CreateImage(avMaskRt, "GlowBg", _catalog.LoadSprite(BuyuArtCatalog.V3CardIvorySelected));
                BuyuUiToolkit.StretchFull(avBg.rectTransform);
                var avImg = BuyuUiToolkit.CreateImage(avMaskRt, "ChampPortrait", _catalog.LoadSprite(_catalog.GetPortraitId(champ.portrait_index)));
                avImg.preserveAspect = true;
                avImg.rectTransform.anchorMin = avImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                avImg.rectTransform.sizeDelta = new Vector2(182f, 182f);

                // 2) 1:1 Sculpted Champion Podium Frame over avatar edge
                var podFrame = BuyuUiToolkit.CreateImage(podRt, "PodiumFrame",
                    _catalog.LoadSprite(_catalog.HasAsset(BuyuArtCatalog.V4RankingChampionPodium) ? BuyuArtCatalog.V4RankingChampionPodium : BuyuArtCatalog.V3DetailPanelIvory));
                podFrame.type = Image.Type.Simple;
                BuyuUiToolkit.StretchFull(podFrame.rectTransform);

                // 3) Champion Name in ivory ribbon & Score in emerald laurel banner
                var cName = BuyuUiToolkit.CreateText(podRt, "ChampName", _catalog.DisplayFont, champ.display_name, 24, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 15);
                BuyuUiToolkit.PlaceTopLeftRect(cName.rectTransform, pLayout.nameRect);

                var cSub = BuyuUiToolkit.CreateText(podRt, "ChampSub", _catalog.PrimaryFont, $"榜首 · {tabHeading}", 16, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
                BuyuUiToolkit.AddTextShadow(cSub, 0.80f);
                BuyuUiToolkit.PlaceTopLeftRect(cSub.rectTransform, pLayout.scoreTitleRect);

                var cVal = BuyuUiToolkit.CreateText(podRt, "ChampVal", _catalog.DisplayFont, $"{champ.score:N0}{unit}", 32, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 18);
                BuyuUiToolkit.AddTextOutline(cVal, 0.85f);
                BuyuUiToolkit.PlaceTopLeftRect(cVal.rectTransform, pLayout.scoreValueRect);
            };

            // Pre-populate realistic sample leaderboard + local player's real score when offline
            long myScore = tab == "captures" ? Math.Max(36L, prof.total_caught)
                : tab == "biggest" ? Math.Max(6800L, prof.biggest_catch)
                : tab == "tournament" ? Math.Max(120L, prof.tournament_points)
                : prof.coins;
            var fallback = new List<RankEntryDto>
            {
                new() { rank = 1, player_id = 20001, display_name = "渔舟客", portrait_index = 6, score = Math.Max(myScore + 12680, 32680) },
                new() { rank = 2, player_id = 20002, display_name = "青荷仙子", portrait_index = 1, score = Math.Max(myScore + 7450, 27450) },
                new() { rank = 3, player_id = 20003, display_name = "云帆道人", portrait_index = 8, score = Math.Max(myScore + 4980, 24980) },
                new() { rank = 4, player_id = 20004, display_name = "海棠渔仙", portrait_index = 2, score = Math.Max(myScore + 1300, 21300) },
                new() { rank = 5, player_id = prof.player_id, display_name = prof.display_name, portrait_index = prof.portrait_index, score = myScore },
            };
            renderRanking(fallback);

            _host.StartCoroutine(_metaApi.GetRanking(tab, resp =>
            {
                if (list == null) return;
                if (resp?.entries != null && resp.entries.Count > 0)
                    renderRanking(resp.entries);
            }, _ => { }));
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

        // ==================== 23-profile (Hero Showcase + Modernized Right Detail Card & Faction Roster, matching 23-profile.png) ====================
        public void OpenProfilePanel(string heroTab = null)
        {
            if (RequestFeature?.Invoke("profile", () => OpenProfilePanel(heroTab)) == true) return;
            OpenWindow("道友资料与护法名将", true, out var body);
            var prof = _getProfile();

            bool isClassics = _catalog.TryGetClassicsHero(prof.portrait_index, out var activeHero);
            if (string.IsNullOrEmpty(heroTab))
                heroTab = isClassics ? activeHero.Faction : "三国";

            // Left Showcase (0..0.32): Standing Hero / DaoChild + Active Guardian Blessing Card
            var leftCard = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0f, 0.02f), new Vector2(0.32f, 0.98f), Vector2.zero, Vector2.zero);
            if (isClassics)
            {
                var heroGo = new GameObject("ClassicsHeroPreview", typeof(RectTransform), typeof(Image), typeof(BuyuHeroIdleBob));
                heroGo.transform.SetParent(leftCard, false);
                var heroImg = heroGo.GetComponent<Image>();
                heroImg.sprite = _catalog.LoadSprite(activeHero.AssetId);
                heroImg.preserveAspect = true;
                heroImg.raycastTarget = false;
                heroImg.rectTransform.anchorMin = heroImg.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
                heroImg.rectTransform.sizeDelta = new Vector2(320f, 320f);
            }
            else
            {
                var daoGo = new GameObject("DaoFullAnim", typeof(RectTransform), typeof(Image));
                daoGo.transform.SetParent(leftCard, false);
                var dao = daoGo.GetComponent<Image>();
                dao.preserveAspect = true;
                dao.raycastTarget = false;
                // BuyuClipPlayer uses bottom-center feet pivot -> anchor at y=0.36 so DaoChild stands cleanly centered above blessing box
                dao.rectTransform.anchorMin = dao.rectTransform.anchorMax = new Vector2(0.5f, 0.36f);
                dao.rectTransform.sizeDelta = new Vector2(240f, 340f);
                var daoPlayer = daoGo.AddComponent<BuyuClipPlayer>();
                daoPlayer.Target = dao;
                daoPlayer.SetClip(_catalog.GetClip("dao-child/idle"), autoPlay: true);
            }

            var blessBox = BuyuUiToolkit.CreateGridCard(leftCard, _catalog, true);
            blessBox.anchorMin = new Vector2(0.06f, 0.05f);
            blessBox.anchorMax = new Vector2(0.94f, 0.28f);
            blessBox.offsetMin = blessBox.offsetMax = Vector2.zero;

            var abIcon = BuyuUiToolkit.CreateImage(blessBox, "ActiveAbilityIcon", _catalog.LoadSprite(_catalog.GetAbilityIconId(prof.portrait_index)));
            abIcon.preserveAspect = true;
            abIcon.rectTransform.anchorMin = abIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            abIcon.rectTransform.anchoredPosition = new Vector2(46f, 0f);
            abIcon.rectTransform.sizeDelta = new Vector2(64f, 64f);

            string blessingLine = isClassics
                ? $"【{activeHero.Name} · {activeHero.BlessingName}】\n{activeHero.BlessingDesc}"
                : "【青云渔仙 · 聚气仙缘】\n捕鱼仙气蓄力 +20%，更快点燃狂暴";
            var heroBadge = BuyuUiToolkit.CreateText(blessBox, "HeroBlessing", _catalog.PrimaryFont, blessingLine, 15, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
            heroBadge.rectTransform.anchorMin = Vector2.zero;
            heroBadge.rectTransform.anchorMax = Vector2.one;
            heroBadge.rectTransform.offsetMin = new Vector2(88f, 10f);
            heroBadge.rectTransform.offsetMax = new Vector2(-12f, -10f);

            // Right Card (0.34..1.00): Identity + Equipped Cannon Strip + KPIs + 4-Faction Hero Selector (ZERO legacy list-row!)
            var rightCard = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0.34f, 0.02f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero);

            var avMed = BuyuUiToolkit.CreateItemMedallion(rightCard, _catalog, _catalog.GetPortraitId(prof.portrait_index), 104f);
            avMed.anchorMin = avMed.anchorMax = new Vector2(0.09f, 0.87f);
            avMed.anchoredPosition = Vector2.zero;

            int discovered = prof.encyclopedia != null ? prof.encyclopedia.Count : 0;
            int unlockedCannons = prof.cannons != null ? prof.cannons.Count(c => c.unlocked) : 1;
            var curCannonArt = _catalog.GetCannonByIndex(Math.Max(1u, prof.equipped_cannon));

            var idTitle = BuyuUiToolkit.CreateText(rightCard, "IdTitle", _catalog.DisplayFont,
                $"{prof.display_name}   (ID: {prof.player_id})", 24, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 16);
            idTitle.rectTransform.anchorMin = new Vector2(0.18f, 0.87f);
            idTitle.rectTransform.anchorMax = new Vector2(0.62f, 0.95f);
            idTitle.rectTransform.offsetMin = idTitle.rectTransform.offsetMax = Vector2.zero;

            var kpiLine = BuyuUiToolkit.CreateText(rightCard, "KpiLine", _catalog.PrimaryFont,
                $"当前仙炮：{curCannonArt.name} ({unlockedCannons}/6)  ·  图鉴：{discovered}/36  ·  生涯捕鱼：{prof.total_caught}  ·  最高爆金：{prof.biggest_catch:N0}",
                16, BuyuUiToolkit.InkAmber, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
            kpiLine.rectTransform.anchorMin = new Vector2(0.18f, 0.79f);
            kpiLine.rectTransform.anchorMax = new Vector2(0.95f, 0.87f);
            kpiLine.rectTransform.offsetMin = kpiLine.rectTransform.offsetMax = Vector2.zero;

            var nameInput = BuyuUiToolkit.CreateInputField(rightCard, _catalog, "输入新道号 (最多12字)", prof.display_name,
                new Vector2(0.41f, 0.72f), Vector2.zero, new Vector2(360f, 48f));
            nameInput.characterLimit = 12;
            BuyuUiToolkit.CreateRegisteredButton(rightCard, _catalog, "primary", "修改道号",
                new Vector2(0.76f, 0.72f), Vector2.zero, () =>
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
                }, 0.58f);

            // 4-Faction Hero Roster Tabs
            string[] factions = { "三国", "水浒", "西游", "仙港" };
            string[] tabLabels = { "三国名将", "水浒好汉", "西游仙将", "仙港渔仙" };
            for (int t = 0; t < factions.Length; t++)
            {
                string fKey = factions[t];
                var tabBtn = BuyuUiToolkit.CreateRegisteredButton(rightCard, _catalog, "tab", tabLabels[t],
                    new Vector2(0.16f + t * 0.225f, 0.60f), Vector2.zero, () => OpenProfilePanel(fKey), 0.62f);
                tabBtn.Selected = string.Equals(heroTab, fKey, StringComparison.Ordinal);
            }

            if (string.Equals(heroTab, "仙港", StringComparison.Ordinal))
            {
                var grid = BuyuUiToolkit.CreateScrollGridContainer(rightCard, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.53f),
                    new Vector2(180f, 148f), new Vector2(16f, 14f), 3);
                for (uint i = 0; i < 6; i++)
                {
                    uint pidx = i;
                    var avCard = BuyuUiToolkit.CreateGridCard(grid, _catalog, prof.portrait_index == pidx, () =>
                    {
                        _host.StartCoroutine(_metaApi.UpdateProfile(prof.player_id, prof.display_name, pidx, r =>
                            HandleProfileReply(r, "已切换仙港渔仙！神通【聚气仙缘】生效", () => OpenProfilePanel("仙港")), _ =>
                            {
                                prof.portrait_index = pidx;
                                _setProfile(prof);
                                OpenProfilePanel("仙港");
                            }));
                    });
                    var face = BuyuUiToolkit.CreateImage(avCard, "Face", _catalog.LoadSprite(_catalog.GetPortraitId(pidx)));
                    face.preserveAspect = true;
                    face.rectTransform.anchorMin = face.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    face.rectTransform.sizeDelta = new Vector2(104f, 104f);
                }
                return;
            }

            var heroListHost = BuyuUiToolkit.CreateScrollContainer(rightCard, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.53f), Vector2.zero, Vector2.zero, 10f);
            var hList = _catalog.ClassicsHeroes.Where(h => string.Equals(h.Faction, heroTab, StringComparison.Ordinal)).ToList();
            foreach (var h in hList)
            {
                uint pidx = h.PortraitIndex;
                bool isSel = prof.portrait_index == pidx;
                var row = BuyuUiToolkit.CreateListRow(heroListHost, _catalog, 96f, selected: isSel);
                var rBtn = row.gameObject.AddComponent<Button>();

                var face = BuyuUiToolkit.CreateItemMedallion(row, _catalog, h.PortraitAssetId, 74f);
                face.anchorMin = face.anchorMax = new Vector2(0f, 0.5f);
                face.anchoredPosition = new Vector2(54f, 0f);

                var hLbl = BuyuUiToolkit.CreateText(row, "HeroLabel", _catalog.PrimaryFont,
                    $"{h.Name}（{h.Title}） · 神通【{h.BlessingName}】\n{h.BlessingDesc}", 17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
                hLbl.rectTransform.anchorMin = Vector2.zero;
                hLbl.rectTransform.anchorMax = Vector2.one;
                hLbl.rectTransform.offsetMin = new Vector2(102f, 8f);
                hLbl.rectTransform.offsetMax = new Vector2(-92f, -8f);

                var abilityIcon = BuyuUiToolkit.CreateImage(row, "AbilityIcon", _catalog.LoadSprite(h.AbilityIconId));
                abilityIcon.preserveAspect = true;
                abilityIcon.rectTransform.anchorMin = abilityIcon.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                abilityIcon.rectTransform.anchoredPosition = new Vector2(-46f, 0f);
                abilityIcon.rectTransform.sizeDelta = new Vector2(60f, 60f);

                string heroName = h.Name;
                string heroBless = h.BlessingDesc;
                string keepTab = heroTab;
                rBtn.onClick.AddListener(() =>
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

        // ==================== 24-settings + 25-help (Left Sidebar + Real Taiji Sliders, matching 24-settings.png) ====================
        public void OpenSettingsPanel(bool helpTab = false)
        {
            if (!helpTab && RequestFeature?.Invoke("settings", () => OpenSettingsPanel(false)) == true) return;
            OpenWindow(helpTab ? "玩法说明" : "系统设置", true, out var body);

            // Left Vertical Sidebar (0..0.19)
            var sideGo = new GameObject("SettingsSidebar", typeof(RectTransform), typeof(VerticalLayoutGroup));
            sideGo.transform.SetParent(body, false);
            var sideRt = sideGo.GetComponent<RectTransform>();
            sideRt.anchorMin = new Vector2(0f, 0.52f);
            sideRt.anchorMax = new Vector2(0.19f, 0.98f);
            sideRt.offsetMin = sideRt.offsetMax = Vector2.zero;
            var sideVlg = sideGo.GetComponent<VerticalLayoutGroup>();
            sideVlg.spacing = 14f;
            sideVlg.childControlWidth = true;
            sideVlg.childControlHeight = false;
            sideVlg.childForceExpandWidth = true;
            sideVlg.childForceExpandHeight = false;
            sideVlg.padding = new RectOffset(4, 6, 8, 8);

            BuyuUiToolkit.CreateSidebarTab(sideRt, _catalog, "icons/settings", "音画设置", !helpTab, () => OpenSettingsPanel(false), 248f, 82f);
            BuyuUiToolkit.CreateSidebarTab(sideRt, _catalog, "icons/book", "玩法说明", helpTab, () => OpenSettingsPanel(true), 248f, 82f);

            if (helpTab)
            {
                var helpPanel = BuyuUiToolkit.CreateDetailPanel(body, _catalog, new Vector2(0.21f, 0.02f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero);
                var help = BuyuUiToolkit.CreateText(helpPanel, "HelpBody", _catalog.PrimaryFont,
                    "【操作指南】\n" +
                    "1. 点击或长按海面（触屏 / 鼠标 / 空格键）即可旋转炮台并开炮，背包仙符释放冰封/雷网时自动优先免费抵扣。\n" +
                    "2. 支持 4 人同屏实时联机，全桌共享鱼潮、八卦阵型、悬赏目标与海域 Boss 共斗血池，输入房间号即可拉好友同桌。\n" +
                    "3. 【特殊功能鱼】：紫电连锁鱼一网打尽周边鱼群；灵爆震海鱼全屏冲击并破甲 Boss；招财金鱼王双倍爆金并必掉碎片；剑匣灵鱼免费掉落【贯海仙剑】超级武器！\n" +
                    "4. 【同桌合击与灵盾反震】：2~4 人同打 Boss 触发最高 1.45× 同桌合击；Boss 怒态震海预警时开启「护持灵盾」触发反震暴涨仙气与彩金！\n" +
                    "5. 【三界阵营羁绊】：同桌 2~4 人选用三国 / 水浒 / 西游同阵营护法名将，自动激活【三国齐心 / 梁山聚义 / 齐天闹海】全桌增益！\n" +
                    "6. 【贯海仙剑 · 新春大转盘 · 60 秒渔王竞速】：发射贯海仙剑满屏弹射 5 秒后触发终爆清场；击败 Boss 或金鱼王可开启新春 8 格仙缘大转盘并在海面派发同桌沾喜气红包；每 12 波开启 60 秒渔王竞速争夺金冠与奖池！\n" +
                    "7. 【公平晋级大奖赛 & 永久段位】：仙港大厅随时一键报名「青澜新秀杯 / 新春招财大奖赛 / 东海龙王大师杯」，全员等额免费赛场筹码公平竞技，3 轮晋级（海选 4 进 2 → 半决赛 4 进 2 → 东海龙宫 Boss 巅峰决赛），永久累计段位分绝不掉段不清零！",
                    19, BuyuUiToolkit.DarkInk, TextAnchor.UpperLeft);
                help.rectTransform.anchorMin = new Vector2(0.05f, 0.06f);
                help.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
                help.rectTransform.offsetMin = help.rectTransform.offsetMax = Vector2.zero;
                return;
            }

            var audio = BuyuAudioEngine.Instance;
            var prof = _getProfile();
            var tm = BuyuThemeManager.Instance;
            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0.21f, 0.16f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero, 10f);

            // V6 Row 1: Config-Driven 3-Theme Package Selector & On-Demand Switcher (dao_q / coc_cartoon / native)
            AddActionRow(list, "icons/cannon-skin",
                $"美术画风：{BuyuThemeManager.ToThemeDisplayName(tm.ActiveTheme)}",
                tm.IsSingleThemeLocked ? "单包锁定" : "选择版本",
                () =>
                {
                    if (tm.IsSingleThemeLocked) { _toast("当前为单版本锁定构建包（allow_runtime_theme_switch=false）"); return; }
                    OpenThemePackageSelectorModal();
                });

            // V6 Row 2: Independent Landscape (1920x1080) / Portrait (1080x1920) UI Switcher
            AddActionRow(list, "icons/settings",
                tm.ActiveOrientation == UiOrientation.Portrait ? "界面朝向：竖屏版独立 UI (1080×1920)" : "界面朝向：横屏版独立 UI (1920×1080)",
                tm.ActiveOrientation == UiOrientation.Portrait ? "切横屏版" : "切竖屏版",
                () =>
                {
                    if (CityPackageGate.Settings != null && CityPackageGate.Settings.orientation != "both")
                    {
                        _toast("此版本仅支持当前屏幕方向");
                        return;
                    }
                    var nextO = tm.ActiveOrientation == UiOrientation.Portrait ? UiOrientation.Landscape : UiOrientation.Portrait;
                    void ApplyOrientation()
                    {
                        tm.SetOrientation(nextO);
                        string oStr = nextO == UiOrientation.Portrait ? "portrait" : "landscape";
                        if (prof != null)
                            _host.StartCoroutine(_metaApi.UpdateTutorialAndPrefs(prof.player_id, "", 0, "", oStr, _ => { }, _ => { }));
                        _toast(nextO == UiOrientation.Portrait ? "已切换至竖屏独立 UI（每控件显式锚点生效）" : "已切换至横屏独立 UI（1920×1080 scale=1.000）");
                        OpenSettingsPanel(false);
                    }
                    if (RequestOrientation == null) ApplyOrientation();
                    else RequestOrientation(nextO, ApplyOrientation);
                });

            // V6 Row 3: Zero-Preach 45s Non-Blocking Interactive Tutorial Replay
            AddActionRow(list, "icons/book",
                "45 秒首局互动实操引导（非阻断气泡 · 随时跳过）",
                "重温引导",
                () =>
                {
                    BuyuInteractiveTutorialOverlay.MarkLocalAndCloudState(false);
                    if (prof != null)
                    {
                        prof.tutorial_completed = false;
                        prof.tutorial_skipped = false;
                        _host.StartCoroutine(_metaApi.UpdateTutorialAndPrefs(prof.player_id, "reset", 0, "", "", _ => { }, _ => { }));
                    }
                    CloseAll();
                    OnReplayInteractiveTutorial?.Invoke();
                    _toast("已开启 45 秒非阻断实操引导重温（进桌即刻体验）");
                });

            AddVolumeSliderRow(list, "icons/sound", "主音量", audio != null ? audio.MasterVolume : 1f, v => { if (audio != null) audio.MasterVolume = v; });
            AddVolumeSliderRow(list, "icons/music", "音乐", audio != null ? audio.MusicVolume : 0.85f, v => { if (audio != null) audio.MusicVolume = v; });
            AddVolumeSliderRow(list, "icons/sound", "音效", audio != null ? audio.SfxVolume : 0.90f, v => { if (audio != null) audio.SfxVolume = v; });
            AddSettingRow(list, "icons/vibration", "震动", audio == null || audio.VibrationEnabled, v => { if (audio != null) audio.VibrationEnabled = v; });
            AddSettingRow(list, "icons/settings", "柔和画面（减弱震海与闪光）", audio != null && audio.ReduceFlashAndShake, v => { if (audio != null) audio.ReduceFlashAndShake = v; });
            AddSettingRow(list, "icons/settings", "原生端优先 WebSocket", _getPreferWebSocket(), v => _setPreferWebSocket(v));

            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "secondary", "恢复默认",
                new Vector2(0.45f, 0.075f), Vector2.zero, () =>
                {
                    if (audio != null)
                    {
                        audio.MasterVolume = 1f;
                        audio.MusicVolume = 0.85f;
                        audio.SfxVolume = 0.90f;
                        audio.MusicEnabled = true;
                        audio.SfxEnabled = true;
                        audio.VibrationEnabled = true;
                        audio.ReduceFlashAndShake = false;
                    }
                    _toast("已恢复默认音画设置");
                    OpenSettingsPanel(false);
                }, 0.78f);

            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "保存设置",
                new Vector2(0.76f, 0.075f), Vector2.zero, () =>
                {
                    _toast("设置已自动保存生效");
                    CloseAll();
                }, 0.82f);
        }

        private void AddActionRow(RectTransform list, string iconId, string title, string buttonText, Action onClick)
        {
            var row = BuyuUiToolkit.CreateListRow(list, _catalog, 80f);
            var icon = BuyuUiToolkit.CreateImage(row, "Icon", _catalog.LoadSprite(iconId));
            icon.preserveAspect = true;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(54f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(44f, 44f);

            var lbl = BuyuUiToolkit.CreateText(row, "Title", _catalog.DisplayFont, title, 21, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 14);
            lbl.rectTransform.anchorMin = Vector2.zero;
            lbl.rectTransform.anchorMax = new Vector2(0.73f, 1f);
            lbl.rectTransform.offsetMin = new Vector2(94f, 6f);
            lbl.rectTransform.offsetMax = new Vector2(-10f, -6f);

            BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "secondary", buttonText,
                new Vector2(0.86f, 0.5f), Vector2.zero, onClick, 0.56f);
        }

        private void AddVolumeSliderRow(RectTransform list, string iconId, string title, float initialVol, Action<float> onChanged)
        {
            var row = BuyuUiToolkit.CreateListRow(list, _catalog, 82f);
            var icon = BuyuUiToolkit.CreateImage(row, "Icon", _catalog.LoadSprite(iconId));
            icon.preserveAspect = true;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(54f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(44f, 44f);

            var lbl = BuyuUiToolkit.CreateText(row, "Title", _catalog.DisplayFont, title, 24, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft);
            lbl.rectTransform.anchorMin = Vector2.zero;
            lbl.rectTransform.anchorMax = new Vector2(0.32f, 1f);
            lbl.rectTransform.offsetMin = new Vector2(94f, 6f);
            lbl.rectTransform.offsetMax = new Vector2(-8f, -6f);

            var slider = BuyuUiToolkit.CreateJadeSlider(row, _catalog, initialVol, onChanged, out _);
            var sRt = slider.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.33f, 0.10f);
            sRt.anchorMax = new Vector2(0.96f, 0.90f);
            sRt.offsetMin = sRt.offsetMax = Vector2.zero;
        }

        private void AddSettingRow(RectTransform list, string iconId, string title, bool initial, Action<bool> onChanged)
        {
            var row = BuyuUiToolkit.CreateListRow(list, _catalog, 80f);
            var icon = BuyuUiToolkit.CreateImage(row, "Icon", _catalog.LoadSprite(iconId));
            icon.preserveAspect = true;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(54f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(44f, 44f);

            var lbl = BuyuUiToolkit.CreateText(row, "Title", _catalog.DisplayFont, title, 23, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 16);
            lbl.rectTransform.anchorMin = Vector2.zero;
            lbl.rectTransform.anchorMax = new Vector2(0.72f, 1f);
            lbl.rectTransform.offsetMin = new Vector2(94f, 6f);
            lbl.rectTransform.offsetMax = new Vector2(-10f, -6f);

            var stateLbl = BuyuUiToolkit.CreateText(row, "StateTxt", _catalog.DisplayFont, initial ? "开" : "关", 22,
                initial ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.MutedInk, TextAnchor.MiddleCenter);
            stateLbl.rectTransform.anchorMin = new Vector2(0.90f, 0f);
            stateLbl.rectTransform.anchorMax = new Vector2(0.97f, 1f);
            stateLbl.rectTransform.offsetMin = stateLbl.rectTransform.offsetMax = Vector2.zero;

            BuyuRegisteredControl toggle = null;
            toggle = BuyuUiToolkit.CreateRegisteredButton(row, _catalog, "toggle", string.Empty,
                new Vector2(0.83f, 0.5f), Vector2.zero, () =>
                {
                    if (stateLbl != null)
                    {
                        stateLbl.text = toggle.Selected ? "开" : "关";
                        stateLbl.color = toggle.Selected ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.MutedInk;
                    }
                    onChanged(toggle.Selected);
                }, 0.98f);
            toggle.Selected = initial;
        }

        // ==================== 26-settlement (3 KPI Cards + Caught Fish Grid + Mascots, matching 26-settlement.png) ====================
        public void OpenSettlementPanel(FishingLeaveTableResponse report, Action onDone, BlitzSettleResultDto blitz = null)
        {
            OpenWindow("渔获结算", true, out var body);
            var prof = _getProfile();
            long net = report.CoinsWon - report.CoinsSpent;
            string sign = net >= 0 ? "+" : "";
            string funTitle = ComputeFunTableTitle(report.TotalCaught, report.CoinsWon, report.ShotsFired, net);

            // Top Row (y=0.73..0.98): 3 Prominent Commercial KPI Cards matching 26-settlement.png
            var kpiSpecs = new (string icon, string label, string val, Color col)[]
            {
                ("icons/book",       "本次渔获",         $"{report.TotalCaught} 条",       BuyuUiToolkit.DarkInk),
                ("icons/coin-pouch", $"净盈亏 ({sign}{net:N0})", $"+{report.CoinsWon:N0}", BuyuUiToolkit.InkAmber),
                ("ornaments/medal-gold", "本局趣评",     funTitle,                         BuyuUiToolkit.JadeHighlight),
            };
            // Blitz chips never enter the wallet. Display only the server settlement.
            bool duel = blitz != null && (!string.IsNullOrEmpty(blitz.challenger_name) || blitz.target_score > 0);
            if (blitz != null)
            {
                kpiSpecs[1] = ("ornaments/medal-gold", "本局得分", $"{blitz.final_score:N0} 分", BuyuUiToolkit.InkAmber);
                if (duel)
                {
                    string outcome = blitz.beat_challenger ? "已超越" :
                        blitz.final_score == blitz.target_score ? "平分" : "未超越";
                    kpiSpecs[2] = ("icons/book", $"挑战目标 · {outcome}", $"{blitz.target_score:N0} 分", BuyuUiToolkit.JadeHighlight);
                }
            }
            for (int k = 0; k < 3; k++)
            {
                float x0 = k * 0.34f;
                var card = BuyuUiToolkit.CreateGridCard(body, _catalog, k == 1);
                card.anchorMin = new Vector2(x0, 0.73f);
                card.anchorMax = new Vector2(x0 + 0.32f, 0.98f);
                card.offsetMin = card.offsetMax = Vector2.zero;

                var ic = BuyuUiToolkit.CreateImage(card, "KpiIc", _catalog.LoadSprite(kpiSpecs[k].icon));
                ic.preserveAspect = true;
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.19f, 0.5f);
                ic.rectTransform.sizeDelta = new Vector2(86f, 86f);

                var lbl = BuyuUiToolkit.CreateText(card, "KpiLbl", _catalog.PrimaryFont, kpiSpecs[k].label, 18, BuyuUiToolkit.MutedInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 12);
                lbl.rectTransform.anchorMin = new Vector2(0.34f, 0.58f);
                lbl.rectTransform.anchorMax = new Vector2(0.94f, 0.86f);
                lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;

                var val = BuyuUiToolkit.CreateText(card, "KpiVal", _catalog.DisplayFont, kpiSpecs[k].val, 30, kpiSpecs[k].col, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 17);
                val.rectTransform.anchorMin = new Vector2(0.34f, 0.16f);
                val.rectTransform.anchorMax = new Vector2(0.94f, 0.58f);
                val.rectTransform.offsetMin = val.rectTransform.offsetMax = Vector2.zero;
            }

            // Middle Section (y=0.41..0.68): "捕获鱼类" Ribbon + 6-Column Caught Fish Cards
            var fishRib = BuyuUiToolkit.CreateSectionRibbon(body, _catalog, "捕获鱼类", 300f, 42f);
            fishRib.anchorMin = fishRib.anchorMax = new Vector2(0.5f, 0.67f);
            fishRib.anchoredPosition = Vector2.zero;

            if (report.Catches.Count == 0)
            {
                var emptyLbl = BuyuUiToolkit.CreateText(body, "EmptyCatch", _catalog.PrimaryFont, "本局暂未捕获灵鱼，下次瞄准高倍鱼潮或 Boss 破绽再战！", 20, BuyuUiToolkit.MutedInk, TextAnchor.MiddleCenter);
                emptyLbl.rectTransform.anchorMin = new Vector2(0.10f, 0.44f);
                emptyLbl.rectTransform.anchorMax = new Vector2(0.90f, 0.60f);
                emptyLbl.rectTransform.offsetMin = emptyLbl.rectTransform.offsetMax = Vector2.zero;
            }
            else
            {
                var fishGrid = BuyuUiToolkit.CreateScrollGridContainer(body, new Vector2(0.06f, 0.41f), new Vector2(0.94f, 0.63f),
                    new Vector2(184f, 146f), new Vector2(14f, 10f), 6);
                var swims = _catalog.FishSwimClips;
                foreach (var c in report.Catches)
                {
                    var fCard = BuyuUiToolkit.CreateGridCard(fishGrid, _catalog, false);
                    int idx = (int)c.SpeciesIndex - 1;
                    Sprite fishSpr = (idx >= 0 && idx < swims.Count)
                        ? BuyuArtLoader.LoadSprite(swims[idx].frames[0])
                        : _catalog.LoadSprite("icons/coin");
                    var fImg = BuyuUiToolkit.CreateImage(fCard, "Fish", fishSpr);
                    fImg.preserveAspect = true;
                    fImg.rectTransform.anchorMin = fImg.rectTransform.anchorMax = new Vector2(0.5f, 0.60f);
                    fImg.rectTransform.sizeDelta = new Vector2(158f, 114f);

                    var fLbl = BuyuUiToolkit.CreateText(fCard, "Cnt", _catalog.DisplayFont, $"×{c.Count}  (+{c.TotalCoins:N0})", 15, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 11);
                    fLbl.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
                    fLbl.rectTransform.anchorMax = new Vector2(0.94f, 0.28f);
                    fLbl.rectTransform.offsetMin = fLbl.rectTransform.offsetMax = Vector2.zero;
                }
            }

            // Lower Section (y=0.14..0.38): "获得奖励" Ribbon + Reward Cards flanked by Celebrating DaoChild & Bunny Mascots!
            var rewRib = BuyuUiToolkit.CreateSectionRibbon(body, _catalog, "获得奖励", 300f, 42f);
            rewRib.anchorMin = rewRib.anchorMax = new Vector2(0.5f, 0.36f);
            rewRib.anchoredPosition = Vector2.zero;

            bool isPortraitSettle = BuyuThemeManager.Instance.ActiveOrientation == UiOrientation.Portrait;
            if (_catalog.HasAsset(BuyuArtCatalog.V4SettlementMascotBoy))
            {
                var boy = BuyuUiToolkit.CreateImage(body, "MascotBoy", _catalog.LoadSprite(BuyuArtCatalog.V4SettlementMascotBoy));
                boy.preserveAspect = true;
                boy.rectTransform.anchorMin = boy.rectTransform.anchorMax = isPortraitSettle ? new Vector2(0.08f, 0.08f) : new Vector2(0.11f, 0.21f);
                boy.rectTransform.sizeDelta = isPortraitSettle ? new Vector2(118f, 108f) : new Vector2(210f, 190f);
            }
            if (_catalog.HasAsset(BuyuArtCatalog.V4SettlementMascotBunny))
            {
                var bunny = BuyuUiToolkit.CreateImage(body, "MascotBunny", _catalog.LoadSprite(BuyuArtCatalog.V4SettlementMascotBunny));
                bunny.preserveAspect = true;
                bunny.rectTransform.anchorMin = bunny.rectTransform.anchorMax = isPortraitSettle ? new Vector2(0.92f, 0.08f) : new Vector2(0.89f, 0.21f);
                bunny.rectTransform.sizeDelta = isPortraitSettle ? new Vector2(112f, 104f) : new Vector2(200f, 186f);
            }

            var rewards = new (string ic, string txt)[]
            {
                ("icons/coin-pouch", blitz == null ? $"灵币 ×{report.CoinsWon:N0}" : $"休闲灵币 ×{blitz.leisure_reward_coins:N0}"),
                ("icons/jade-shard", $"灵玉碎片 ×{report.ShardsGained}"),
                ("icons/shell",      $"东海灵贝 ×{report.ShellsGained}"),
            };
            for (int r = 0; r < rewards.Length; r++)
            {
                float cx = 0.5f + (r - 1) * (isPortraitSettle ? 0.28f : 0.19f);
                var rCard = BuyuUiToolkit.CreateGridCard(body, _catalog, r == 0);
                rCard.anchorMin = rCard.anchorMax = new Vector2(cx, 0.225f);
                rCard.sizeDelta = isPortraitSettle ? new Vector2(194f, 122f) : new Vector2(226f, 128f);

                var rIc = BuyuUiToolkit.CreateImage(rCard, "RewIc", _catalog.LoadSprite(rewards[r].ic));
                rIc.preserveAspect = true;
                rIc.rectTransform.anchorMin = rIc.rectTransform.anchorMax = new Vector2(0.5f, 0.64f);
                rIc.rectTransform.sizeDelta = new Vector2(68f, 68f);

                var rLbl = BuyuUiToolkit.CreateText(rCard, "RewTxt", _catalog.DisplayFont, rewards[r].txt, 17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                rLbl.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
                rLbl.rectTransform.anchorMax = new Vector2(0.94f, 0.30f);
                rLbl.rectTransform.offsetMin = rLbl.rectTransform.offsetMax = Vector2.zero;
            }

            // Bottom Action Row matching 26-settlement.png + V6 6-Char Same-Seed Duel Code (PKxxxx) & Companion Pet Co-Frame!
            string duelCode = blitz?.duel_code;
            bool canChallenge = duelCode?.Length == 6 && duelCode.StartsWith("PK", StringComparison.Ordinal);
            string activePetId = "cos_pet_default_xuangui";
            if (prof.equipped_cosmetics != null && prof.equipped_cosmetics.TryGetValue("companion_pet", out var eqPet) && !string.IsNullOrEmpty(eqPet))
                activePetId = eqPet;
            string petArtKey = activePetId switch
            {
                "cos_pet_fortune_koi" => "themes/shared/pet-fortune-koi",
                "cos_pet_jade_qilin"  => "themes/shared/pet-jade-qilin",
                "cos_pet_crystal_kun" => "themes/shared/pet-crystal-kun",
                _                     => "themes/shared/pet-xuangui",
            };
            if (_catalog.HasAsset(petArtKey))
            {
                var petCameo = BuyuUiToolkit.CreateImage(body, "SettlementCompanionPetCameo", _catalog.LoadSprite(petArtKey));
                petCameo.preserveAspect = true;
                petCameo.rectTransform.anchorMin = petCameo.rectTransform.anchorMax = isPortraitSettle ? new Vector2(0.19f, 0.06f) : new Vector2(0.22f, 0.21f);
                petCameo.rectTransform.sizeDelta = isPortraitSettle ? new Vector2(72f, 72f) : new Vector2(106f, 106f);
            }

            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "secondary", canChallenge ? $"复制挑衅码 {duelCode}" : "复制战报",
                new Vector2(0.35f, 0.055f), Vector2.zero, () =>
                {
                    ulong roomId = GetActiveRoomId != null ? GetActiveRoomId() : 0;
                    string roomHint = roomId > 0 ? $"（房号 #{roomId}）" : "";
                    string card = $"【灵海仙渔战报】{prof.display_name} 获得「{funTitle}」，捕获 {report.TotalCaught} 条灵鱼{roomHint}。";
                    if (blitz != null) card += $" 本局得分 {blitz.final_score:N0} 分。";
                    if (duel) card += $" 挑战目标 {blitz.target_score:N0} 分。";
                    if (canChallenge) card += $" 输入挑衅码【{duelCode}】挑战同一波鱼潮！";
                    GUIUtility.systemCopyBuffer = card;
                    _toast(canChallenge ? $"已复制挑衅码【{duelCode}】与战报" : "已复制战报");
                }, 0.72f);

            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "返回仙港",
                new Vector2(0.65f, 0.055f), Vector2.zero, () => { CloseAll(); onDone?.Invoke(); }, 0.72f);
        }

        public static string ComputeFunTableTitle(uint totalCaught, long coinsWon, uint shotsFired, long netCoins)
        {
            if (coinsWon >= 10000) return "东海爆金锦鲤";
            if (totalCaught >= 20 && netCoins >= 0) return "仙海清屏宗师";
            if (shotsFired > 0 && totalCaught * 100 / Math.Max(1u, shotsFired) >= 45) return "弹无虚发神射手";
            if (netCoins > 0) return "稳赚不赔招财童子";
            return totalCaught > 0 ? "快乐摸鱼捡漏王" : "佛系观海养生仙";
        }

        public void OpenBossShareReportModal(string bossTitle, FishingBossSettleBroadcast bs, ulong roomId)
        {
            OpenWindow($"斩龙荣耀战报 · 诛{bossTitle}", false, out var body);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"全桌 4 人共斗诛杀【{bossTitle}】！总奖池 {bs.TotalPoolCoins:N0} 灵币");
            string shareLine = $"【灵海仙渔·斩龙战报】全桌合力斩杀{bossTitle}，狂爆 {bs.TotalPoolCoins:N0} 灵币！";
            foreach (var e in bs.Entries)
            {
                string tag = e.IsKiller ? "【斩龙 MVP】" : e.Damage >= 200 ? "【主力输出】" : "【摸鱼捡漏王】";
                sb.AppendLine($"{e.DisplayName} {tag}：伤害 {e.Damage} → +{e.CoopCoins:N0} 灵币 +{e.DropShards} 碎片");
                if (e.IsKiller) shareLine += $" {e.DisplayName} 摘得「斩龙MVP」";
            }
            if (roomId > 0) shareLine += $"（房间 #{roomId}，来 4 人同桌振刀打龙王！）";

            var txt = BuyuUiToolkit.CreateText(body, "BossReportText", _catalog.PrimaryFont, sb.ToString(), 19, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            txt.rectTransform.anchorMin = new Vector2(0.05f, 0.24f);
            txt.rectTransform.anchorMax = new Vector2(0.95f, 0.90f);
            txt.rectTransform.offsetMin = txt.rectTransform.offsetMax = Vector2.zero;

            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "primary", "复制斩龙战报拉好友",
                new Vector2(0.35f, 0.11f), Vector2.zero, () =>
                {
                    GUIUtility.systemCopyBuffer = shareLine;
                    _toast("斩龙战报已复制，快发群炫耀拉人开黑！");
                    CloseAll();
                }, 0.72f);
            BuyuUiToolkit.CreateRegisteredButton(body, _catalog, "secondary", "请全桌放烟花",
                new Vector2(0.72f, 0.11f), Vector2.zero, () => OpenTableCelebrationModal(roomId), 0.72f);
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
