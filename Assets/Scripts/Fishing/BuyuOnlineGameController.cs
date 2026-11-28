using System;
using System.Collections;
using System.Collections.Generic;
using Buyu;
using BuyuClient.Art;
using BuyuClient.Net;
using BuyuClient.Proto.Fishing;
using BuyuClient.UI;
using Google.Protobuf;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DomainSeaZone = BuyuClient.Fishing.FishingSeaZone;
using DomainSkillId = BuyuClient.Fishing.FishingSkillId;

namespace BuyuClient.Fishing
{
    /// <summary>
    /// 5-platform (PC + Android + iOS + WebGL + WeChat Mini-Game) multiplayer
    /// Buyu client controller wired directly to buyu-image art and the
    /// independent buyu-fishing-server battle service.
    /// </summary>
    [RequireComponent(typeof(BuyuSessionCoordinator))]
    public sealed class BuyuOnlineGameController : MonoBehaviour
    {
        private sealed class ActiveBullet
        {
            public ulong BulletId;
            public uint SeatIndex;
            public bool IsLocal;
            public ulong TargetFishId;
            public Vector2 Position;
            public Vector2 Velocity;
            public Image Image;
            public float LifeRemaining;
        }

        private sealed class FloatingPopup
        {
            public Text Label;
            public float Remaining;
        }

        [Header("Player Profile (Dev Defaults)")]
        [SerializeField] private ulong devPlayerId;
        [SerializeField] private string devDisplayName = "青云渔仙";
        [SerializeField] private uint devPortraitIndex;
        [SerializeField] private string runtimeArtCdnBaseUrl = "";

        private BuyuSessionCoordinator _session;
        private BuyuArtCatalog _catalog;

        private RectTransform _canvasRoot;
        private RectTransform _safeHudRoot;
        private GameObject _loadingRoot;
        private Text _loadingLabel;
        private GameObject _lobbyRoot;
        private GameObject _tableRoot;
        private RectTransform _stageRect;
        private RectTransform _fishLayer;
        private RectTransform _bulletLayer;
        private RectTransform _fxLayer;
        private RectTransform _seatLayer;
        private RectTransform _popupLayer;

        private Image _seaBackdrop;
        private Image _freezeOverlay;
        private Text _lobbyStatusLabel;
        private Text _tableStatusLabel;
        private Text _localCoinHudLabel;
        private Text _cannonNameLabel;
        private Text _betValueLabel;

        private readonly BuyuCannonRig[] _seatRigs = new BuyuCannonRig[4];
        private readonly Dictionary<ulong, BuyuFishView> _fishes = new();
        private readonly List<ActiveBullet> _bullets = new();
        private readonly List<FloatingPopup> _popups = new();
        private readonly Dictionary<DomainSkillId, float> _skillCooldownEnd = new();

        private bool _ready;
        private bool _inTable;
        private bool _offlineMode;
        private DomainSeaZone _currentSea = DomainSeaZone.ShallowShores;
        private uint _localSeatIndex;
        private uint _localCannonId = 1;
        private uint _localBet = 1;
        private long _localCoins = 20000;
        private uint _shotSeq;
        private ulong _serverClockOffsetMs;
        private ulong _frozenUntilMs;
        private ulong _lockedFishId;
        private bool _autoFire;
        private float _fireCooldown;
        private float _offlineSpawnTimer;
        private ulong _offlineNextId = 1;
        private ulong _activeRoomId;

        public static string CurrentPlatformLabel =>
#if UNITY_WEBGL && !UNITY_EDITOR
            "WebGL / 微信小游戏 (WebSocket)";
#elif UNITY_ANDROID && !UNITY_EDITOR
            "Android (TCP/WS)";
#elif UNITY_IOS && !UNITY_EDITOR
            "iOS (TCP/WS)";
#else
            "PC / Editor (TCP/WS)";
#endif

        private IEnumerator Start()
        {
            if (devPlayerId == 0)
                devPlayerId = (ulong)UnityEngine.Random.Range(10000, 99999);

            if (!string.IsNullOrWhiteSpace(runtimeArtCdnBaseUrl))
                BuyuArtLoader.RuntimeArtBaseUrl = runtimeArtCdnBaseUrl;

            _session = GetComponent<BuyuSessionCoordinator>();
            _session.FishingLink.OnRoomFrame += HandleRoomFrame;
            _session.FishingLink.OnStateChanged += HandleLinkStateChanged;
            _session.FishingLink.OnError += err => SetStatus($"网络提示：{err}");
            _session.FishingLink.OnClosed += reason =>
            {
                if (_inTable && !_offlineMode && reason != FishingLinkCloseReason.TableLeft)
                    SetStatus($"渔场连接已断开 ({reason})，可返回仙港重试");
            };

            BuildRootCanvas();

            // Preload runtime artwork asynchronously on Android / iOS / WebGL / WeChat / PC Standalone
#if !UNITY_EDITOR
            BuildLoadingOverlay();
            var db = BuyuArtLoader.LoadDatabase();
            var paths = CollectAllRuntimeArtPaths(db);
            yield return BuyuArtLoader.PreloadRuntimeAssetsAsync(paths, p =>
            {
                if (_loadingLabel != null)
                    _loadingLabel.text = $"正在加载灵海美术资源... {(int)(p * 100)}%";
            });
            if (_loadingRoot != null) Destroy(_loadingRoot);
#else
            yield return null;
#endif

            _catalog = new BuyuArtCatalog();
            BuildLobbyUI();
            BuildTableUI();
            _ready = true;
            ShowLobby();
        }

        private static List<string> CollectAllRuntimeArtPaths(ArtDatabase db)
        {
            var list = new List<string>(1024);
            if (db.assets != null)
                foreach (var a in db.assets)
                    if (a != null && !string.IsNullOrEmpty(a.file)) list.Add(a.file);
            if (db.clips != null)
                foreach (var c in db.clips)
                    if (c?.frames != null)
                        foreach (var f in c.frames)
                            if (f != null && !string.IsNullOrEmpty(f.file)) list.Add(f.file);
            return list;
        }

        private void OnDestroy()
        {
            if (_session != null && _session.FishingLink != null)
                _session.FishingLink.OnRoomFrame -= HandleRoomFrame;
        }

        private ulong NowServerMs => (ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + _serverClockOffsetMs;

        private void BuildRootCanvas()
        {
            var canvasGo = new GameObject("BuyuOnlineCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _canvasRoot = canvasGo.GetComponent<RectTransform>();

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(BuyuSafeAreaFitter));
            safeGo.transform.SetParent(_canvasRoot, false);
            _safeHudRoot = safeGo.GetComponent<RectTransform>();
            StretchFull(_safeHudRoot);

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform, false);
            }
        }

        private void BuildLoadingOverlay()
        {
            _loadingRoot = new GameObject("LoadingOverlay", typeof(RectTransform), typeof(Image));
            _loadingRoot.transform.SetParent(_canvasRoot, false);
            var bg = _loadingRoot.GetComponent<Image>();
            bg.color = new Color(0.03f, 0.09f, 0.11f, 1f);
            StretchFull(bg.rectTransform);

            var txtGo = new GameObject("LoadingText", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(_loadingRoot.transform, false);
            _loadingLabel = txtGo.GetComponent<Text>();
            _loadingLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _loadingLabel.fontSize = 28;
            _loadingLabel.alignment = TextAnchor.MiddleCenter;
            _loadingLabel.color = new Color(1f, 0.95f, 0.80f);
            _loadingLabel.text = "正在加载灵海美术资源...";
            StretchFull(_loadingLabel.rectTransform);
        }

        private void BuildLobbyUI()
        {
            _lobbyRoot = new GameObject("HarborLobby", typeof(RectTransform));
            _lobbyRoot.transform.SetParent(_canvasRoot, false);
            StretchFull(_lobbyRoot.GetComponent<RectTransform>());

            var harborBg = CreateImage(_lobbyRoot.transform, "HarborBackdrop");
            harborBg.sprite = _catalog.LoadSprite(_catalog.GetHarborSceneId());
            StretchFull(harborBg.rectTransform);

            var lobbySafe = new GameObject("LobbySafeHud", typeof(RectTransform), typeof(BuyuSafeAreaFitter));
            lobbySafe.transform.SetParent(_lobbyRoot.transform, false);
            var lobbySafeRt = lobbySafe.GetComponent<RectTransform>();
            StretchFull(lobbySafeRt);

            var logo = CreateImage(lobbySafeRt, "OfficialLogo");
            logo.sprite = _catalog.LoadSprite(_catalog.Database.logoAssetId);
            var logoRt = logo.rectTransform;
            logoRt.anchorMin = logoRt.anchorMax = new Vector2(0.5f, 1f);
            logoRt.pivot = new Vector2(0.5f, 1f);
            logoRt.anchoredPosition = new Vector2(0f, -18f);
            logoRt.sizeDelta = new Vector2(460f, 230f);

            var guideGo = new GameObject("DaoChildGuide", typeof(RectTransform), typeof(Image));
            guideGo.transform.SetParent(lobbySafeRt, false);
            var guideImg = guideGo.GetComponent<Image>();
            guideImg.raycastTarget = false;
            var guideRt = guideImg.rectTransform;
            guideRt.anchorMin = guideRt.anchorMax = new Vector2(0.11f, 0.22f);
            guideRt.anchoredPosition = Vector2.zero;
            var guidePlayer = guideGo.AddComponent<BuyuClipPlayer>();
            guidePlayer.Target = guideImg;
            guidePlayer.SetClip(_catalog.GetClip("dao-child/idle"), autoPlay: true);

            var profile = CreateImage(lobbySafeRt, "ProfileCapsule");
            profile.sprite = _catalog.LoadSprite("ui/hud/resource-capsule");
            profile.type = Image.Type.Sliced;
            var profRt = profile.rectTransform;
            profRt.anchorMin = profRt.anchorMax = new Vector2(0f, 1f);
            profRt.pivot = new Vector2(0f, 1f);
            profRt.anchoredPosition = new Vector2(36f, -30f);
            profRt.sizeDelta = new Vector2(340f, 84f);

            var portrait = CreateImage(profRt, "PlayerPortrait");
            portrait.sprite = _catalog.LoadSprite(_catalog.GetPortraitId(devPortraitIndex));
            portrait.rectTransform.anchorMin = portrait.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            portrait.rectTransform.anchoredPosition = new Vector2(46f, 0f);
            portrait.rectTransform.sizeDelta = new Vector2(62f, 62f);

            var nameTxt = CreateLabel(profRt, "PlayerName", $"{devDisplayName} (#{devPlayerId})", 22,
                new Vector2(92f, 18f), new Vector2(230f, 30f));
            nameTxt.alignment = TextAnchor.MiddleLeft;
            var coinTxt = CreateLabel(profRt, "LobbyCoins", $"灵币：{_localCoins:N0}", 20,
                new Vector2(92f, -16f), new Vector2(230f, 28f));
            coinTxt.color = new Color(1f, 0.90f, 0.45f);
            coinTxt.alignment = TextAnchor.MiddleLeft;

            var seas = _catalog.PlayableSeas;
            for (int i = 0; i < seas.Count; i++)
            {
                var spec = seas[i];
                var card = CreateImage(lobbySafeRt, $"SeaCard_{spec.Zone}");
                card.sprite = _catalog.LoadSprite("ui/panels/panel-compact");
                card.type = Image.Type.Sliced;
                var cardRt = card.rectTransform;
                cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.24f + i * 0.195f, 0.49f);
                cardRt.sizeDelta = new Vector2(320f, 370f);

                var thumb = CreateImage(cardRt, "SeaThumbnail");
                thumb.sprite = _catalog.LoadSprite(spec.SceneAssetId);
                thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                thumb.rectTransform.pivot = new Vector2(0.5f, 1f);
                thumb.rectTransform.anchoredPosition = new Vector2(0f, -26f);
                thumb.rectTransform.sizeDelta = new Vector2(272f, 156f);

                var title = CreateLabel(cardRt, "Title", spec.Title, 28, new Vector2(0f, -14f), new Vector2(280f, 38f));
                title.alignment = TextAnchor.MiddleCenter;
                title.color = new Color(1f, 0.96f, 0.80f);

                var sub = CreateLabel(cardRt, "Sub", spec.Subtitle, 19, new Vector2(0f, -54f), new Vector2(280f, 30f));
                sub.alignment = TextAnchor.MiddleCenter;
                sub.color = new Color(0.84f, 0.94f, 0.90f);

                CreateRegisteredButton(cardRt, "primary", "联机入桌", new Vector2(0.5f, 0.16f), () => EnterSeaOnline(spec.Zone));
            }

            CreateRegisteredButton(lobbySafeRt, "secondary", "离线预览渔场", new Vector2(0.5f, 0.16f),
                () => EnterSeaOffline(DomainSeaZone.ShallowShores));

            _lobbyStatusLabel = CreateLabel(lobbySafeRt, "LobbyStatus",
                $"运行端：{CurrentPlatformLabel} · 传输：{_session.PreferredTransport} · 独立捕鱼战斗服多人同桌联机",
                21, new Vector2(0f, -470f), new Vector2(1380f, 40f));
            _lobbyStatusLabel.alignment = TextAnchor.MiddleCenter;
            _lobbyStatusLabel.color = new Color(1f, 0.95f, 0.78f);
        }

        private void BuildTableUI()
        {
            _tableRoot = new GameObject("FishingTable", typeof(RectTransform));
            _tableRoot.transform.SetParent(_canvasRoot, false);
            _stageRect = _tableRoot.GetComponent<RectTransform>();
            StretchFull(_stageRect);

            _seaBackdrop = CreateImage(_stageRect, "SeaBackdrop");
            StretchFull(_seaBackdrop.rectTransform);

            _fishLayer = CreateLayer(_stageRect, "FishLayer");
            _bulletLayer = CreateLayer(_stageRect, "BulletLayer");
            _fxLayer = CreateLayer(_stageRect, "FxLayer");
            _seatLayer = CreateLayer(_stageRect, "SeatLayer");
            _popupLayer = CreateLayer(_stageRect, "PopupLayer");

            _freezeOverlay = CreateImage(_stageRect, "FreezeOverlay");
            _freezeOverlay.color = new Color(0.52f, 0.84f, 1f, 0.18f);
            StretchFull(_freezeOverlay.rectTransform);
            _freezeOverlay.gameObject.SetActive(false);

            var hudSafe = new GameObject("TableSafeHud", typeof(RectTransform), typeof(BuyuSafeAreaFitter));
            hudSafe.transform.SetParent(_stageRect, false);
            var hudSafeRt = hudSafe.GetComponent<RectTransform>();
            StretchFull(hudSafeRt);

            Vector2[] seatAnchors =
            {
                new(0.28f, 0.12f),
                new(0.72f, 0.12f),
                new(0.28f, 0.88f),
                new(0.72f, 0.88f),
            };
            for (uint i = 0; i < 4; i++)
            {
                var seatGo = new GameObject($"CannonSeat_{i}", typeof(RectTransform));
                seatGo.transform.SetParent(_seatLayer, false);
                var rig = seatGo.AddComponent<BuyuCannonRig>();
                rig.Initialize(_catalog, i, seatAnchors[i]);
                _seatRigs[i] = rig;
            }

            var rail = CreateImage(hudSafeRt, "BottomRail");
            rail.sprite = _catalog.LoadSprite("ui/hud/bottom-rail");
            rail.type = Image.Type.Sliced;
            var railRt = rail.rectTransform;
            railRt.anchorMin = new Vector2(0.5f, 0f);
            railRt.anchorMax = new Vector2(0.5f, 0f);
            railRt.pivot = new Vector2(0.5f, 0f);
            railRt.anchoredPosition = new Vector2(0f, 6f);
            railRt.sizeDelta = new Vector2(1060f, 94f);

            var skills = _catalog.Skills;
            for (int i = 0; i < skills.Count; i++)
            {
                var sk = skills[i];
                var btnGo = new GameObject($"Skill_{sk.Key}", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(railRt, false);
                var slotBg = btnGo.GetComponent<Image>();
                slotBg.sprite = _catalog.LoadSprite("ui/hud/slot-normal");
                var rt = slotBg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(76f + i * 92f, 4f);
                rt.sizeDelta = new Vector2(76f, 76f);

                var icon = CreateImage(rt, "Icon");
                icon.sprite = _catalog.LoadSprite(sk.IconAssetId);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                icon.rectTransform.sizeDelta = new Vector2(56f, 56f);

                var lbl = CreateLabel(rt, "Label", sk.Title, 14, new Vector2(0f, -34f), new Vector2(76f, 20f));
                lbl.alignment = TextAnchor.MiddleCenter;

                var capturedSkill = sk.Skill;
                btnGo.GetComponent<Button>().onClick.AddListener(() => TriggerSkill(capturedSkill));
            }

            CreateIconButton(railRt, "PrevCannon", "icons/cannon", new Vector2(670f, 0f), new Vector2(56f, 56f), CycleCannon);
            _cannonNameLabel = CreateLabel(railRt, "CannonName", "葫芦炮", 18, new Vector2(215f, 18f), new Vector2(130f, 26f));
            _cannonNameLabel.alignment = TextAnchor.MiddleCenter;

            CreateIconButton(railRt, "BetMinus", "icons/minus", new Vector2(780f, 0f), new Vector2(46f, 46f), () => AdjustBet(-1));
            _betValueLabel = CreateLabel(railRt, "BetValue", "1 倍", 20, new Vector2(310f, 0f), new Vector2(96f, 30f));
            _betValueLabel.alignment = TextAnchor.MiddleCenter;
            _betValueLabel.color = new Color(1f, 0.90f, 0.45f);
            CreateIconButton(railRt, "BetPlus", "icons/plus", new Vector2(895f, 0f), new Vector2(46f, 46f), () => AdjustBet(1));

            CreateIconButton(railRt, "AutoFire", "icons/auto", new Vector2(975f, 0f), new Vector2(56f, 56f), () =>
            {
                _autoFire = !_autoFire;
                SetStatus(_autoFire ? "自动开炮：已开启" : "自动开炮：已关闭");
            });

            CreateIconButton(hudSafeRt, "BackHarbor", "icons/back", new Vector2(58f, 1020f), new Vector2(64f, 64f), LeaveTableToLobby);

            _tableStatusLabel = CreateLabel(hudSafeRt, "TableStatus", "", 20, new Vector2(0f, 510f), new Vector2(960f, 36f));
            _tableStatusLabel.alignment = TextAnchor.MiddleCenter;
            _tableStatusLabel.color = new Color(1f, 0.96f, 0.80f);

            _localCoinHudLabel = CreateLabel(hudSafeRt, "LocalCoinHud", "", 22, new Vector2(640f, 510f), new Vector2(260f, 36f));
            _localCoinHudLabel.alignment = TextAnchor.MiddleRight;
            _localCoinHudLabel.color = new Color(1f, 0.88f, 0.40f);
        }

        private void ShowLobby()
        {
            _inTable = false;
            _lobbyRoot.SetActive(true);
            _tableRoot.SetActive(false);
            ClearTableEntities();
        }

        public void EnterSeaOnline(DomainSeaZone sea, ulong preferredRoomId = 0)
        {
            _currentSea = sea;
            _offlineMode = false;
            SetStatus($"正在向独立捕鱼战斗服申请进入 {_catalog.GetSeaSpec(sea).Title} ...");

            var req = new JoinSeaHttpRequest
            {
                player_id = devPlayerId,
                display_name = devDisplayName,
                portrait_index = devPortraitIndex,
                sea_zone = (uint)sea,
                preferred_room_id = preferredRoomId,
            };

            StartCoroutine(_session.Gateway.JoinSea(req, resp =>
            {
                if (resp == null || resp.code != 0)
                {
                    SetStatus($"进桌失败：{resp?.error ?? "空响应"}（可先点“离线预览渔场”检查美术）");
                    return;
                }

                var kind = _session.PreferredTransport;
                int port = (int)(kind == TransportKind.WebSocket ? resp.battle_ws_port : resp.battle_tcp_port);
                var endpoint = new TransportEndpoint(kind, resp.battle_host, port, "/ws", resp.battle_ws_tls);

                byte[] payload = Convert.FromBase64String(resp.ticket_payload ?? string.Empty);
                byte[] sig = Convert.FromBase64String(resp.ticket_signature ?? string.Empty);

                var assignment = new FishingTicketAssignment(
                    resp.room_id, resp.sea_zone, resp.seat_index,
                    endpoint, payload, sig, resp.ticket_deadline_sec);

                var verifyReq = new FishingTokenVerifyRequest
                {
                    RoomId = resp.room_id,
                    PlayerId = devPlayerId,
                    DisplayName = devDisplayName,
                    PortraitIndex = devPortraitIndex,
                    TicketPayload = ByteString.CopyFrom(payload),
                    TicketSignature = ByteString.CopyFrom(sig),
                };

                _activeRoomId = resp.room_id;
                _localSeatIndex = resp.seat_index;
                OpenTableBackdrop(sea);
                SetStatus($"已分配房间 #{resp.room_id} 座位 {resp.seat_index + 1}，正在直连 {endpoint} ...");
                _session.FishingLink.ConnectToRoom(assignment, verifyReq.ToByteArray());
            },
            err => SetStatus($"连接捕鱼战斗服失败 ({err})；请先启动 buyu-fishing-server，或点击“离线预览渔场”")));
        }

        private void EnterSeaOffline(DomainSeaZone sea)
        {
            _currentSea = sea;
            _offlineMode = true;
            _activeRoomId = 0;
            _localSeatIndex = 0;
            _localBet = _catalog.GetSeaSpec(sea).MinBet;
            OpenTableBackdrop(sea);
            for (int i = 0; i < 4; i++) _seatRigs[i].SetVacant();
            _seatRigs[0].ApplySeatState(devPlayerId, devDisplayName, devPortraitIndex, _localCannonId, _localBet, _localCoins, 90f, true, true, 0);
            SpawnOfflineWave(8);
            RefreshCannonHud();
            SetStatus($"离线预览 · {_catalog.GetSeaSpec(sea).Title} · 触屏/点击鱼开炮或释放下方 6 大仙法");
        }

        private void OpenTableBackdrop(DomainSeaZone sea)
        {
            _inTable = true;
            _lobbyRoot.SetActive(false);
            _tableRoot.SetActive(true);
            ClearTableEntities();

            var seaAsset = _catalog.GetAsset(_catalog.GetSeaSpec(sea).SceneAssetId);
            _seaBackdrop.sprite = BuyuArtLoader.LoadSprite(seaAsset);
        }

        private void LeaveTableToLobby()
        {
            if (!_offlineMode && _session.FishingLink.State == FishingLinkState.Verified)
            {
                var leave = new FishingLeaveTableRequest { RoomId = _activeRoomId };
                try { _session.FishingLink.SendRoomMessage(FishingLeaveTableRequest.Descriptor.FullName, leave.ToByteArray()); } catch { }
                _session.FishingLink.LeaveTable(FishingLinkCloseReason.TableLeft);
            }
            ShowLobby();
        }

        private void HandleLinkStateChanged(FishingLinkState state)
        {
            if (!_inTable || _offlineMode) return;
            if (state == FishingLinkState.Verified)
                SetStatus($"已联机 · 房间 #{_activeRoomId} · {_catalog.GetSeaSpec(_currentSea).Title} · {CurrentPlatformLabel}");
        }

        private void HandleRoomFrame(WireFrame frame)
        {
            switch (frame.TypeName)
            {
                case "fishing.FishingTokenVerifyResponse":
                case "FishingTokenVerifyResponse":
                {
                    var resp = FishingTokenVerifyResponse.Parser.ParseFrom(frame.Payload);
                    if (!resp.Success)
                    {
                        SetStatus($"入桌校验失败：{resp.Error}");
                        return;
                    }
                    _localSeatIndex = resp.SeatIndex;
                    _serverClockOffsetMs = resp.ServerTimeMs - (ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    _session.FishingLink.MarkVerified();
                    if (resp.Snapshot != null) ApplySnapshot(resp.Snapshot);
                    break;
                }
                case "fishing.FishingSeatUpdate":
                case "FishingSeatUpdate":
                {
                    var upd = FishingSeatUpdate.Parser.ParseFrom(frame.Payload);
                    if (upd.SeatIndex < 4)
                    {
                        if (!upd.Occupied || upd.Seat == null)
                            _seatRigs[upd.SeatIndex].SetVacant();
                        else
                            ApplySeatProto(upd.Seat);
                    }
                    break;
                }
                case "fishing.FishSpawnBatch":
                case "FishSpawnBatch":
                {
                    var batch = FishSpawnBatch.Parser.ParseFrom(frame.Payload);
                    foreach (var f in batch.Fishes) SpawnFishFromProto(f);
                    if (batch.BossIncoming)
                        SpawnPopup(new Vector2(0f, 220f), $"BOSS 来袭：{batch.BossActorId}！", new Color(1f, 0.42f, 0.30f), 36);
                    break;
                }
                case "fishing.FishingFireBroadcast":
                case "FishingFireBroadcast":
                    HandleFireBroadcast(FishingFireBroadcast.Parser.ParseFrom(frame.Payload));
                    break;
                case "fishing.FishingCaptureBroadcast":
                case "FishingCaptureBroadcast":
                    HandleCaptureBroadcast(FishingCaptureBroadcast.Parser.ParseFrom(frame.Payload));
                    break;
                case "fishing.FishingSkillBroadcast":
                case "FishingSkillBroadcast":
                    HandleSkillBroadcast(FishingSkillBroadcast.Parser.ParseFrom(frame.Payload));
                    break;
                case "fishing.FishingErrorNotify":
                case "FishingErrorNotify":
                    SetStatus($"服务端提示：{FishingErrorNotify.Parser.ParseFrom(frame.Payload).Message}");
                    break;
            }
        }

        private void ApplySnapshot(FishingTableSnapshot snap)
        {
            _frozenUntilMs = snap.FrozenUntilMs;
            for (int i = 0; i < 4; i++) _seatRigs[i].SetVacant();
            foreach (var s in snap.Seats) ApplySeatProto(s);
            foreach (var f in snap.Fishes) SpawnFishFromProto(f);
            RefreshCannonHud();
        }

        private void ApplySeatProto(FishingSeatInfo s)
        {
            if (s.SeatIndex >= 4) return;
            bool isLocal = s.PlayerId == devPlayerId;
            if (isLocal)
            {
                _localSeatIndex = s.SeatIndex;
                _localCannonId = Math.Max(1u, s.CannonId);
                _localBet = Math.Max(1u, s.CannonBet);
                _localCoins = s.Coins;
                RefreshCannonHud();
            }
            _seatRigs[s.SeatIndex].ApplySeatState(
                s.PlayerId, s.DisplayName, s.PortraitIndex,
                s.CannonId, s.CannonBet, s.Coins, s.AimAngleDeg,
                isLocal, s.Online, s.GuardUntilMs);
        }

        private void SpawnFishFromProto(FishEntityInfo f)
        {
            if (_fishes.ContainsKey(f.FishId)) return;
            var go = new GameObject($"Fish_{f.FishId}_{f.ActorId}", typeof(RectTransform));
            go.transform.SetParent(_fishLayer, false);
            var view = go.AddComponent<BuyuFishView>();
            view.Initialize(
                _catalog, f.FishId, f.SpeciesIndex, f.ActorId,
                f.IsBoss, f.MaxHp, f.CurHp,
                new Vector2(f.StartX, f.StartY),
                new Vector2(f.CtrlX, f.CtrlY),
                new Vector2(f.EndX, f.EndY),
                f.SpawnTimeMs, f.DurationMs);
            _fishes[f.FishId] = view;
        }

        private void HandleFireBroadcast(FishingFireBroadcast fire)
        {
            if (fire.SeatIndex >= 4) return;
            var rig = _seatRigs[fire.SeatIndex];
            rig.SetAimAngle(fire.AimAngleDeg);
            if (fire.PlayerId == devPlayerId)
            {
                _localCoins = fire.RemainingCoins;
                RefreshCannonHud();
            }
            SpawnBulletVisual(fire.BulletId, fire.SeatIndex, fire.PlayerId == devPlayerId, fire.AimAngleDeg, fire.TargetFishId);
        }

        private void HandleCaptureBroadcast(FishingCaptureBroadcast cap)
        {
            if (cap.PlayerId == devPlayerId)
            {
                _localCoins = cap.PlayerCoins;
                RefreshCannonHud();
            }

            if (_fishes.TryGetValue(cap.FishId, out var fish))
            {
                Vector2 pos = fish.GetBodyCenterStagePosition();
                if (cap.IsBoss && !cap.Captured)
                {
                    fish.UpdateBossHp(cap.FishCurHp, cap.FishMaxHp);
                    fish.TriggerHitFlash();
                    PlayOneShotFx("fx-hit", pos);
                }
                else if (cap.Captured)
                {
                    _fishes.Remove(cap.FishId);
                    PlayOneShotFx("fx-net", pos);
                    PlayOneShotFx("fx-capture", pos);
                    SpawnPopup(pos + new Vector2(0f, 36f), $"+{cap.RewardCoins:N0}", new Color(1f, 0.90f, 0.35f), cap.IsBoss ? 40 : 28);
                    fish.PlayCapture(() => { if (fish != null) Destroy(fish.gameObject); });
                }
                else
                {
                    fish.TriggerHitFlash();
                    PlayOneShotFx("fx-net", pos);
                }
            }
        }

        private void HandleSkillBroadcast(FishingSkillBroadcast sk)
        {
            if (sk.PlayerId == devPlayerId)
            {
                _localCoins = sk.RemainingCoins;
                RefreshCannonHud();
            }
            if (sk.FrozenUntilMs > _frozenUntilMs)
                _frozenUntilMs = sk.FrozenUntilMs;

            Vector2 pos = new Vector2(sk.TargetX, sk.TargetY);
            switch (sk.Skill)
            {
                case FishingSkillType.SkillIce:     PlayOneShotFx("fx-ice", Vector2.zero); break;
                case FishingSkillType.SkillThunder: PlayOneShotFx("fx-thunder", pos); break;
                case FishingSkillType.SkillGather:  PlayOneShotFx("fx-gather", pos); break;
                case FishingSkillType.SkillTrack:   ApplyTrackLock(sk.TargetFishId); break;
                case FishingSkillType.SkillGuard:
                    if (sk.SeatIndex < 4)
                        PlayOneShotFx("fx-guard", _seatRigs[sk.SeatIndex].GetTurretStagePosition(_stageRect));
                    break;
                case FishingSkillType.SkillSurge:   PlayOneShotFx("fx-surge", pos); break;
            }

            foreach (var c in sk.Captures)
                HandleCaptureBroadcast(c);
        }

        private void Update()
        {
            if (!_ready || !_inTable) return;

            ulong nowMs = NowServerMs;
            float dt = Time.unscaledDeltaTime;

            if (_freezeOverlay != null)
                _freezeOverlay.gameObject.SetActive(_frozenUntilMs > nowMs);

            for (int i = 0; i < 4; i++)
                _seatRigs[i].TickVisual(nowMs);

            var expired = new List<ulong>();
            foreach (var kv in _fishes)
            {
                kv.Value.TickMotion(nowMs, _frozenUntilMs, dt);
                if (kv.Value.Expired) expired.Add(kv.Key);
            }
            foreach (var id in expired)
            {
                if (_fishes.TryGetValue(id, out var f))
                {
                    _fishes.Remove(id);
                    Destroy(f.gameObject);
                }
            }

            if (_offlineMode)
            {
                _offlineSpawnTimer -= dt;
                if (_offlineSpawnTimer <= 0f && _fishes.Count < 10)
                {
                    _offlineSpawnTimer = 2.4f;
                    SpawnOfflineWave(3);
                }
            }

            HandleAimAndFireInput(dt);
            TickBullets(dt);
            TickPopups(dt);
        }

        /// <summary>
        /// Unified pointer input supporting Touch (Android / iOS / WeChat Mini-Game)
        /// and Mouse (PC / WebGL).
        /// </summary>
        private static bool TryGetPrimaryPointer(out Vector2 screenPos, out bool fireHeld, out bool overUi)
        {
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                screenPos = t.position;
                fireHeld = t.phase == TouchPhase.Began || t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary;
                overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);
                return true;
            }

            screenPos = Input.mousePosition;
            fireHeld = Input.GetMouseButton(0);
            overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            return true;
        }

        private void HandleAimAndFireInput(float dt)
        {
            _fireCooldown = Mathf.Max(0f, _fireCooldown - dt);
            var localRig = _seatRigs[_localSeatIndex];
            if (!localRig.IsOccupied) return;

            TryGetPrimaryPointer(out Vector2 screenPos, out bool pointerHeld, out bool overUi);
            Vector2 pointerLocal;
            bool hasPointer = RectTransformUtility.ScreenPointToLocalPointInRectangle(_stageRect, screenPos, null, out pointerLocal);
            if (hasPointer)
            {
                Vector2 dir = pointerLocal - localRig.GetTurretStagePosition(_stageRect);
                float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                localRig.SetAimAngle(deg);
            }

            bool clickedStage = pointerHeld && !overUi;
            bool wantFire = (clickedStage || _autoFire || Input.GetKey(KeyCode.Space)) && _fireCooldown <= 0f;
            if (!wantFire) return;

            ulong targetId = 0;
            Vector2 aimTarget = pointerLocal;
            if (_lockedFishId != 0 && _fishes.TryGetValue(_lockedFishId, out var lockedFish) && !lockedFish.Capturing)
            {
                targetId = _lockedFishId;
                aimTarget = lockedFish.GetBodyCenterStagePosition();
            }
            else if (hasPointer)
            {
                foreach (var kv in _fishes)
                {
                    if (kv.Value.ContainsStagePoint(pointerLocal))
                    {
                        targetId = kv.Key;
                        aimTarget = kv.Value.GetBodyCenterStagePosition();
                        break;
                    }
                }
            }

            Vector2 fireDir = aimTarget - localRig.GetTurretStagePosition(_stageRect);
            float aimDeg = Mathf.Atan2(fireDir.y, fireDir.x) * Mathf.Rad2Deg;
            localRig.SetAimAngle(aimDeg);
            _fireCooldown = 0.22f;

            if (_offlineMode)
            {
                if (_localCoins < _localBet) return;
                _localCoins -= _localBet;
                RefreshCannonHud();
                SpawnBulletVisual(++_offlineNextId, _localSeatIndex, true, aimDeg, targetId);
            }
            else if (_session.FishingLink.State == FishingLinkState.Verified)
            {
                var req = new FishingFireRequest
                {
                    ClientShotSeq = ++_shotSeq,
                    AimAngleDeg = aimDeg,
                    TargetFishId = targetId,
                };
                _session.FishingLink.SendRoomMessage(FishingFireRequest.Descriptor.FullName, req.ToByteArray());
            }
        }

        private void SpawnBulletVisual(ulong bulletId, uint seatIndex, bool isLocal, float aimAngleDeg, ulong targetFishId)
        {
            var rig = _seatRigs[seatIndex];
            var proj = _catalog.Database.projectile;
            var img = CreateImage(_bulletLayer, $"Bullet_{bulletId}");
            var asset = _catalog.GetAsset(proj.asset);
            img.sprite = BuyuArtLoader.LoadSprite(asset);
            img.rectTransform.pivot = new Vector2(proj.headAnchor[0], 1f - proj.headAnchor[1]);
            img.rectTransform.sizeDelta = new Vector2(asset.displayWidth, asset.displayHeight);

            Vector2 muzzlePos = rig.GetMuzzleStagePosition(_stageRect);
            img.rectTransform.anchoredPosition = muzzlePos;

            float rad = aimAngleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            float artAngle = Mathf.Atan2(-proj.artForward[1], proj.artForward[0]) * Mathf.Rad2Deg;
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, aimAngleDeg - artAngle);

            _bullets.Add(new ActiveBullet
            {
                BulletId = bulletId,
                SeatIndex = seatIndex,
                IsLocal = isLocal,
                TargetFishId = targetFishId,
                Position = muzzlePos,
                Velocity = dir * 1050f,
                Image = img,
                LifeRemaining = 4.0f,
            });
        }

        private void TickBullets(float dt)
        {
            float halfW = _stageRect.rect.width * 0.5f;
            float halfH = _stageRect.rect.height * 0.5f;
            var proj = _catalog.Database.projectile;
            float artAngle = Mathf.Atan2(-proj.artForward[1], proj.artForward[0]) * Mathf.Rad2Deg;

            for (int i = _bullets.Count - 1; i >= 0; i--)
            {
                var b = _bullets[i];
                b.LifeRemaining -= dt;
                if (b.LifeRemaining <= 0f)
                {
                    Destroy(b.Image.gameObject);
                    _bullets.RemoveAt(i);
                    continue;
                }

                if (b.TargetFishId != 0 && _fishes.TryGetValue(b.TargetFishId, out var locked) && !locked.Capturing)
                {
                    Vector2 toTarget = locked.GetBodyCenterStagePosition() - b.Position;
                    if (toTarget.sqrMagnitude > 1f)
                        b.Velocity = toTarget.normalized * 1050f;
                }

                b.Position += b.Velocity * dt;
                if (b.Position.x < -halfW || b.Position.x > halfW) { b.Velocity.x = -b.Velocity.x; b.Position.x = Mathf.Clamp(b.Position.x, -halfW, halfW); }
                if (b.Position.y < -halfH || b.Position.y > halfH) { b.Velocity.y = -b.Velocity.y; b.Position.y = Mathf.Clamp(b.Position.y, -halfH, halfH); }

                b.Image.rectTransform.anchoredPosition = b.Position;
                float moveDeg = Mathf.Atan2(b.Velocity.y, b.Velocity.x) * Mathf.Rad2Deg;
                b.Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, moveDeg - artAngle);

                BuyuFishView hitFish = null;
                foreach (var kv in _fishes)
                {
                    if (kv.Value.ContainsStagePoint(b.Position))
                    {
                        hitFish = kv.Value;
                        break;
                    }
                }
                if (hitFish != null)
                {
                    if (b.IsLocal)
                        ReportBulletHit(b, hitFish);
                    Destroy(b.Image.gameObject);
                    _bullets.RemoveAt(i);
                }
            }
        }

        private void ReportBulletHit(ActiveBullet b, BuyuFishView fish)
        {
            if (_offlineMode)
            {
                bool captured = UnityEngine.Random.value < 0.45f;
                long reward = captured ? _localBet * 10L : 0L;
                _localCoins += reward;
                HandleCaptureBroadcast(new FishingCaptureBroadcast
                {
                    SeatIndex = _localSeatIndex,
                    PlayerId = devPlayerId,
                    BulletId = b.BulletId,
                    FishId = fish.FishId,
                    Captured = captured,
                    RewardCoins = reward,
                    PlayerCoins = _localCoins,
                    IsBoss = fish.IsBoss,
                });
                return;
            }

            if (_session.FishingLink.State == FishingLinkState.Verified)
            {
                var hit = new FishingHitRequest { BulletId = b.BulletId, FishId = fish.FishId };
                _session.FishingLink.SendRoomMessage(FishingHitRequest.Descriptor.FullName, hit.ToByteArray());
            }
        }

        private void CycleCannon()
        {
            _localCannonId = (_localCannonId % (uint)_catalog.Database.cannons.Length) + 1u;
            SendCannonSwitch();
        }

        private void AdjustBet(int delta)
        {
            var spec = _catalog.GetSeaSpec(_currentSea);
            long step = Math.Max(1u, spec.MinBet);
            long next = _localBet + delta * step;
            _localBet = (uint)Math.Clamp(next, spec.MinBet, spec.MaxBet);
            SendCannonSwitch();
        }

        private void SendCannonSwitch()
        {
            RefreshCannonHud();
            if (_offlineMode)
            {
                _seatRigs[_localSeatIndex].ApplySeatState(devPlayerId, devDisplayName, devPortraitIndex,
                    _localCannonId, _localBet, _localCoins, 90f, true, true, 0);
                return;
            }
            if (_session.FishingLink.State == FishingLinkState.Verified)
            {
                var req = new FishingSwitchCannonRequest { CannonId = _localCannonId, CannonBet = _localBet };
                _session.FishingLink.SendRoomMessage(FishingSwitchCannonRequest.Descriptor.FullName, req.ToByteArray());
            }
        }

        private void TriggerSkill(DomainSkillId skill)
        {
            if (_skillCooldownEnd.TryGetValue(skill, out float until) && Time.unscaledTime < until)
                return;
            _skillCooldownEnd[skill] = Time.unscaledTime + 2.0f;

            ulong targetId = 0;
            foreach (var kv in _fishes) { if (!kv.Value.Capturing) { targetId = kv.Key; break; } }

            var protoSkill = (FishingSkillType)(int)skill;
            if (_offlineMode)
            {
                HandleSkillBroadcast(new FishingSkillBroadcast
                {
                    SeatIndex = _localSeatIndex,
                    PlayerId = devPlayerId,
                    Skill = protoSkill,
                    TargetFishId = targetId,
                    FrozenUntilMs = skill == DomainSkillId.Freeze ? NowServerMs + 5000UL : _frozenUntilMs,
                    GuardUntilMs = skill == DomainSkillId.Guard ? NowServerMs + 10000UL : 0UL,
                    RemainingCoins = _localCoins,
                });
                return;
            }

            if (_session.FishingLink.State == FishingLinkState.Verified)
            {
                var req = new FishingCastSkillRequest
                {
                    Skill = protoSkill,
                    TargetX = 0f,
                    TargetY = 0f,
                    TargetFishId = targetId,
                };
                _session.FishingLink.SendRoomMessage(FishingCastSkillRequest.Descriptor.FullName, req.ToByteArray());
            }
        }

        private void ApplyTrackLock(ulong fishId)
        {
            if (_lockedFishId != 0 && _fishes.TryGetValue(_lockedFishId, out var prev))
                prev.SetLocked(false);
            _lockedFishId = fishId;
            if (fishId != 0 && _fishes.TryGetValue(fishId, out var next))
                next.SetLocked(true);
        }

        private void PlayOneShotFx(string clipId, Vector2 stagePos)
        {
            if (!_catalog.TryGetClip(clipId, out var clip)) return;
            var go = new GameObject($"FX_{clipId}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_fxLayer, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition = stagePos;
            var player = go.AddComponent<BuyuClipPlayer>();
            player.Target = img;
            player.SetClip(clip, autoPlay: true, onComplete: () => { if (go != null) Destroy(go); });
        }

        private void SpawnOfflineWave(int count)
        {
            ulong nowMs = NowServerMs;
            for (int i = 0; i < count; i++)
            {
                uint sp = (uint)UnityEngine.Random.Range(1, _catalog.FishSwimClips.Count + 1);
                bool left = UnityEngine.Random.value < 0.5f;
                SpawnFishFromProto(new FishEntityInfo
                {
                    FishId = ++_offlineNextId,
                    SpeciesIndex = sp,
                    ActorId = _catalog.ResolveFishActorId(sp, null),
                    SpawnTimeMs = nowMs,
                    DurationMs = (uint)UnityEngine.Random.Range(12000, 20000),
                    Multiplier = 5,
                    IsBoss = sp >= 34,
                    MaxHp = sp >= 34 ? 1200u : 1u,
                    CurHp = sp >= 34 ? 1200u : 1u,
                    StartX = left ? -1050f : 1050f,
                    StartY = UnityEngine.Random.Range(-260f, 260f),
                    CtrlX = UnityEngine.Random.Range(-220f, 220f),
                    CtrlY = UnityEngine.Random.Range(-280f, 280f),
                    EndX = left ? 1050f : -1050f,
                    EndY = UnityEngine.Random.Range(-260f, 260f),
                });
            }
        }

        private void RefreshCannonHud()
        {
            var cannon = _catalog.GetCannonByIndex(_localCannonId);
            if (_cannonNameLabel != null) _cannonNameLabel.text = cannon.name;
            if (_betValueLabel != null) _betValueLabel.text = $"{_localBet} 倍";
            if (_localCoinHudLabel != null) _localCoinHudLabel.text = $"灵币：{_localCoins:N0}";
        }

        private void SpawnPopup(Vector2 pos, string text, Color color, int fontSize)
        {
            var lbl = CreateLabel(_popupLayer, "Popup", text, fontSize, pos, new Vector2(360f, 48f));
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = color;
            _popups.Add(new FloatingPopup { Label = lbl, Remaining = 1.15f });
        }

        private void TickPopups(float dt)
        {
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                var p = _popups[i];
                p.Remaining -= dt;
                if (p.Remaining <= 0f)
                {
                    if (p.Label != null) Destroy(p.Label.gameObject);
                    _popups.RemoveAt(i);
                    continue;
                }
                p.Label.rectTransform.anchoredPosition += new Vector2(0f, 65f * dt);
                var c = p.Label.color;
                c.a = Mathf.Clamp01(p.Remaining / 0.6f);
                p.Label.color = c;
            }
        }

        private void ClearTableEntities()
        {
            foreach (var kv in _fishes) if (kv.Value != null) Destroy(kv.Value.gameObject);
            _fishes.Clear();
            foreach (var b in _bullets) if (b.Image != null) Destroy(b.Image.gameObject);
            _bullets.Clear();
            foreach (var p in _popups) if (p.Label != null) Destroy(p.Label.gameObject);
            _popups.Clear();
            _lockedFishId = 0;
            _frozenUntilMs = 0;
        }

        private void SetStatus(string msg)
        {
            if (_lobbyStatusLabel != null) _lobbyStatusLabel.text = msg;
            if (_tableStatusLabel != null) _tableStatusLabel.text = msg;
        }

        private BuyuRegisteredControl CreateRegisteredButton(Transform parent, string familyId, string label, Vector2 anchor, Action onClick)
        {
            var go = new GameObject($"Btn_{familyId}_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = Vector2.zero;
            var ctrl = go.AddComponent<BuyuRegisteredControl>();
            var dict = new Dictionary<string, ArtAsset>(_catalog.Assets, StringComparer.Ordinal);
            ctrl.Init(_catalog.GetUiFamily(familyId), dict, _catalog.PrimaryFont, label, onClick);
            return ctrl;
        }

        private void CreateIconButton(Transform parent, string name, string iconId, Vector2 bottomLeftPos, Vector2 size, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _catalog.LoadSprite(iconId);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.anchoredPosition = bottomLeftPos;
            rt.sizeDelta = size;
            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
        }

        private Image CreateImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private Text CreateLabel(Transform parent, string name, string text, int fontSize, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var lbl = go.GetComponent<Text>();
            lbl.font = _catalog.PrimaryFont;
            lbl.fontSize = fontSize;
            lbl.text = text;
            lbl.color = Color.white;
            lbl.raycastTarget = false;
            var rt = lbl.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return lbl;
        }

        private static RectTransform CreateLayer(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            StretchFull(rt);
            return rt;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
