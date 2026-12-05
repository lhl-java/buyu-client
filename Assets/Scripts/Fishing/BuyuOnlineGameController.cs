using System;
using System.Collections;
using System.Collections.Generic;
using Buyu;
using BuyuClient.Art;
using BuyuClient.Audio;
using BuyuClient.Net;
using BuyuClient.Platform;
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
    /// Full 5-platform (PC + Android + iOS + WebGL + WeChat Mini-Game) online
    /// multiplayer Buyu client wired to ALL 31 UI screens, ALL 924 baseline PNGs,
    /// and ALL 16 multiplayer-v1 art deliverables (112 new PNGs, 7 new clips).
    /// </summary>
    [RequireComponent(typeof(BuyuSessionCoordinator))]
    public sealed class BuyuOnlineGameController : MonoBehaviour
    {
        private sealed class ActiveBullet
        {
            public ulong BulletId;
            public uint SeatIndex;
            public uint CannonId;
            public uint CannonBet;
            public bool IsLocal;
            public ulong TargetFishId;
            public Vector2 Position;
            public Vector2 Velocity;
            public Image Image;
            public float LifeRemaining;
        }

        private sealed class FlyingCoin
        {
            public GameObject Go;
            public RectTransform Rect;
            public Vector2 Start;
            public Vector2 Ctrl;
            public Vector2 End;
            public float Elapsed;
            public float Duration;
        }

        private sealed class ActiveSword
        {
            public ulong SwordId;
            public uint SeatIndex;
            public bool IsLocal;
            public Vector2 Position;
            public Vector2 Velocity;
            public Image Image;
            public float LifeRemaining;
            public bool BurstSent;
            public readonly Dictionary<ulong, float> HitCooldowns = new();
        }

        private sealed class FloatingPopup
        {
            public Text Label;
            public float Remaining;
        }

        [Header("Server & Player Profile")]
        [SerializeField] private string serverHttpBaseUrl = "http://127.0.0.1:8081";
        [SerializeField] private ulong devPlayerId;
        [SerializeField] private string devDisplayName = "青云渔仙";
        [SerializeField] private uint devPortraitIndex;
        [SerializeField] private string runtimeArtCdnBaseUrl = "";

        private BuyuSessionCoordinator _session;
        private BuyuAudioEngine _audio;
        private BuyuArtCatalog _catalog;
        private BuyuMetaApiClient _metaApi;
        private BuyuMetaPanelsController _panels;

        private PlayerProfileDto _profile;
        private List<ShopItemDto> _shopCatalog = new();
        private MonetizationCatalogDto _monetizationCatalog = BuyuMetaApiClient.CreateOfflineMonetizationCatalog();
        private TournamentCatalogDto _tournamentCatalog = BuyuMetaApiClient.CreateOfflineTournamentCatalog();

        private RectTransform _canvasRoot;
        private RectTransform _overlayRoot;
        private GameObject _startRoot;
        private GameObject _loadingRoot;
        private Image _loadingFill;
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
        private Image _tableSharedThemeGarland;
        private Text _tableSharedThemeLabel;
        private Image _freezeOverlay;
        private BuyuClippedBar _feverBar;
        private BuyuFactionBondBadge _factionBondBadge;
        private BuyuFishingRaceBar _fishingRaceBar;
        private BuyuTournamentHudBar _tournamentHudBar;
        private GameObject _fireSwordBtnGo;
        private Text _bountyLabel;
        private Text _lobbyStatusLabel;
        private Text _lobbyCoinsLabel;
        private Text _lobbyJadeLabel;
        private Text _lobbyShardsLabel;
        private Image _lobbyPortraitFrameImg;
        private Image _lobbyPortraitImg;
        private Text _lobbyNameLabel;
        private GameObject _lobbyDaoGuideGo;
        private Image _lobbyClassicsHeroImg;
        private Text _lobbyHeroTagLabel;
        private Text _tableStatusLabel;
        private Text _roomBadgeLabel;
        private Text _localCoinHudLabel;
        private float _shakeTimer;
        private Text _cannonNameLabel;
        private Text _betValueLabel;

        private readonly BuyuCannonRig[] _seatRigs = new BuyuCannonRig[4];
        private readonly Dictionary<ulong, BuyuFishView> _fishes = new();
        private readonly List<ActiveBullet> _bullets = new();
        private readonly List<ActiveSword> _swords = new();
        private readonly List<FlyingCoin> _flyingCoins = new();
        private readonly List<FloatingPopup> _popups = new();
        private readonly Dictionary<DomainSkillId, float> _skillCooldownEnd = new();

        private bool _ready;
        private bool _inTable;
        private bool _inTournament;
        private string _activeTournamentCupId = "cup_rookie_spring";
        private bool _offlineMode;
        private bool _preferWsOnNative = true;
        private bool _localSwordReady;
#if !UNITY_EDITOR
        private bool _seaArtPreloaded;
#endif
        private DomainSeaZone _currentSea = DomainSeaZone.ShallowShores;
        private uint _localSeatIndex;
        private uint _localCannonId = 1;
        private uint _localBet = 1;
        private long _localCoins = 20000;
        private uint _localSpiritEnergy;
        private ulong _localFeverUntilMs;
        private uint _shotSeq;
        private ulong _serverClockOffsetMs;
        private ulong _frozenUntilMs;
        private ulong _lockedFishId;
        private bool _autoFire;
        private float _fireCooldown;
        private float _offlineSpawnTimer;
        private ulong _offlineNextId = 1;
        private ulong _activeRoomId;
        private Vector2 _gamepadCursorStage = Vector2.zero;
        private bool _usingGamepadCursor;

        public static string CurrentPlatformLabel => PlatformServiceRegistry.Active.DisplayName;

        private bool ApplyCommandLineOverrides()
        {
            bool muteAudio = false;
#if !UNITY_WEBGL
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                {
                    string arg = args[i];
                    if (string.Equals(arg, "-buyu-mute", StringComparison.OrdinalIgnoreCase))
                    {
                        muteAudio = true;
                        continue;
                    }
                    if (i + 1 >= args.Length) continue;
                    string val = args[i + 1];
                    if (string.Equals(arg, "-buyu-uid", StringComparison.OrdinalIgnoreCase) && ulong.TryParse(val, out ulong parsedUid) && parsedUid > 0)
                    {
                        devPlayerId = parsedUid;
                        i++;
                    }
                    else if (string.Equals(arg, "-buyu-name", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(val))
                    {
                        devDisplayName = val.Trim();
                        i++;
                    }
                    else if (string.Equals(arg, "-buyu-portrait", StringComparison.OrdinalIgnoreCase) && uint.TryParse(val, out uint parsedPortrait))
                    {
                        devPortraitIndex = parsedPortrait;
                        i++;
                    }
                    else if (string.Equals(arg, "-buyu-server", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(val))
                    {
                        serverHttpBaseUrl = val.Trim().TrimEnd('/');
                        i++;
                    }
                }
            }
            catch
            {
                // Ignore CLI parsing failures on restricted runtimes
            }
#endif
            return muteAudio;
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            bool muteAudioFromCli = ApplyCommandLineOverrides();
            if (devPlayerId == 0)
                devPlayerId = (ulong)UnityEngine.Random.Range(10000, 99999);
            if (!string.IsNullOrWhiteSpace(runtimeArtCdnBaseUrl))
                BuyuArtLoader.RuntimeArtBaseUrl = runtimeArtCdnBaseUrl;

            _session = GetComponent<BuyuSessionCoordinator>();
            _session.SetGatewayBaseUrl(serverHttpBaseUrl);
            _audio = GetComponent<BuyuAudioEngine>() ?? gameObject.AddComponent<BuyuAudioEngine>();
            if (muteAudioFromCli)
                AudioListener.volume = 0f;
            _metaApi = new BuyuMetaApiClient(serverHttpBaseUrl);
            _profile = BuyuMetaApiClient.CreateOfflineFallbackProfile(devPlayerId, devDisplayName, devPortraitIndex);

            _session.FishingLink.OnRoomFrame += HandleRoomFrame;
            _session.FishingLink.OnStateChanged += HandleLinkStateChanged;
            _session.FishingLink.OnError += err => SetStatus($"网络提示：{err}");
            _session.SetTicketReissueHandler(HandleTicketReissueRequested);
            _session.FishingLink.OnClosed += reason =>
            {
                if (_inTable && !_offlineMode && reason != FishingLinkCloseReason.TableLeft)
                    BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "连接中断", $"与捕鱼战斗服连接断开 ({reason})，是否返回仙港？", ShowLobby, "返回仙港");
            };

            BuildRootCanvas();
            BuildLoadingUI();

#if !UNITY_EDITOR
            // Tier 1 boot preload: Core UI, Harbor, Icons, Portraits, Cannons & VFX first (6-way parallel)
            // so WebGL & WeChat Mini-Game boot into the Harbor swiftly without blocking on all 36 fish species.
            var db = BuyuArtLoader.LoadDatabase();
            var corePaths = CollectCoreBootArtPaths(db);
            yield return BuyuArtLoader.PreloadRuntimeAssetsAsync(corePaths, p =>
            {
                if (_loadingFill != null) _loadingFill.fillAmount = p;
                if (_loadingLabel != null) _loadingLabel.text = $"正在加载核心仙港资源... {(int)(p * 100)}%";
            });
#else
            if (_loadingFill != null) _loadingFill.fillAmount = 1f;
            yield return null;
#endif
            if (_loadingRoot != null) Destroy(_loadingRoot);

            _catalog = new BuyuArtCatalog();
            _panels = new BuyuMetaPanelsController(
                this, _overlayRoot, _catalog, _metaApi, _session.Gateway,
                () => _profile, ApplyProfileDto, () => _shopCatalog, () => _monetizationCatalog, () => _tournamentCatalog,
                (sea, rid) => EnterSeaOnline(sea, rid),
                cupId => EnterTournamentOnline(cupId),
                () => _preferWsOnNative, v => _preferWsOnNative = v, SetStatus);

            BuildStartUI();
            BuildLobbyUI();
            BuildTableUI();
            _ready = true;
            ShowStartScreen();

            StartCoroutine(_metaApi.Login(devPlayerId, devDisplayName, devPortraitIndex, resp =>
            {
                if (resp != null && resp.code == 0 && resp.profile != null)
                {
                    if (resp.shop != null) _shopCatalog = resp.shop;
                    if (resp.monetization != null) _monetizationCatalog = resp.monetization;
                    if (resp.tournament != null) _tournamentCatalog = resp.tournament;
                    ApplyProfileDto(resp.profile);
                }
            }, _ => { }));
        }

        private void ApplyProfileDto(PlayerProfileDto p)
        {
            if (p == null) return;
            _profile = p;
            _localCoins = p.coins;
            _localCannonId = Math.Max(1u, p.equipped_cannon);
            devDisplayName = p.display_name;
            devPortraitIndex = p.portrait_index;
            RefreshLobbyHud();
            RefreshCannonHud();
        }

        private static List<string> CollectCoreBootArtPaths(ArtDatabase db)
        {
            var list = new List<string>(360);
            if (db.assets != null)
                foreach (var a in db.assets)
                    if (a != null && !string.IsNullOrEmpty(a.file)) list.Add(a.file);
            if (db.clips != null)
                foreach (var c in db.clips)
                    if (c?.frames != null && (c.actorId == "dao-child" || c.id.StartsWith("fx-", StringComparison.Ordinal)))
                        foreach (var f in c.frames)
                            if (f != null && !string.IsNullOrEmpty(f.file)) list.Add(f.file);
            return list;
        }

        private static List<string> CollectAllFishClipPaths(ArtDatabase db)
        {
            var list = new List<string>(820);
            if (db.clips != null)
                foreach (var c in db.clips)
                    if (c?.frames != null && c.actorId != "dao-child" && !c.id.StartsWith("fx-", StringComparison.Ordinal))
                        foreach (var f in c.frames)
                            if (f != null && !string.IsNullOrEmpty(f.file)) list.Add(f.file);
            return list;
        }

        private IEnumerator EnsureSeaArtPreloaded(Action onReady)
        {
#if UNITY_EDITOR
            onReady?.Invoke();
            yield break;
#else
            if (!_seaArtPreloaded)
            {
                SetStatus("正在按需载入渔场灵鱼与 Boss 动画资源...");
                var fishPaths = CollectAllFishClipPaths(BuyuArtLoader.LoadDatabase());
                yield return BuyuArtLoader.PreloadRuntimeAssetsAsync(fishPaths, p =>
                {
                    SetStatus($"正在按需载入渔场灵鱼资源... {(int)(p * 100)}%");
                });
                _seaArtPreloaded = true;
            }
            onReady?.Invoke();
#endif
        }

        private void HandleTicketReissueRequested(FishingTicketAssignment prev)
        {
            if (!_inTable || _offlineMode) return;
            SetStatus($"正在自动续签房间 #{prev.RoomId} 战斗票据并无缝重连...");
            var req = new JoinSeaHttpRequest
            {
                player_id = devPlayerId,
                display_name = devDisplayName,
                portrait_index = devPortraitIndex,
                sea_zone = prev.SeaZoneId,
                preferred_room_id = prev.RoomId,
            };
            StartCoroutine(_session.Gateway.JoinSea(req, resp =>
            {
                if (resp == null || resp.code != 0)
                {
                    SetStatus($"续签重连失败：{resp?.error ?? "空响应"}");
                    return;
                }
                var kind = GetActiveTransportKind();
                int port = (int)(kind == TransportKind.WebSocket ? resp.battle_ws_port : resp.battle_tcp_port);
                var endpoint = new TransportEndpoint(kind, resp.battle_host, port, "/ws", resp.battle_ws_tls);
                byte[] payload = Convert.FromBase64String(resp.ticket_payload ?? string.Empty);
                byte[] sig = Convert.FromBase64String(resp.ticket_signature ?? string.Empty);
                var assignment = new FishingTicketAssignment(
                    resp.room_id, resp.sea_zone, resp.seat_index, endpoint, payload, sig, resp.ticket_deadline_sec);
                var verifyReq = new FishingTokenVerifyRequest
                {
                    RoomId = resp.room_id,
                    PlayerId = devPlayerId,
                    DisplayName = devDisplayName,
                    PortraitIndex = devPortraitIndex,
                    TicketPayload = ByteString.CopyFrom(payload),
                    TicketSignature = ByteString.CopyFrom(sig),
                };
                _session.FishingLink.ConnectToRoom(assignment, verifyReq.ToByteArray());
            }, err => SetStatus($"重连续签失败 ({err})")));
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

            var overlayGo = new GameObject("ModalOverlayRoot", typeof(RectTransform));
            overlayGo.transform.SetParent(_canvasRoot, false);
            _overlayRoot = overlayGo.GetComponent<RectTransform>();
            StretchFull(_overlayRoot);

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform, false);
            }
        }

        private void BuildLoadingUI()
        {
            _loadingRoot = new GameObject("LoadingScreen", typeof(RectTransform), typeof(Image));
            _loadingRoot.transform.SetParent(_canvasRoot, false);
            _loadingRoot.transform.SetAsFirstSibling();
            var bg = _loadingRoot.GetComponent<Image>();
            bg.color = new Color(0.03f, 0.09f, 0.11f, 1f);
            StretchFull(bg.rectTransform);

            var barBg = new GameObject("ProgressTrack", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(_loadingRoot.transform, false);
            var trackImg = barBg.GetComponent<Image>();
            trackImg.color = new Color(0.10f, 0.24f, 0.24f, 1f);
            trackImg.rectTransform.anchorMin = trackImg.rectTransform.anchorMax = new Vector2(0.5f, 0.28f);
            trackImg.rectTransform.sizeDelta = new Vector2(680f, 26f);

            var fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(trackImg.rectTransform, false);
            _loadingFill = fillGo.GetComponent<Image>();
            _loadingFill.color = new Color(0.95f, 0.78f, 0.30f, 1f);
            _loadingFill.type = Image.Type.Filled;
            _loadingFill.fillMethod = Image.FillMethod.Horizontal;
            StretchFull(_loadingFill.rectTransform);

            var txtGo = new GameObject("LoadingText", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(_loadingRoot.transform, false);
            _loadingLabel = txtGo.GetComponent<Text>();
            _loadingLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _loadingLabel.fontSize = 26;
            _loadingLabel.alignment = TextAnchor.MiddleCenter;
            _loadingLabel.color = new Color(1f, 0.95f, 0.80f);
            _loadingLabel.text = "灵海仙渔 · 正在载入资源...";
            _loadingLabel.rectTransform.anchorMin = _loadingLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.36f);
            _loadingLabel.rectTransform.sizeDelta = new Vector2(760f, 44f);
        }

        private void BuildStartUI()
        {
            _startRoot = new GameObject("StartScreen", typeof(RectTransform));
            _startRoot.transform.SetParent(_canvasRoot, false);
            _startRoot.transform.SetSiblingIndex(0);
            StretchFull(_startRoot.GetComponent<RectTransform>());

            var bg = CreateImage(_startRoot.transform, "StartHarborBg");
            bg.sprite = _catalog.LoadSprite(_catalog.GetHarborSceneId());
            StretchFull(bg.rectTransform);

            var safe = new GameObject("StartSafe", typeof(RectTransform), typeof(BuyuSafeAreaFitter));
            safe.transform.SetParent(_startRoot.transform, false);
            var safeRt = safe.GetComponent<RectTransform>();
            StretchFull(safeRt);

            // Spring-festival-v1: Top festive Daoist Q-style garland border on Start Screen
            var startGarland = CreateImage(safeRt, "StartFestiveGarland");
            startGarland.sprite = _catalog.LoadSprite(BuyuArtCatalog.HarborFestiveGarland);
            startGarland.rectTransform.anchorMin = startGarland.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            startGarland.rectTransform.pivot = new Vector2(0.5f, 1f);
            startGarland.rectTransform.anchoredPosition = Vector2.zero;
            startGarland.rectTransform.sizeDelta = new Vector2(1920f, 220f);

            var logo = CreateImage(safeRt, "BrandLogo");
            logo.sprite = _catalog.LoadSprite(_catalog.Database.logoAssetId);
            logo.rectTransform.anchorMin = logo.rectTransform.anchorMax = new Vector2(0.5f, 0.74f);
            logo.rectTransform.sizeDelta = new Vector2(640f, 320f);

            var guideGo = new GameObject("StartDaoChild", typeof(RectTransform), typeof(Image));
            guideGo.transform.SetParent(safeRt, false);
            var guideImg = guideGo.GetComponent<Image>();
            guideImg.raycastTarget = false;
            guideImg.rectTransform.anchorMin = guideImg.rectTransform.anchorMax = new Vector2(0.84f, 0.24f);
            var clipPlayer = guideGo.AddComponent<BuyuClipPlayer>();
            clipPlayer.Target = guideImg;
            clipPlayer.SetClip(_catalog.GetClip("dao-child/celebrate"), autoPlay: true);

            BuyuUiToolkit.CreateRegisteredButton(safeRt, _catalog, "primary", "踏入灵海仙港",
                new Vector2(0.5f, 0.24f), Vector2.zero, ShowLobby, 1.0f);

            var acctTag = CreateLabel(safeRt, "StartAccountBadge", $"当前账号：{devDisplayName} (UID {devPlayerId})",
                22, new Vector2(0f, -365f), new Vector2(860f, 36f));
            acctTag.alignment = TextAnchor.MiddleCenter;
            acctTag.color = BuyuUiToolkit.WarmGold;

            var tag = CreateLabel(safeRt, "Tagline", $"游四海，战龙王，逍遥做渔仙 · {CurrentPlatformLabel}",
                22, new Vector2(0f, -430f), new Vector2(960f, 36f));
            tag.alignment = TextAnchor.MiddleCenter;
            tag.color = BuyuUiToolkit.LightCream;

            CreateIconButton(safeRt, "StartNotice", "icons/mail", new Vector2(1740f, 990f), new Vector2(62f, 62f), () =>
                BuyuUiToolkit.ShowRewardPopup(_overlayRoot, _catalog, "仙港公告", "全 5 端多人联机捕鱼现已开放！全套多人美术（6 炮专属弹丸、Boss 共斗怒态、阵型横幅与爆金转环）已全面实装！"));
            CreateIconButton(safeRt, "StartSettings", "icons/settings", new Vector2(1820f, 990f), new Vector2(62f, 62f), () => _panels.OpenSettingsPanel(false));
        }

        private void BuildLobbyUI()
        {
            _lobbyRoot = new GameObject("HarborLobby", typeof(RectTransform));
            _lobbyRoot.transform.SetParent(_canvasRoot, false);
            _lobbyRoot.transform.SetSiblingIndex(0);
            StretchFull(_lobbyRoot.GetComponent<RectTransform>());

            var harborBg = CreateImage(_lobbyRoot.transform, "HarborBackdrop");
            harborBg.sprite = _catalog.LoadSprite(_catalog.GetHarborSceneId());
            StretchFull(harborBg.rectTransform);

            var lobbySafe = new GameObject("LobbySafeHud", typeof(RectTransform), typeof(BuyuSafeAreaFitter));
            lobbySafe.transform.SetParent(_lobbyRoot.transform, false);
            var lobbySafeRt = lobbySafe.GetComponent<RectTransform>();
            StretchFull(lobbySafeRt);

            // Spring-festival-v1: Top festive Daoist Q-style garland border on Harbor Lobby
            var lobbyGarland = CreateImage(lobbySafeRt, "LobbyFestiveGarland");
            lobbyGarland.sprite = _catalog.LoadSprite(BuyuArtCatalog.HarborFestiveGarland);
            lobbyGarland.rectTransform.anchorMin = lobbyGarland.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            lobbyGarland.rectTransform.pivot = new Vector2(0.5f, 1f);
            lobbyGarland.rectTransform.anchoredPosition = Vector2.zero;
            lobbyGarland.rectTransform.sizeDelta = new Vector2(1920f, 220f);

            var logo = CreateImage(lobbySafeRt, "OfficialLogo");
            logo.sprite = _catalog.LoadSprite(_catalog.Database.logoAssetId);
            var logoRt = logo.rectTransform;
            logoRt.anchorMin = logoRt.anchorMax = new Vector2(0.5f, 1f);
            logoRt.pivot = new Vector2(0.5f, 1f);
            logoRt.anchoredPosition = new Vector2(0f, -6f);
            logoRt.sizeDelta = new Vector2(360f, 180f);

            _lobbyDaoGuideGo = new GameObject("DaoChildGuide", typeof(RectTransform), typeof(Image), typeof(Button));
            _lobbyDaoGuideGo.transform.SetParent(lobbySafeRt, false);
            var guideImg = _lobbyDaoGuideGo.GetComponent<Image>();
            guideImg.rectTransform.anchorMin = guideImg.rectTransform.anchorMax = new Vector2(0.08f, 0.24f);
            var guidePlayer = _lobbyDaoGuideGo.AddComponent<BuyuClipPlayer>();
            guidePlayer.Target = guideImg;
            guidePlayer.SetClip(_catalog.GetClip("dao-child/idle"), autoPlay: true);
            _lobbyDaoGuideGo.GetComponent<Button>().onClick.AddListener(() => _panels.OpenProfilePanel());

            // Multiplayer-v2 Classics Hero standing showcase (关羽 / 鲁智深 / 孙悟空)
            var heroGo = new GameObject("ClassicsHeroShowcase", typeof(RectTransform), typeof(Image), typeof(Button), typeof(BuyuHeroIdleBob));
            heroGo.transform.SetParent(lobbySafeRt, false);
            _lobbyClassicsHeroImg = heroGo.GetComponent<Image>();
            _lobbyClassicsHeroImg.preserveAspect = true;
            _lobbyClassicsHeroImg.rectTransform.anchorMin = _lobbyClassicsHeroImg.rectTransform.anchorMax = new Vector2(0.09f, 0.34f);
            _lobbyClassicsHeroImg.rectTransform.sizeDelta = new Vector2(310f, 310f);
            heroGo.GetComponent<Button>().onClick.AddListener(() => _panels.OpenProfilePanel());
            _lobbyHeroTagLabel = CreateLabel(_lobbyClassicsHeroImg.rectTransform, "HeroTag", "", 18, new Vector2(0f, -158f), new Vector2(260f, 32f));
            _lobbyHeroTagLabel.alignment = TextAnchor.MiddleCenter;
            _lobbyHeroTagLabel.color = BuyuUiToolkit.WarmGold;
            heroGo.SetActive(false);

            var profGo = new GameObject("ProfileCapsule", typeof(RectTransform), typeof(Image), typeof(Button));
            profGo.transform.SetParent(lobbySafeRt, false);
            var profImg = profGo.GetComponent<Image>();
            profImg.sprite = _catalog.LoadSprite("ui/hud/resource-capsule");
            profImg.type = Image.Type.Sliced;
            var profRt = profImg.rectTransform;
            profRt.anchorMin = profRt.anchorMax = new Vector2(0f, 1f);
            profRt.pivot = new Vector2(0f, 1f);
            profRt.anchoredPosition = new Vector2(28f, -20f);
            profRt.sizeDelta = new Vector2(320f, 82f);
            profGo.GetComponent<Button>().onClick.AddListener(() => _panels.OpenProfilePanel());

            _lobbyPortraitFrameImg = CreateImage(profRt, "PlayerPortraitFrame");
            _lobbyPortraitFrameImg.sprite = _catalog.LoadSprite("ui/panels/portrait-frame");
            _lobbyPortraitFrameImg.preserveAspect = true;
            _lobbyPortraitFrameImg.rectTransform.anchorMin = _lobbyPortraitFrameImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _lobbyPortraitFrameImg.rectTransform.anchoredPosition = new Vector2(44f, 0f);
            _lobbyPortraitFrameImg.rectTransform.sizeDelta = new Vector2(68f, 68f);

            _lobbyPortraitImg = CreateImage(_lobbyPortraitFrameImg.rectTransform, "PlayerPortrait");
            _lobbyPortraitImg.preserveAspect = true;
            _lobbyPortraitImg.rectTransform.anchorMin = _lobbyPortraitImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _lobbyPortraitImg.rectTransform.anchoredPosition = Vector2.zero;
            _lobbyPortraitImg.rectTransform.sizeDelta = new Vector2(54f, 54f);

            _lobbyNameLabel = CreateLabel(profRt, "PlayerName", "", 20, new Vector2(90f, 16f), new Vector2(210f, 28f));
            _lobbyNameLabel.alignment = TextAnchor.MiddleLeft;
            _lobbyCoinsLabel = CreateLabel(profRt, "LobbyCoins", "", 19, new Vector2(90f, -16f), new Vector2(210f, 26f));
            _lobbyCoinsLabel.color = BuyuUiToolkit.WarmGold;
            _lobbyCoinsLabel.alignment = TextAnchor.MiddleLeft;

            _lobbyJadeLabel = CreateResourcePill(lobbySafeRt, "icons/jade", new Vector2(1420f, 1020f));
            _lobbyShardsLabel = CreateResourcePill(lobbySafeRt, "icons/jade-shard", new Vector2(1660f, 1020f));

            var seas = _catalog.PlayableSeas;
            for (int i = 0; i < seas.Count; i++)
            {
                var spec = seas[i];
                var card = CreateImage(lobbySafeRt, $"SeaCard_{spec.Zone}");
                card.sprite = _catalog.LoadSprite("ui/panels/panel-compact");
                card.type = Image.Type.Sliced;
                var cardRt = card.rectTransform;
                cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.24f + i * 0.195f, 0.54f);
                cardRt.sizeDelta = new Vector2(315f, 360f);

                var thumb = CreateImage(cardRt, "SeaThumbnail");
                thumb.sprite = _catalog.LoadSprite(spec.SceneAssetId);
                thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                thumb.rectTransform.pivot = new Vector2(0.5f, 1f);
                thumb.rectTransform.anchoredPosition = new Vector2(0f, -24f);
                thumb.rectTransform.sizeDelta = new Vector2(266f, 150f);

                var title = CreateLabel(cardRt, "Title", spec.Title, 26, new Vector2(0f, -14f), new Vector2(280f, 36f));
                title.alignment = TextAnchor.MiddleCenter;
                title.color = BuyuUiToolkit.DarkInk;

                var sub = CreateLabel(cardRt, "Sub", spec.Subtitle, 18, new Vector2(0f, -50f), new Vector2(280f, 28f));
                sub.alignment = TextAnchor.MiddleCenter;
                sub.color = BuyuUiToolkit.DarkInk;

                BuyuUiToolkit.CreateRegisteredButton(cardRt, _catalog, "primary", "联机入桌",
                    new Vector2(0.5f, 0.15f), Vector2.zero, () => EnterSeaOnline(spec.Zone, 0), 0.78f);
            }

            BuyuUiToolkit.CreateRegisteredButton(lobbySafeRt, _catalog, "primary", "公平晋级大奖赛",
                new Vector2(0.50f, 0.25f), Vector2.zero, () => _panels.OpenTournamentPanel(false), 0.80f);
            BuyuUiToolkit.CreateRegisteredButton(lobbySafeRt, _catalog, "secondary", "浏览多人房间",
                new Vector2(0.28f, 0.25f), Vector2.zero, () => _panels.OpenRoomsPanel(DomainSeaZone.ShallowShores), 0.74f);
            BuyuUiToolkit.CreateRegisteredButton(lobbySafeRt, _catalog, "secondary", "离线预览渔场",
                new Vector2(0.72f, 0.25f), Vector2.zero, () => EnterSeaOffline(DomainSeaZone.ShallowShores), 0.74f);

            var navRail = CreateImage(lobbySafeRt, "LobbyNavRail");
            navRail.sprite = _catalog.LoadSprite("ui/hud/bottom-rail");
            navRail.type = Image.Type.Sliced;
            var navRt = navRail.rectTransform;
            navRt.anchorMin = navRt.anchorMax = new Vector2(0.5f, 0f);
            navRt.pivot = new Vector2(0.5f, 0f);
            navRt.anchoredPosition = new Vector2(0f, 10f);
            navRt.sizeDelta = new Vector2(1420f, 106f);

            var navItems = new (string icon, string label, Action action)[]
            {
                ("icons/cannon",          "炮台", () => _panels.OpenCannonsPanel()),
                ("icons/skill",           "技能", () => _panels.OpenSkillsPanel()),
                ("icons/book",            "图鉴", () => _panels.OpenEncyclopediaPanel()),
                ("ui/additions/backpack", "背包", () => _panels.OpenBagPanel()),
                ("icons/task",            "任务", () => _panels.OpenTasksPanel(false)),
                ("icons/achievement",     "成就", () => _panels.OpenTasksPanel(true)),
                ("icons/gift",            "签到", () => _panels.OpenSignInPanel()),
                ("icons/shell",           "活动", () => _panels.OpenEventsPanel()),
                ("icons/shop",            "商城", () => _panels.OpenShopPanel()),
                ("icons/mail",            "邮件", () => _panels.OpenMailPanel()),
                ("icons/friend",          "好友", () => _panels.OpenFriendsPanel()),
                ("icons/rank",            "排行", () => _panels.OpenRankingPanel("coins")),
                ("icons/settings",        "设置", () => _panels.OpenSettingsPanel(false)),
            };
            for (int i = 0; i < navItems.Length; i++)
                CreateLabeledNavIcon(navRt, navItems[i].icon, navItems[i].label, new Vector2(78f + i * 104f, 54f), navItems[i].action);

            _lobbyStatusLabel = CreateLabel(lobbySafeRt, "LobbyStatus",
                $"运行端：{CurrentPlatformLabel} · 独立多人捕鱼战斗服已就绪",
                19, new Vector2(0f, -388f), new Vector2(1380f, 34f));
            _lobbyStatusLabel.alignment = TextAnchor.MiddleCenter;
            _lobbyStatusLabel.color = BuyuUiToolkit.LightCream;

            RefreshLobbyHud();
        }

        private Text CreateResourcePill(RectTransform parent, string iconId, Vector2 bottomLeftPos)
        {
            var pill = CreateImage(parent, $"Pill_{iconId}");
            pill.sprite = _catalog.LoadSprite("ui/hud/resource-capsule");
            pill.type = Image.Type.Sliced;
            pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = new Vector2(0f, 0f);
            pill.rectTransform.anchoredPosition = bottomLeftPos;
            pill.rectTransform.sizeDelta = new Vector2(210f, 56f);

            var ic = CreateImage(pill.rectTransform, "Icon");
            ic.sprite = _catalog.LoadSprite(iconId);
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(30f, 0f);
            ic.rectTransform.sizeDelta = new Vector2(40f, 40f);

            var lbl = CreateLabel(pill.rectTransform, "Value", "0", 20, new Vector2(22f, 0f), new Vector2(140f, 32f));
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = BuyuUiToolkit.WarmGold;
            return lbl;
        }

        private void CreateLabeledNavIcon(RectTransform parent, string iconId, string label, Vector2 bottomLeftPos, Action onClick)
        {
            var go = new GameObject($"Nav_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _catalog.LoadSprite(iconId);
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.anchoredPosition = bottomLeftPos + new Vector2(0f, 8f);
            rt.sizeDelta = new Vector2(60f, 60f);
            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

            var lbl = CreateLabel(rt, "Label", label, 16, new Vector2(0f, -40f), new Vector2(84f, 24f));
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = BuyuUiToolkit.LightCream;
        }

        private void RefreshLobbyHud()
        {
            if (_profile == null || _catalog == null) return;
            if (_lobbyPortraitImg != null) _lobbyPortraitImg.sprite = _catalog.LoadSprite(_catalog.GetPortraitId(_profile.portrait_index));
            if (_lobbyPortraitFrameImg != null)
            {
                string frameCos = null;
                _profile.equipped_cosmetics?.TryGetValue("frame", out frameCos);
                string frameAsset = _catalog.GetPortraitFrameId(frameCos);
                _lobbyPortraitFrameImg.sprite = _catalog.LoadSprite(frameAsset);
                bool hasFortune = string.Equals(frameAsset, BuyuArtCatalog.FrameFortuneGold, StringComparison.Ordinal);
                _lobbyPortraitFrameImg.rectTransform.sizeDelta = hasFortune ? new Vector2(74f, 74f) : new Vector2(64f, 64f);
            }
            string titlePrefix = "";
            if (_profile.equipped_cosmetics != null && _profile.equipped_cosmetics.TryGetValue("title", out var titleId))
            {
                if (titleId == "cos_title_fortune_master") titlePrefix = "[八方来财] ";
                else if (titleId == "cos_title_fishing_sage") titlePrefix = "[灵海渔圣] ";
            }
            if (_lobbyNameLabel != null) _lobbyNameLabel.text = $"{titlePrefix}{_profile.display_name} (#{_profile.player_id})";
            if (_lobbyCoinsLabel != null) _lobbyCoinsLabel.text = $"灵币：{_profile.coins:N0}";
            if (_lobbyJadeLabel != null) _lobbyJadeLabel.text = _profile.jade.ToString("N0");
            if (_lobbyShardsLabel != null) _lobbyShardsLabel.text = _profile.shards.ToString("N0");

            bool isClassicsHero = _catalog.TryGetClassicsHero(_profile.portrait_index, out var hero);
            if (_lobbyDaoGuideGo != null) _lobbyDaoGuideGo.SetActive(!isClassicsHero);
            if (_lobbyClassicsHeroImg != null)
            {
                _lobbyClassicsHeroImg.gameObject.SetActive(isClassicsHero);
                if (isClassicsHero)
                {
                    _lobbyClassicsHeroImg.sprite = _catalog.LoadSprite(hero.AssetId);
                    if (_lobbyHeroTagLabel != null) _lobbyHeroTagLabel.text = $"{hero.Name} · {hero.BlessingName}";
                }
            }
        }

        private void BuildTableUI()
        {
            _tableRoot = new GameObject("FishingTable", typeof(RectTransform));
            _tableRoot.transform.SetParent(_canvasRoot, false);
            _tableRoot.transform.SetSiblingIndex(0);
            _stageRect = _tableRoot.GetComponent<RectTransform>();
            StretchFull(_stageRect);

            _seaBackdrop = CreateImage(_stageRect, "SeaBackdrop");
            StretchFull(_seaBackdrop.rectTransform);

            _fishLayer = CreateLayer(_stageRect, "FishLayer");
            _bulletLayer = CreateLayer(_stageRect, "BulletLayer");
            _fxLayer = CreateLayer(_stageRect, "FxLayer");
            _seatLayer = CreateLayer(_stageRect, "SeatLayer");
            _popupLayer = CreateLayer(_stageRect, "PopupLayer");

            // Item 7: Full 1920x1080 real ice-frost-screen overlay (alpha=0 center)
            _freezeOverlay = CreateImage(_stageRect, "IceFrostOverlay");
            _freezeOverlay.sprite = _catalog.LoadSprite(BuyuArtCatalog.IceFrostScreen);
            _freezeOverlay.color = Color.white;
            StretchFull(_freezeOverlay.rectTransform);
            _freezeOverlay.gameObject.SetActive(false);

            var hudSafe = new GameObject("TableSafeHud", typeof(RectTransform), typeof(BuyuSafeAreaFitter));
            hudSafe.transform.SetParent(_stageRect, false);
            var hudSafeRt = hudSafe.GetComponent<RectTransform>();
            StretchFull(hudSafeRt);

            // Multiplayer Social Visual Sharing: shared festive room theme activated when ANY teammate owns cos_room_spring_banquet
            _tableSharedThemeGarland = CreateImage(hudSafeRt, "SharedRoomThemeGarland");
            _tableSharedThemeGarland.sprite = _catalog.LoadSprite(BuyuArtCatalog.HarborFestiveGarland);
            _tableSharedThemeGarland.color = new Color(1f, 1f, 1f, 0.88f);
            _tableSharedThemeGarland.rectTransform.anchorMin = _tableSharedThemeGarland.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _tableSharedThemeGarland.rectTransform.pivot = new Vector2(0.5f, 1f);
            _tableSharedThemeGarland.rectTransform.anchoredPosition = Vector2.zero;
            _tableSharedThemeGarland.rectTransform.sizeDelta = new Vector2(1920f, 170f);
            _tableSharedThemeGarland.gameObject.SetActive(false);

            _tableSharedThemeLabel = CreateLabel(hudSafeRt, "SharedRoomThemeLabel", "", 15, new Vector2(0f, 470f), new Vector2(560f, 26f));
            _tableSharedThemeLabel.alignment = TextAnchor.MiddleCenter;
            _tableSharedThemeLabel.color = BuyuUiToolkit.WarmGold;
            _tableSharedThemeLabel.gameObject.SetActive(false);

            Vector2[] seatAnchors = { new(0.28f, 0.12f), new(0.72f, 0.12f), new(0.28f, 0.88f), new(0.72f, 0.88f) };
            for (uint i = 0; i < 4; i++)
            {
                var seatGo = new GameObject($"CannonSeat_{i}", typeof(RectTransform));
                seatGo.transform.SetParent(_seatLayer, false);
                var rig = seatGo.AddComponent<BuyuCannonRig>();
                rig.Initialize(_catalog, i, seatAnchors[i], () =>
                {
                    PlatformServiceRegistry.Active.TriggerFriendInvite(
                        _activeRoomId, _catalog.GetSeaSpec(_currentSea).Title, SetStatus);
                    _panels.OpenFriendsPanel();
                });
                _seatRigs[i] = rig;
            }

            // Item 5: Real table-bounty-plaque (641x337, display 256x135, contentRect [82,114,560,197])
            var bountyAsset = _catalog.GetAsset(BuyuArtCatalog.TableBountyPlaque);
            var bountyCard = CreateImage(hudSafeRt, "BountyPlaque");
            bountyCard.sprite = BuyuArtLoader.LoadSprite(bountyAsset);
            var bRt = bountyCard.rectTransform;
            bRt.anchorMin = bRt.anchorMax = new Vector2(0f, 1f);
            bRt.pivot = new Vector2(0f, 1f);
            bRt.anchoredPosition = new Vector2(96f, -8f);
            bRt.sizeDelta = new Vector2(bountyAsset.displayWidth * 1.15f, bountyAsset.displayHeight * 1.15f);
            _bountyLabel = BuyuUiToolkit.CreateText(bRt, "BountyText", _catalog.PrimaryFont, "全桌悬赏：等待刷新...", 15, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            _bountyLabel.rectTransform.anchorMin = new Vector2(82f / 641f, 1f - 197f / 337f);
            _bountyLabel.rectTransform.anchorMax = new Vector2(560f / 641f, 1f - 114f / 337f);
            _bountyLabel.rectTransform.offsetMin = _bountyLabel.rectTransform.offsetMax = Vector2.zero;

            // Multiplayer-v3 Item 1: Persistent top-left Three-Realms Faction Bond HUD badge
            _factionBondBadge = BuyuFactionBondBadge.Create(hudSafeRt, _catalog, new Vector2(96f, -166f));

            // Multiplayer-v3 Item 4: Top-center 60s Fishing Race mini scorebar
            _fishingRaceBar = BuyuFishingRaceBar.Create(hudSafeRt, _catalog);

            // Tournament-v1: Top-center live Fair Multi-Round Elimination Bracket HUD
            _tournamentHudBar = BuyuTournamentHudBar.Create(hudSafeRt, _catalog);

            // Spring-festival-v1 + Multiplayer-v3: Dedicated normal/pressed Guanhai Xianjian launch button!
            var swordBtnGo = new GameObject("FireGuanhaiSwordBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            swordBtnGo.transform.SetParent(hudSafeRt, false);
            var swordBg = swordBtnGo.GetComponent<Image>();
            var swordNormalSpr = _catalog.LoadSprite(BuyuArtCatalog.SwordLaunchBtnNormal);
            var swordPressedSpr = _catalog.LoadSprite(BuyuArtCatalog.SwordLaunchBtnPressed);
            swordBg.sprite = swordNormalSpr;
            var swordBtn = swordBtnGo.GetComponent<Button>();
            swordBtn.transition = Selectable.Transition.SpriteSwap;
            swordBtn.spriteState = new SpriteState { pressedSprite = swordPressedSpr, highlightedSprite = swordNormalSpr, selectedSprite = swordNormalSpr };
            var swRt = swordBg.rectTransform;
            swRt.anchorMin = swRt.anchorMax = new Vector2(0.5f, 0f);
            swRt.anchoredPosition = new Vector2(0f, 202f);
            swRt.sizeDelta = new Vector2(320f, 80f);
            var swIcon = CreateImage(swRt, "SwordIcon");
            swIcon.sprite = _catalog.LoadSprite(BuyuArtCatalog.ProjectileGuanhaiSword);
            swIcon.preserveAspect = true;
            swIcon.rectTransform.anchorMin = swIcon.rectTransform.anchorMax = new Vector2(0.24f, 0.5f);
            swIcon.rectTransform.anchoredPosition = Vector2.zero;
            swIcon.rectTransform.sizeDelta = new Vector2(44f, 44f);
            var swLbl = CreateLabel(swRt, "SwordLabel", "发射贯海仙剑！", 19, new Vector2(28f, 0f), new Vector2(180f, 34f));
            swLbl.alignment = TextAnchor.MiddleCenter;
            swLbl.color = BuyuUiToolkit.DarkInk;
            swordBtn.onClick.AddListener(FireGuanhaiSword);
            swordBtnGo.SetActive(false);
            _fireSwordBtnGo = swordBtnGo;

            // Item 6: Real cannon-rage-energy-frame / -fill / -aura (1248x240, fillRect [201,119,1049,163])
            _feverBar = BuyuClippedBar.Create(
                hudSafeRt, _catalog,
                BuyuArtCatalog.RageEnergyFrame,
                BuyuArtCatalog.RageEnergyFill,
                BuyuArtCatalog.RageEnergyAura,
                new Vector2(310f, 60f),
                Rect.MinMaxRect(201f, 119f, 1049f, 163f),
                new Vector2(1248f, 240f),
                14);
            var feverRt = _feverBar.GetComponent<RectTransform>();
            feverRt.anchorMin = feverRt.anchorMax = new Vector2(0.5f, 0f);
            feverRt.anchoredPosition = new Vector2(0f, 126f);
            _feverBar.SetProgress(0f, "仙气蓄力 0/100", false);

            // Item 8: All 6 Tactical Emote Icon Buttons on right edge
            var emotes = _catalog.TacticalEmotes;
            for (int i = 0; i < emotes.Count; i++)
            {
                var em = emotes[i];
                var eGo = new GameObject($"Emote_{em.EmoteId}", typeof(RectTransform), typeof(Image), typeof(Button));
                eGo.transform.SetParent(hudSafeRt, false);
                var eBg = eGo.GetComponent<Image>();
                eBg.sprite = _catalog.LoadSprite("ui/hud/slot-normal");
                eBg.rectTransform.anchorMin = eBg.rectTransform.anchorMax = new Vector2(1f, 0.72f - i * 0.082f);
                eBg.rectTransform.anchoredPosition = new Vector2(-50f, 0f);
                eBg.rectTransform.sizeDelta = new Vector2(68f, 68f);

                var ic = CreateImage(eBg.rectTransform, "Icon");
                ic.sprite = _catalog.LoadSprite(em.IconAssetId);
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                ic.rectTransform.sizeDelta = new Vector2(52f, 52f);

                string capturedId = em.EmoteId;
                eGo.GetComponent<Button>().onClick.AddListener(() => SendQuickEmote(capturedId));
            }

            // Bottom HUD Rail
            var rail = CreateImage(hudSafeRt, "BottomRail");
            rail.sprite = _catalog.LoadSprite("ui/hud/bottom-rail");
            rail.type = Image.Type.Sliced;
            var railRt = rail.rectTransform;
            railRt.anchorMin = railRt.anchorMax = new Vector2(0.5f, 0f);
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

            CreateIconButton(railRt, "PrevCannon", "icons/cannon", new Vector2(670f, 48f), new Vector2(56f, 56f), CycleCannon);
            _cannonNameLabel = CreateLabel(railRt, "CannonName", "葫芦炮", 18, new Vector2(215f, 18f), new Vector2(130f, 26f));
            _cannonNameLabel.alignment = TextAnchor.MiddleCenter;

            CreateIconButton(railRt, "BetMinus", "icons/minus", new Vector2(780f, 48f), new Vector2(46f, 46f), () => AdjustBet(-1));
            _betValueLabel = CreateLabel(railRt, "BetValue", "1 倍", 20, new Vector2(310f, 0f), new Vector2(96f, 30f));
            _betValueLabel.alignment = TextAnchor.MiddleCenter;
            _betValueLabel.color = BuyuUiToolkit.WarmGold;
            CreateIconButton(railRt, "BetPlus", "icons/plus", new Vector2(895f, 48f), new Vector2(46f, 46f), () => AdjustBet(1));

            CreateIconButton(railRt, "AutoFire", "icons/auto", new Vector2(975f, 48f), new Vector2(56f, 56f), () =>
            {
                _autoFire = !_autoFire;
                SetStatus(_autoFire ? "自动开炮：已开启" : "自动开炮：已关闭");
            });

            CreateIconButton(hudSafeRt, "BackHarbor", "icons/back", new Vector2(54f, 1020f), new Vector2(62f, 62f), LeaveTableToLobby);
            CreateIconButton(hudSafeRt, "TableHelp", "icons/settings", new Vector2(1855f, 1020f), new Vector2(56f, 56f), () => _panels.OpenSettingsPanel(true));

            _tableStatusLabel = CreateLabel(hudSafeRt, "TableStatus", "", 19, new Vector2(40f, 512f), new Vector2(760f, 34f));
            _tableStatusLabel.alignment = TextAnchor.MiddleCenter;
            _tableStatusLabel.color = BuyuUiToolkit.LightCream;

            var roomPill = CreateImage(hudSafeRt, "RoomBadgePill");
            roomPill.sprite = _catalog.LoadSprite("ui/hud/resource-capsule");
            roomPill.type = Image.Type.Sliced;
            roomPill.rectTransform.anchorMin = roomPill.rectTransform.anchorMax = new Vector2(1f, 1f);
            roomPill.rectTransform.pivot = new Vector2(1f, 1f);
            roomPill.rectTransform.anchoredPosition = new Vector2(-118f, -18f);
            roomPill.rectTransform.sizeDelta = new Vector2(210f, 44f);
            _roomBadgeLabel = CreateLabel(roomPill.rectTransform, "RoomIdText", "房间 #--", 18, Vector2.zero, new Vector2(190f, 32f));
            _roomBadgeLabel.alignment = TextAnchor.MiddleCenter;
            _roomBadgeLabel.color = BuyuUiToolkit.WarmGold;

            _localCoinHudLabel = CreateLabel(hudSafeRt, "LocalCoinHud", "", 22, new Vector2(430f, 512f), new Vector2(280f, 36f));
            _localCoinHudLabel.alignment = TextAnchor.MiddleRight;
            _localCoinHudLabel.color = BuyuUiToolkit.WarmGold;
        }

        private void ShowStartScreen()
        {
            _inTable = false;
            _startRoot.SetActive(true);
            _lobbyRoot.SetActive(false);
            _tableRoot.SetActive(false);
        }

        private void ShowLobby()
        {
            _inTable = false;
            _startRoot.SetActive(false);
            _lobbyRoot.SetActive(true);
            _tableRoot.SetActive(false);
            ClearTableEntities();
            RefreshLobbyHud();

            StartCoroutine(_metaApi.Login(devPlayerId, devDisplayName, devPortraitIndex, resp =>
            {
                if (resp != null && resp.code == 0 && resp.profile != null)
                    ApplyProfileDto(resp.profile);
            }, _ => { }));
        }

        public void EnterSeaOnline(DomainSeaZone sea, ulong preferredRoomId = 0)
        {
            StartCoroutine(EnsureSeaArtPreloaded(() => EnterSeaOnlineCore(sea, preferredRoomId)));
        }

        public void EnterTournamentOnline(string cupId)
        {
            string targetCup = string.IsNullOrEmpty(cupId) ? "cup_rookie_spring" : cupId;
            StartCoroutine(EnsureSeaArtPreloaded(() => EnterTournamentOnlineCore(targetCup)));
        }

        private void EnterTournamentOnlineCore(string cupId)
        {
            _inTournament = true;
            _activeTournamentCupId = cupId;
            _offlineMode = false;
            SetStatus("正在报名公平晋级大奖赛并匹配同桌选手...");

            StartCoroutine(_metaApi.JoinTournament(devPlayerId, devDisplayName, devPortraitIndex, cupId, resp =>
            {
                if (resp == null || resp.code != 0)
                {
                    _inTournament = false;
                    SetStatus($"报名失败：{resp?.error ?? "空响应"}");
                    return;
                }
                if (resp.profile != null)
                    ApplyProfileDto(resp.profile);

                var sea = (DomainSeaZone)Math.Max(1u, resp.sea_zone);
                _currentSea = sea;
                var kind = GetActiveTransportKind();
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
                if (_roomBadgeLabel != null)
                    _roomBadgeLabel.text = $"{resp.cup_title} #{resp.tournament_id}";
                SetStatus($"已进入【{resp.cup_title}】公平赛桌（全员统一免费筹码），准备开火冲分晋级！");
                _session.FishingLink.ConnectToRoom(assignment, verifyReq.ToByteArray());
            }, err =>
            {
                _inTournament = false;
                SetStatus($"连接锦标赛服务失败 ({err})，请先启动 buyu-fishing-server");
            }));
        }

        private void EnterSeaOnlineCore(DomainSeaZone sea, ulong preferredRoomId)
        {
            _inTournament = false;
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
                    SetStatus($"进桌失败：{resp?.error ?? "空响应"}");
                    return;
                }

                var kind = GetActiveTransportKind();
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

        private TransportKind GetActiveTransportKind()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return TransportKind.WebSocket;
#else
            return _preferWsOnNative ? TransportKind.WebSocket : _session.PreferredTransport;
#endif
        }

        private void EnterSeaOffline(DomainSeaZone sea)
        {
            StartCoroutine(EnsureSeaArtPreloaded(() => EnterSeaOfflineCore(sea)));
        }

        private void EnterSeaOfflineCore(DomainSeaZone sea)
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
            BuyuArrivalBanner.Show(_popupLayer, _catalog, false, "八卦灵阵 · 离线试玩鱼潮");
            SetStatus($"离线预览 · {_catalog.GetSeaSpec(sea).Title} · 触屏/点击鱼开炮或释放 6 大仙法");
        }

        private void OpenTableBackdrop(DomainSeaZone sea)
        {
            _inTable = true;
            _startRoot.SetActive(false);
            _lobbyRoot.SetActive(false);
            _tableRoot.SetActive(true);
            ClearTableEntities();
            _tournamentHudBar?.Hide();
            _seaBackdrop.sprite = _catalog.LoadSprite(_catalog.GetSeaSpec(sea).SceneAssetId);
            if (_roomBadgeLabel != null)
                _roomBadgeLabel.text = _offlineMode ? "离线试玩模式" : $"房间 #{_activeRoomId}";
        }

        private void LeaveTableToLobby()
        {
            if (_inTournament && !_offlineMode && _session.FishingLink.State == FishingLinkState.Verified)
            {
                BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "离开公平晋级赛",
                    "当前比赛仍在进行中，现在退桌将自动放弃本轮晋级资格（不影响主账户灵币）。确定返回仙港？", () =>
                    {
                        _inTournament = false;
                        var leave = new FishingLeaveTableRequest { RoomId = _activeRoomId };
                        try { _session.FishingLink.SendRoomMessage(FishingLeaveTableRequest.Descriptor.FullName, leave.ToByteArray()); } catch { }
                    }, "确认退赛");
                return;
            }
            if (!_offlineMode && _session.FishingLink.State == FishingLinkState.Verified)
            {
                var leave = new FishingLeaveTableRequest { RoomId = _activeRoomId };
                try { _session.FishingLink.SendRoomMessage(FishingLeaveTableRequest.Descriptor.FullName, leave.ToByteArray()); } catch { }
                return;
            }
            ShowLobby();
        }

        private void SendQuickEmote(string emoteId)
        {
            if (_offlineMode)
            {
                Vector2 pos = _seatRigs[_localSeatIndex].GetTurretStagePosition(_stageRect) + new Vector2(0f, 110f);
                BuyuSeatChatBubble.Show(_popupLayer, _catalog, pos, _catalog.GetTacticalEmoteIconId(emoteId), $"{devDisplayName}：道友们一起冲！");
                return;
            }
            if (_session.FishingLink.State == FishingLinkState.Verified)
            {
                var req = new FishingEmoteRequest { EmoteId = emoteId };
                _session.FishingLink.SendRoomMessage(FishingEmoteRequest.Descriptor.FullName, req.ToByteArray());
            }
        }

        private void HandleLinkStateChanged(FishingLinkState state)
        {
            if (!_inTable || _offlineMode) return;
            if (state == FishingLinkState.Verified)
                SetStatus($"房间 #{_activeRoomId} · {_catalog.GetSeaSpec(_currentSea).Title} · {_catalog.GetActiveHeroBlessingSummary(devPortraitIndex)}");
        }

        private void HandleRoomFrame(WireFrame frame)
        {
            switch (frame.TypeName)
            {
                case "fishing.FishingTokenVerifyResponse":
                case "FishingTokenVerifyResponse":
                {
                    var resp = FishingTokenVerifyResponse.Parser.ParseFrom(frame.Payload);
                    if (!resp.Success) { SetStatus($"入桌校验失败：{resp.Error}"); return; }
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
                        if (!upd.Occupied || upd.Seat == null) _seatRigs[upd.SeatIndex].SetVacant();
                        else ApplySeatProto(upd.Seat);
                    }
                    break;
                }
                case "fishing.FishSpawnBatch":
                case "FishSpawnBatch":
                {
                    var batch = FishSpawnBatch.Parser.ParseFrom(frame.Payload);
                    foreach (var f in batch.Fishes) SpawnFishFromProto(f);
                    // Items 1 & 2: Real Shoal / Boss Arrival Banners!
                    if (!string.IsNullOrEmpty(batch.FormationName))
                        BuyuArrivalBanner.Show(_popupLayer, _catalog, false, $"鱼潮来袭 · {batch.FormationName}");
                    if (batch.BossIncoming)
                        BuyuArrivalBanner.Show(_popupLayer, _catalog, true, $"海域 BOSS 降临 · {_catalog.GetBossDisplayName(batch.BossActorId)}");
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
                case "fishing.FishingEmoteBroadcast":
                case "FishingEmoteBroadcast":
                {
                    // Item 8: Real 9-sliced chat-bubble + tactical emote icon
                    var em = FishingEmoteBroadcast.Parser.ParseFrom(frame.Payload);
                    Vector2 pos = em.SeatIndex < 4
                        ? _seatRigs[em.SeatIndex].GetTurretStagePosition(_stageRect) + new Vector2(0f, em.SeatIndex >= 2 ? -115f : 115f)
                        : Vector2.zero;
                    BuyuSeatChatBubble.Show(_popupLayer, _catalog, pos, _catalog.GetTacticalEmoteIconId(em.EmoteId), $"{em.DisplayName}：{em.Text}");
                    break;
                }
                case "fishing.FishingBountyNotify":
                case "FishingBountyNotify":
                    UpdateBountyBanner(FishingBountyNotify.Parser.ParseFrom(frame.Payload).Bounty);
                    break;
                case "fishing.FishingBossSettleBroadcast":
                case "FishingBossSettleBroadcast":
                {
                    // Item 4: Real jackpot-dial-ring + art-glyph numbers on Boss Co-op Victory!
                    var bs = FishingBossSettleBroadcast.Parser.ParseFrom(frame.Payload);
                    string bossTitle = _catalog.GetBossDisplayName(bs.BossActorId);
                    _audio?.PlayJackpot();
                    BuyuJackpotOverlay.Show(_popupLayer, _catalog, $"同桌共斗·诛{bossTitle}", bs.TotalPoolCoins, 3.2f);
                    string summary = $"全桌共斗击败 {bossTitle}！总奖池 {bs.TotalPoolCoins:N0} 灵币\n";
                    foreach (var e in bs.Entries)
                        summary += $"{e.DisplayName}{(e.IsKiller ? "【诛龙一击】" : "")}：伤害 {e.Damage} → +{e.CoopCoins:N0} 灵币 +{e.DropShards} 碎片\n";
                    SetStatus(summary.Replace("\n", " | "));
                    break;
                }
                case "fishing.FishingBossAttackBroadcast":
                case "FishingBossAttackBroadcast":
                    HandleBossAttackBroadcast(FishingBossAttackBroadcast.Parser.ParseFrom(frame.Payload));
                    break;
                case "fishing.FishingFactionBondUpdate":
                case "FishingFactionBondUpdate":
                {
                    var upd = FishingFactionBondUpdate.Parser.ParseFrom(frame.Payload);
                    ApplyFactionBond(upd.Bond, upd.NewlyActivated);
                    break;
                }
                case "fishing.FishingSwordReadyNotify":
                case "FishingSwordReadyNotify":
                {
                    var sw = FishingSwordReadyNotify.Parser.ParseFrom(frame.Payload);
                    if (sw.SeatIndex < 4) _seatRigs[sw.SeatIndex].SetSwordReady(true);
                    if (sw.PlayerId == devPlayerId)
                    {
                        _localSwordReady = true;
                        if (_fireSwordBtnGo != null) _fireSwordBtnGo.SetActive(true);
                        _audio?.PlayJackpot();
                        SpawnPopup(Vector2.zero, "获得【贯海仙剑】免费超级武器！点击发射！", BuyuUiToolkit.WarmGold, 30);
                        SetStatus("恭喜获得【贯海仙剑】！点击底部按钮发射，满屏弹射 5 秒并触发终爆清场！");
                    }
                    else
                    {
                        SetStatus($"{sw.DisplayName} 获得了超级武器【贯海仙剑】！");
                    }
                    break;
                }
                case "fishing.FishingFireSwordBroadcast":
                case "FishingFireSwordBroadcast":
                {
                    var sf = FishingFireSwordBroadcast.Parser.ParseFrom(frame.Payload);
                    if (sf.SeatIndex < 4) _seatRigs[sf.SeatIndex].SetSwordReady(false);
                    if (sf.PlayerId == devPlayerId)
                    {
                        _localSwordReady = false;
                        if (_fireSwordBtnGo != null) _fireSwordBtnGo.SetActive(false);
                    }
                    _audio?.PlayShockwave();
                    SpawnSwordVisual(sf.SwordId, sf.SeatIndex, sf.PlayerId == devPlayerId, sf.AimAngleDeg, sf.DurationMs / 1000f);
                    break;
                }
                case "fishing.FishingSwordBurstBroadcast":
                case "FishingSwordBurstBroadcast":
                    HandleSwordBurstBroadcast(FishingSwordBurstBroadcast.Parser.ParseFrom(frame.Payload));
                    break;
                case "fishing.FishingFortuneWheelBroadcast":
                case "FishingFortuneWheelBroadcast":
                    HandleFortuneWheelBroadcast(FishingFortuneWheelBroadcast.Parser.ParseFrom(frame.Payload));
                    break;
                case "fishing.FishingRedPacketClaimResponse":
                case "FishingRedPacketClaimResponse":
                    HandleRedPacketClaimResponse(FishingRedPacketClaimResponse.Parser.ParseFrom(frame.Payload));
                    break;
                case "fishing.FishingRaceBroadcast":
                case "FishingRaceBroadcast":
                    HandleRaceBroadcast(FishingRaceBroadcast.Parser.ParseFrom(frame.Payload));
                    break;
                case "fishing.FishingTournamentBroadcast":
                case "FishingTournamentBroadcast":
                    HandleTournamentUpdate(FishingTournamentBroadcast.Parser.ParseFrom(frame.Payload).Tournament, isSnapshot: false);
                    break;
                case "fishing.FishingLeaveTableResponse":
                case "FishingLeaveTableResponse":
                {
                    var report = FishingLeaveTableResponse.Parser.ParseFrom(frame.Payload);
                    _session.FishingLink.LeaveTable(FishingLinkCloseReason.TableLeft);
                    _panels.OpenSettlementPanel(report, ShowLobby);
                    break;
                }
                case "fishing.FishingErrorNotify":
                case "FishingErrorNotify":
                {
                    var err = FishingErrorNotify.Parser.ParseFrom(frame.Payload);
                    SetStatus($"服务端提示：{err.Message}");
                    if (err.Code == 4001)
                    {
                        if (_localCoins < 500)
                        {
                            BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "仙港灵泉救济金",
                                "灵币不足以继续开炮！可立即免费领取【灵泉救济金 +3,000 灵币】（每日限 3 次），助你继续畅玩！",
                                () =>
                                {
                                    StartCoroutine(_metaApi.ClaimDailyRelief(devPlayerId, r =>
                                    {
                                        if (r != null && r.code == 0 && r.profile != null)
                                        {
                                            ApplyProfileDto(r.profile);
                                            _audio?.PlayCoin();
                                            BuyuUiToolkit.ShowRewardPopup(_overlayRoot, _catalog, "灵泉救济已到账", r.message ?? "已免费领取 +3,000 灵币！");
                                        }
                                        else
                                        {
                                            SetStatus(r?.error ?? "今日救济金已领完，请打开背包使用钱袋或降低炮倍");
                                            _panels.OpenBagPanel();
                                        }
                                    }, e =>
                                    {
                                        SetStatus($"领取救济金失败 ({e})");
                                        _panels.OpenBagPanel();
                                    }));
                                }, "免费领 +3000");
                        }
                        else
                        {
                            BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "灵币不足", err.Message, () => _panels.OpenBagPanel(), "打开背包");
                        }
                    }
                    break;
                }
            }
        }

        private void UpdateBountyBanner(TableBountyInfo b)
        {
            if (_bountyLabel == null || b == null) return;
            if (b.WinnerPlayerId != 0)
                _bountyLabel.text = $"{b.WinnerName} 夺得悬赏\n+{b.RewardShards}碎片 +{b.RewardShells}灵贝";
            else
                _bountyLabel.text = $"目标：{b.TargetName}\n奖 {b.RewardShards}碎片+{b.RewardShells}灵贝";
        }

        private void ApplySnapshot(FishingTableSnapshot snap)
        {
            _frozenUntilMs = snap.FrozenUntilMs;
            for (int i = 0; i < 4; i++) _seatRigs[i].SetVacant();
            foreach (var s in snap.Seats) ApplySeatProto(s);
            foreach (var f in snap.Fishes) SpawnFishFromProto(f);
            UpdateBountyBanner(snap.ActiveBounty);
            ApplyFactionBond(snap.ActiveBond, newlyActivated: false);
            ApplySharedRoomTheme(snap.SharedRoomThemeId, snap.SharedRoomThemeOwner);
            if (snap.ActiveRace != null && snap.ActiveRace.Active)
                ApplyRaceState(snap.ActiveRace, finished: false);
            else
                ApplyRaceState(null, finished: false);
            if (snap.ActiveTournament != null && snap.ActiveTournament.TournamentId > 0)
                HandleTournamentUpdate(snap.ActiveTournament, isSnapshot: true);
            else
                _tournamentHudBar?.Hide();
            RefreshCannonHud();
        }

        private void HandleTournamentUpdate(FishingTournamentState st, bool isSnapshot)
        {
            if (st == null || st.TournamentId == 0)
            {
                _tournamentHudBar?.Hide();
                return;
            }
            _inTournament = true;
            _activeTournamentCupId = string.IsNullOrEmpty(st.CupId) ? _activeTournamentCupId : st.CupId;
            _tournamentHudBar?.ApplyState(st, devPlayerId, NowServerMs);

            if (isSnapshot)
            {
                if (!string.IsNullOrEmpty(st.Headline))
                    SetStatus(st.Headline);
                return;
            }

            if (st.Phase == TournamentPhase.RoundAdvance)
            {
                // Seamless sea-zone escalation into Round 2 / Round 3 Final!
                var nextSea = (DomainSeaZone)Math.Max(1u, (uint)st.SeaZone);
                _currentSea = nextSea;
                if (_seaBackdrop != null)
                    _seaBackdrop.sprite = _catalog.LoadSprite(_catalog.GetSeaSpec(nextSea).SceneAssetId);
                ClearTableEntities();
                _audio?.PlayJackpot();
                BuyuTournamentResultOverlay.ShowRoundAdvance(_popupLayer, _catalog, st);
                SetStatus(st.Headline);
            }
            else if (st.Phase == TournamentPhase.Eliminated || st.Phase == TournamentPhase.Finished)
            {
                _audio?.PlayJackpot();
                SetStatus(st.Headline);
                // Refresh authoritative player profile (wallet payout + permanent tier promotion + title)
                StartCoroutine(_metaApi.Login(devPlayerId, devDisplayName, devPortraitIndex, resp =>
                {
                    if (resp != null && resp.code == 0 && resp.profile != null)
                        ApplyProfileDto(resp.profile);
                }, _ => { }));

                string replayCup = _activeTournamentCupId;
                BuyuTournamentResultOverlay.ShowSettlementModal(
                    _overlayRoot, _catalog, st, devPlayerId,
                    onPlayAgain: () =>
                    {
                        _session.FishingLink.LeaveTable(FishingLinkCloseReason.TableLeft);
                        EnterTournamentOnline(replayCup);
                    },
                    onBackLobby: () =>
                    {
                        _session.FishingLink.LeaveTable(FishingLinkCloseReason.TableLeft);
                        ShowLobby();
                    });
            }
        }

        private void ApplySharedRoomTheme(string themeId, string ownerName)
        {
            bool active = string.Equals(themeId, "cos_room_spring_banquet", StringComparison.Ordinal);
            if (_tableSharedThemeGarland != null) _tableSharedThemeGarland.gameObject.SetActive(active);
            if (_tableSharedThemeLabel != null)
            {
                _tableSharedThemeLabel.gameObject.SetActive(active);
                if (active)
                {
                    string who = string.IsNullOrEmpty(ownerName) ? "同桌道友" : ownerName;
                    _tableSharedThemeLabel.text = $"★ 全桌共享视觉主题 · {who} 开启【新春聚宝海宴】（0 数值公平联机）";
                }
            }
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
                _localSpiritEnergy = s.SpiritEnergy;
                _localFeverUntilMs = s.FeverUntilMs;
                _localSwordReady = s.SwordReady;
                if (_fireSwordBtnGo != null) _fireSwordBtnGo.SetActive(_localSwordReady);
                RefreshCannonHud();
            }
            _seatRigs[s.SeatIndex].ApplySeatState(
                s.PlayerId, s.DisplayName, s.PortraitIndex,
                s.CannonId, s.CannonBet, s.Coins, s.AimAngleDeg,
                isLocal, s.Online, s.GuardUntilMs,
                s.AvatarFrameId, s.TitleBadge);
            _seatRigs[s.SeatIndex].SetSwordReady(s.SwordReady);
            if (string.Equals(s.RoomThemeId, "cos_room_spring_banquet", StringComparison.Ordinal))
                ApplySharedRoomTheme(s.RoomThemeId, s.DisplayName);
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
                f.SpawnTimeMs, f.DurationMs, f.SpecialTag);
            _fishes[f.FishId] = view;
        }

        private void HandleBossAttackBroadcast(FishingBossAttackBroadcast atk)
        {
            string bossName = _catalog.GetBossDisplayName(atk.BossActorId);

            // Multiplayer-v2 Item 3: Dedicated Boss Counter-Attack Warning Plaque before impact!
            if (atk.WarningMs > 0)
            {
                _audio?.PlayBossAttack();
                BuyuBossCounterWarning.Show(_popupLayer, _catalog,
                    $"{bossName}【{atk.AttackTitle}】预警 · 速开护持灵盾", atk.WarningMs / 1000f);
                SetStatus($"预警：{bossName} 正在蓄力【{atk.AttackTitle}】，立即释放护持灵盾触发反震！");
                return;
            }

            if (_fishes.TryGetValue(atk.FishId, out var boss))
                boss.PlayBossAttack();

            _shakeTimer = 0.45f;
            _audio?.PlayBossAttack();
            BuyuBossCounterWarning.Show(_popupLayer, _catalog, $"{bossName} · {atk.AttackTitle}！", 1.5f);

            foreach (var oc in atk.Outcomes)
            {
                // Multiplayer-v2 Item 4: Play 8-frame 420ms fx-guard-rebound on EVERY guarded cannon seat!
                if (oc.Guarded && oc.SeatIndex < 4)
                    _seatRigs[oc.SeatIndex].PlayGuardRebound(_fxLayer, _stageRect);

                if (oc.PlayerId != devPlayerId) continue;
                _localCoins = oc.PlayerCoins;
                _localSpiritEnergy = oc.NewSpiritEnergy;
                _localFeverUntilMs = oc.FeverUntilMs;
                RefreshCannonHud();

                Vector2 seatPos = oc.SeatIndex < 4
                    ? _seatRigs[oc.SeatIndex].GetTurretStagePosition(_stageRect) + new Vector2(0f, oc.SeatIndex >= 2 ? -90f : 90f)
                    : Vector2.zero;
                if (oc.Guarded)
                {
                    _audio?.PlayGuardCounter();
                    SpawnPopup(seatPos, $"【灵盾反震】+{oc.CounterCoins:N0} 灵币 · +35仙气！", new Color(0.55f, 1f, 0.78f), 30);
                    SetStatus($"护持灵盾成功格挡 {atk.AttackTitle}，触发反震 +{oc.CounterCoins:N0} 灵币！");
                }
                else
                {
                    SpawnPopup(seatPos, $"遭 {atk.AttackTitle} 震荡！下次预警快开护持灵盾", new Color(1f, 0.65f, 0.45f), 24);
                }
            }
        }

        private void HandleFireBroadcast(FishingFireBroadcast fire)
        {
            if (fire.SeatIndex >= 4) return;
            var rig = _seatRigs[fire.SeatIndex];
            rig.SetAimAngle(fire.AimAngleDeg);
            // Item 10: Real fx-muzzle-flash at barrel opening!
            rig.PlayMuzzleFlash(_fxLayer, _stageRect);

            if (fire.PlayerId == devPlayerId)
            {
                _localCoins = fire.RemainingCoins;
                _audio?.PlayShoot();
                RefreshCannonHud();
            }
            SpawnBulletVisual(fire.BulletId, fire.SeatIndex, fire.CannonId, fire.CannonBet, fire.PlayerId == devPlayerId, fire.AimAngleDeg, fire.TargetFishId);
        }

        private void HandleCaptureBroadcast(FishingCaptureBroadcast cap)
        {
            if (cap.PlayerId == devPlayerId)
            {
                _localCoins = cap.PlayerCoins;
                _localSpiritEnergy = cap.SpiritEnergy;
                _localFeverUntilMs = cap.FeverUntilMs;
                RefreshCannonHud();
            }

            if (_fishes.TryGetValue(cap.FishId, out var fish))
            {
                Vector2 pos = fish.GetBodyCenterStagePosition();
                uint seatIdx = Math.Min(3u, cap.SeatIndex);
                uint shooterBet = Math.Max(1u, _seatRigs[seatIdx].CannonBet);
                string netClip = _catalog.GetNetFxClipForShot(shooterBet, _seatRigs[seatIdx].CannonId);

                // Multiplayer-v2 Item 2: Dedicated Co-op Focus Combo Badge plaque (table-combo-badge)
                if (cap.CoopFocusCount >= 2)
                    BuyuTableComboBadge.Show(_popupLayer, _catalog, pos + new Vector2(0f, 88f), cap.CoopFocusCount);

                if (cap.IsBoss && !cap.Captured)
                {
                    fish.UpdateBossHp(cap.FishCurHp, cap.FishMaxHp);
                    fish.TriggerHitFlash();
                    PlayOneShotFx("fx-hit", pos);
                }
                else if (cap.Captured)
                {
                    _fishes.Remove(cap.FishId);
                    // Item 14: Tiered fishing net FX (fx-net / fx-net-mid / fx-net-high)
                    PlayOneShotFx(netClip, pos);
                    PlayOneShotFx("fx-capture", pos);

                    Vector2 seatPos = _seatRigs[seatIdx].GetTurretStagePosition(_stageRect);

                    // Special Function Fish triggers (Chain Lightning / Shockwave Bomb / Golden Lucky)
                    if (cap.TriggeredSpecial == FishSpecialTag.FishSpecialChainLightning)
                    {
                        _audio?.PlayChainLightning();
                        PlayOneShotFx("fx-thunder", pos);
                        SpawnPopup(pos + new Vector2(0f, 82f), "【紫电连锁·一网打尽】", new Color(0.62f, 0.92f, 1f), 32);
                        SweepChainedFishes(pos, seatPos, cap.ChainFishIds, true);
                    }
                    else if (cap.TriggeredSpecial == FishSpecialTag.FishSpecialShockwaveBomb)
                    {
                        _audio?.PlayShockwave();
                        _shakeTimer = 0.35f;
                        PlayOneShotFx("fx-surge", pos);
                        SpawnPopup(pos + new Vector2(0f, 82f), "【灵爆震海·全屏清场】", new Color(1f, 0.68f, 0.35f), 32);
                        SweepChainedFishes(pos, seatPos, cap.ChainFishIds, false);
                    }
                    else if (cap.TriggeredSpecial == FishSpecialTag.FishSpecialGoldenLucky)
                    {
                        _audio?.PlayJackpot();
                        BuyuJackpotOverlay.Show(_popupLayer, _catalog, "招财金鱼·双倍爆金", cap.RewardCoins, 2.2f);
                    }
                    else if (cap.TriggeredSpecial == FishSpecialTag.FishSpecialSwordCrate)
                    {
                        _audio?.PlayJackpot();
                        SpawnPopup(pos + new Vector2(0f, 82f), "【剑匣开启·贯海仙剑就绪】", BuyuUiToolkit.WarmGold, 32);
                    }

                    // Item 13: Animated spinning flying coins arcing to winning seat!
                    int coinBurst = cap.IsBoss ? 10 : (cap.RewardCoins >= shooterBet * 15 ? 6 : 3);
                    SpawnFlyingCoins(pos, seatPos, coinBurst);

                    if (cap.TriggeredSpecial == FishSpecialTag.FishSpecialNone)
                    {
                        if (!cap.IsBoss && cap.RewardCoins >= shooterBet * 20)
                        {
                            _audio?.PlayJackpot();
                            BuyuJackpotOverlay.Show(_popupLayer, _catalog, "仙海爆金", cap.RewardCoins, 2.0f);
                        }
                        else
                        {
                            if (cap.PlayerId == devPlayerId) _audio?.PlayCoin();
                            string extra = (cap.DropShards > 0 ? $" +{cap.DropShards}碎片" : "") + (cap.BountyClaimed ? " 【悬赏】" : "");
                            SpawnPopup(pos + new Vector2(0f, 36f), $"+{cap.RewardCoins:N0}{extra}", BuyuUiToolkit.WarmGold, 28);
                        }
                    }
                    fish.PlayCapture(() => { if (fish != null) Destroy(fish.gameObject); });
                }
                else
                {
                    fish.TriggerHitFlash();
                    PlayOneShotFx(netClip, pos);
                }
            }
        }

        private void SweepChainedFishes(Vector2 originStage, Vector2 seatStage, Google.Protobuf.Collections.RepeatedField<ulong> chainIds, bool drawLightning)
        {
            if (chainIds == null) return;
            foreach (ulong cid in chainIds)
            {
                if (!_fishes.TryGetValue(cid, out var victim)) continue;
                _fishes.Remove(cid);
                Vector2 vPos = victim.GetBodyCenterStagePosition();
                if (drawLightning)
                {
                    SpawnLightningBeam(originStage, vPos);
                    PlayOneShotFx("fx-thunder", vPos);
                }
                else
                {
                    PlayOneShotFx("fx-capture", vPos);
                }
                SpawnFlyingCoins(vPos, seatStage, 3);
                victim.PlayCapture(() => { if (victim != null) Destroy(victim.gameObject); });
            }
        }

        private void SpawnLightningBeam(Vector2 fromStage, Vector2 toStage)
        {
            // Multiplayer-v2 Item 5: Seamless horizontal purple chain lightning beam segments
            BuyuChainLightningBeam.Spawn(_fxLayer, _catalog, fromStage, toStage);
        }

        private void SpawnFlyingCoins(Vector2 fromStage, Vector2 toStage, int count)
        {
            if (!_catalog.TryGetClip(BuyuArtCatalog.ClipCoinFlight, out var coinClip)) return;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("FX_FlyingCoin", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_fxLayer, false);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                Vector2 scatter = new Vector2(UnityEngine.Random.Range(-54f, 54f), UnityEngine.Random.Range(-42f, 42f));
                rt.anchoredPosition = fromStage + scatter;

                var player = go.AddComponent<BuyuClipPlayer>();
                player.Target = img;
                player.SetClip(coinClip, autoPlay: true);
                player.SetFrame(i % coinClip.frames.Length);

                Vector2 mid = (fromStage + toStage) * 0.5f + new Vector2(UnityEngine.Random.Range(-110f, 110f), 90f);
                _flyingCoins.Add(new FlyingCoin
                {
                    Go = go, Rect = rt, Start = fromStage + scatter, Ctrl = mid, End = toStage,
                    Elapsed = -i * 0.045f, Duration = 0.68f,
                });
            }
        }

        private void HandleSkillBroadcast(FishingSkillBroadcast sk)
        {
            if (sk.PlayerId == devPlayerId)
            {
                _localCoins = sk.RemainingCoins;
                RefreshCannonHud();
                if (sk.UsedBagItem)
                    SetStatus("已自动消耗背包仙符释放技能（免扣灵币）！");
            }
            if (sk.FrozenUntilMs > _frozenUntilMs) _frozenUntilMs = sk.FrozenUntilMs;
            if (sk.GuardUntilMs > 0 && sk.SeatIndex < 4)
                _seatRigs[sk.SeatIndex].SetGuardUntil(sk.GuardUntilMs);

            Vector2 pos = new Vector2(sk.TargetX, sk.TargetY);
            switch (sk.Skill)
            {
                case FishingSkillType.SkillIce:     _audio?.PlayFreeze(); PlayOneShotFx("fx-ice", Vector2.zero); break;
                case FishingSkillType.SkillThunder: _audio?.PlayChainLightning(); PlayOneShotFx("fx-thunder", pos); break;
                case FishingSkillType.SkillGather:  _audio?.PlayCoin(); PlayOneShotFx("fx-gather", pos); break;
                case FishingSkillType.SkillTrack:   _audio?.PlayUiClick(); ApplyTrackLock(sk.TargetFishId); break;
                case FishingSkillType.SkillGuard:
                    _audio?.PlayGuardCounter();
                    if (sk.SeatIndex < 4)
                        PlayOneShotFx("fx-guard", _seatRigs[sk.SeatIndex].GetTurretStagePosition(_stageRect));
                    break;
                case FishingSkillType.SkillSurge:   _audio?.PlayShockwave(); PlayOneShotFx("fx-surge", pos); break;
            }
            foreach (var c in sk.Captures) HandleCaptureBroadcast(c);
        }

        private void Update()
        {
            if (!_ready || !_inTable) return;

            ulong nowMs = NowServerMs;
            float dt = Time.unscaledDeltaTime;

            if (_shakeTimer > 0f && _stageRect != null)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                float mag = _shakeTimer > 0f ? 12f * (_shakeTimer / 0.45f) : 0f;
                _stageRect.anchoredPosition = mag > 0f
                    ? new Vector2(UnityEngine.Random.Range(-mag, mag), UnityEngine.Random.Range(-mag, mag))
                    : Vector2.zero;
            }

            if (_freezeOverlay != null) _freezeOverlay.gameObject.SetActive(_frozenUntilMs > nowMs);

            bool fever = _localFeverUntilMs > nowMs;
            if (_feverBar != null)
            {
                float ratio = fever ? 1f : Mathf.Clamp01(_localSpiritEnergy / 100f);
                string txt = fever ? $"仙炮狂暴！{(_localFeverUntilMs - nowMs) / 1000.0:0.0}s" : $"仙气 {_localSpiritEnergy}/100";
                _feverBar.SetProgress(ratio, txt, fever);
            }

            for (int i = 0; i < 4; i++) _seatRigs[i].TickVisual(nowMs);
            _fishingRaceBar?.TickCountdown(nowMs);
            _tournamentHudBar?.TickCountdown(nowMs);

            var expired = new List<ulong>();
            foreach (var kv in _fishes)
            {
                kv.Value.TickMotion(nowMs, _frozenUntilMs, dt);
                if (kv.Value.Expired) expired.Add(kv.Key);
            }
            foreach (var id in expired)
            {
                if (_fishes.TryGetValue(id, out var f)) { _fishes.Remove(id); Destroy(f.gameObject); }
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

            HandleAimAndFireInput(dt, fever);
            TickBullets(dt);
            TickSwords(dt);
            TickFlyingCoins(dt);
            TickPopups(dt);
        }

        private void ApplyFactionBond(FactionBondInfo bond, bool newlyActivated)
        {
            _factionBondBadge?.ApplyBond(bond);
            if (newlyActivated && bond != null && bond.BondType != FactionBondType.FactionBondNone)
            {
                _audio?.PlayJackpot();
                BuyuFactionBondBadge.ShowActivationBanner(_popupLayer, _catalog, bond);
                SetStatus($"三界阵营羁绊【{bond.Title}】({bond.MemberCount}人) 已激活：{bond.BonusDesc}");
            }
        }

        private void FireGuanhaiSword()
        {
            if (!_localSwordReady) return;
            var rig = _seatRigs[_localSeatIndex];
            float aimDeg = rig.IsTopSeat ? 270f : 90f;
            if (_offlineMode)
            {
                _localSwordReady = false;
                rig.SetSwordReady(false);
                if (_fireSwordBtnGo != null) _fireSwordBtnGo.SetActive(false);
                _audio?.PlayShockwave();
                SpawnSwordVisual(++_offlineNextId, _localSeatIndex, true, aimDeg, 5.0f);
                return;
            }
            if (_session.FishingLink.State == FishingLinkState.Verified)
            {
                var req = new FishingFireSwordRequest { AimAngleDeg = aimDeg };
                _session.FishingLink.SendRoomMessage(FishingFireSwordRequest.Descriptor.FullName, req.ToByteArray());
            }
        }

        private void SpawnSwordVisual(ulong swordId, uint seatIndex, bool isLocal, float aimAngleDeg, float durationSec)
        {
            uint clampedSeat = Math.Min(3u, seatIndex);
            var rig = _seatRigs[clampedSeat];
            var asset = _catalog.GetAsset(BuyuArtCatalog.ProjectileGuanhaiSword);
            var img = CreateImage(_bulletLayer, $"GuanhaiSword_{swordId}");
            img.sprite = BuyuArtLoader.LoadSprite(asset);
            img.rectTransform.pivot = new Vector2(asset.pivotX, 1f - asset.pivotY);
            img.rectTransform.sizeDelta = new Vector2(asset.displayWidth, asset.displayHeight);

            Vector2 muzzlePos = rig.GetMuzzleStagePosition(_stageRect);
            img.rectTransform.anchoredPosition = muzzlePos;
            float rad = aimAngleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, aimAngleDeg - 90f);

            _swords.Add(new ActiveSword
            {
                SwordId = swordId,
                SeatIndex = clampedSeat,
                IsLocal = isLocal,
                Position = muzzlePos,
                Velocity = dir * 1280f,
                Image = img,
                LifeRemaining = Mathf.Max(1.0f, durationSec),
            });
        }

        private void TickSwords(float dt)
        {
            if (_swords.Count == 0) return;
            float halfW = _stageRect.rect.width * 0.5f - 28f;
            float halfH = _stageRect.rect.height * 0.5f - 28f;

            for (int i = _swords.Count - 1; i >= 0; i--)
            {
                var sw = _swords[i];
                sw.LifeRemaining -= dt;
                sw.Position += sw.Velocity * dt;
                if (sw.Position.x < -halfW || sw.Position.x > halfW)
                {
                    sw.Velocity.x = -sw.Velocity.x;
                    sw.Position.x = Mathf.Clamp(sw.Position.x, -halfW, halfW);
                    PlayOneShotFx("fx-hit", sw.Position);
                }
                if (sw.Position.y < -halfH || sw.Position.y > halfH)
                {
                    sw.Velocity.y = -sw.Velocity.y;
                    sw.Position.y = Mathf.Clamp(sw.Position.y, -halfH, halfH);
                    PlayOneShotFx("fx-hit", sw.Position);
                }

                if (sw.Image != null)
                {
                    sw.Image.rectTransform.anchoredPosition = sw.Position;
                    float moveDeg = Mathf.Atan2(sw.Velocity.y, sw.Velocity.x) * Mathf.Rad2Deg;
                    sw.Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, moveDeg - 90f);
                }

                // Mid-flight piercing hits on fishes along the ricochet path
                if (sw.IsLocal && !sw.BurstSent)
                {
                    float nowT = Time.unscaledTime;
                    foreach (var kv in _fishes)
                    {
                        if (!kv.Value.ContainsStagePoint(sw.Position)) continue;
                        if (sw.HitCooldowns.TryGetValue(kv.Key, out float nextAt) && nowT < nextAt) continue;
                        sw.HitCooldowns[kv.Key] = nowT + 0.45f;
                        PlayOneShotFx("fx-hit", kv.Value.GetBodyCenterStagePosition());
                        if (_offlineMode)
                        {
                            ReportBulletHit(new ActiveBullet { BulletId = sw.SwordId, SeatIndex = sw.SeatIndex, IsLocal = true }, kv.Value);
                        }
                        else if (_session.FishingLink.State == FishingLinkState.Verified)
                        {
                            var hit = new FishingHitRequest { BulletId = sw.SwordId, FishId = kv.Key };
                            _session.FishingLink.SendRoomMessage(FishingHitRequest.Descriptor.FullName, hit.ToByteArray());
                        }
                        break;
                    }
                }

                if (sw.LifeRemaining <= 0f)
                {
                    if (sw.IsLocal && !sw.BurstSent)
                    {
                        sw.BurstSent = true;
                        TriggerSwordBurst(sw);
                    }
                    if (sw.LifeRemaining <= -1.2f)
                    {
                        if (sw.Image != null) Destroy(sw.Image.gameObject);
                        _swords.RemoveAt(i);
                    }
                }
            }
        }

        private void TriggerSwordBurst(ActiveSword sw)
        {
            if (_offlineMode)
            {
                var bc = new FishingSwordBurstBroadcast
                {
                    SeatIndex = sw.SeatIndex,
                    PlayerId = devPlayerId,
                    SwordId = sw.SwordId,
                    BurstX = sw.Position.x,
                    BurstY = sw.Position.y,
                };
                int swept = 0;
                long total = 0;
                foreach (var kv in _fishes)
                {
                    if (kv.Value.IsBoss || kv.Value.Capturing) continue;
                    long rw = _localBet * 12L;
                    total += rw;
                    bc.Captures.Add(new FishingCaptureBroadcast
                    {
                        SeatIndex = sw.SeatIndex, PlayerId = devPlayerId, FishId = kv.Key,
                        Captured = true, RewardCoins = rw, PlayerCoins = _localCoins + total,
                    });
                    if (++swept >= 6) break;
                }
                _localCoins += total;
                bc.TotalRewardCoins = total;
                bc.PlayerCoins = _localCoins;
                HandleSwordBurstBroadcast(bc);
                return;
            }
            if (_session.FishingLink.State == FishingLinkState.Verified)
            {
                var req = new FishingSwordBurstRequest { SwordId = sw.SwordId, BurstX = sw.Position.x, BurstY = sw.Position.y };
                _session.FishingLink.SendRoomMessage(FishingSwordBurstRequest.Descriptor.FullName, req.ToByteArray());
            }
        }

        private void HandleSwordBurstBroadcast(FishingSwordBurstBroadcast burst)
        {
            for (int i = _swords.Count - 1; i >= 0; i--)
            {
                if (_swords[i].SwordId == burst.SwordId)
                {
                    if (_swords[i].Image != null) Destroy(_swords[i].Image.gameObject);
                    _swords.RemoveAt(i);
                }
            }

            Vector2 pos = new Vector2(burst.BurstX, burst.BurstY);
            _shakeTimer = 0.5f;
            _audio?.PlayShockwave();
            _audio?.PlayJackpot();
            // Multiplayer-v3 Item 2b: Dedicated 8-frame 460ms fx-guanhai-xianjian-burst explosion!
            PlayOneShotFx(BuyuArtCatalog.ClipGuanhaiSwordBurst, pos);

            if (burst.PlayerId == devPlayerId)
            {
                _localCoins = burst.PlayerCoins;
                RefreshCannonHud();
            }

            uint seatIdx = Math.Min(3u, burst.SeatIndex);
            Vector2 seatPos = _seatRigs[seatIdx].GetTurretStagePosition(_stageRect);
            foreach (var cap in burst.Captures)
            {
                if (_fishes.TryGetValue(cap.FishId, out var f))
                {
                    if (cap.Captured)
                    {
                        _fishes.Remove(cap.FishId);
                        SpawnFlyingCoins(f.GetBodyCenterStagePosition(), seatPos, 4);
                        f.PlayCapture(() => { if (f != null) Destroy(f.gameObject); });
                    }
                    else if (cap.IsBoss)
                    {
                        f.UpdateBossHp(cap.FishCurHp, cap.FishMaxHp);
                        f.TriggerHitFlash();
                    }
                }
            }

            if (burst.TotalRewardCoins > 0)
                BuyuJackpotOverlay.Show(_popupLayer, _catalog, "贯海仙剑 · 终爆清场", burst.TotalRewardCoins, 2.5f);
        }

        private void HandleFortuneWheelBroadcast(FishingFortuneWheelBroadcast wheel)
        {
            _audio?.PlayJackpot();
            if (wheel.WinnerPlayerId == devPlayerId)
            {
                _localCoins = wheel.WinnerCoins;
                if (wheel.FeverUntilMs > _localFeverUntilMs) _localFeverUntilMs = wheel.FeverUntilMs;
                RefreshCannonHud();
            }

            // Multiplayer-v3 Item 3a: 3-layer centered 8-slice Spring Festival Fortune Wheel for all 4 seats!
            BuyuSpringFortuneWheelOverlay.Show(
                _overlayRoot, _catalog,
                wheel.WinnerName, wheel.WinSliceIndex, wheel.PrizeLabel,
                wheel.RewardCoins, wheel.RewardShards,
                onReveal: () => _audio?.PlayCoin());

            // Multiplayer-v3 Item 3b: Spawn clickable floating table Red Packet on sea surface!
            if (wheel.RedPacketId > 0)
            {
                float ttl = wheel.RedPacketExpMs > NowServerMs ? (wheel.RedPacketExpMs - NowServerMs) / 1000f : 18f;
                BuyuTableRedPacketPopup.Show(
                    _popupLayer, _catalog,
                    wheel.RedPacketId, wheel.WinnerName, wheel.RedPacketCoins, ttl,
                    ClaimTableRedPacket);
            }
        }

        private void ClaimTableRedPacket(ulong redPacketId)
        {
            if (_offlineMode)
            {
                _localCoins += _localBet * 12L;
                RefreshCannonHud();
                _audio?.PlayCoin();
                SpawnPopup(Vector2.zero, $"沾得新春喜气 +{_localBet * 12L:N0} 灵币！", BuyuUiToolkit.WarmGold, 28);
                return;
            }
            if (_session.FishingLink.State == FishingLinkState.Verified)
            {
                var req = new FishingRedPacketClaimRequest { RedPacketId = redPacketId };
                _session.FishingLink.SendRoomMessage(FishingRedPacketClaimRequest.Descriptor.FullName, req.ToByteArray());
            }
        }

        private void HandleRedPacketClaimResponse(FishingRedPacketClaimResponse resp)
        {
            if (resp.ClaimerPlayerId == devPlayerId)
            {
                if (resp.Success)
                {
                    _localCoins = resp.PlayerCoins;
                    RefreshCannonHud();
                    _audio?.PlayCoin();
                    SpawnPopup(Vector2.zero, resp.Message, BuyuUiToolkit.WarmGold, 28);
                }
                else
                {
                    SetStatus(resp.Message);
                }
            }
            else if (resp.Success)
            {
                SetStatus($"{resp.ClaimerName} 抢到同桌喜气红包 +{resp.RewardCoins:N0} 灵币！");
            }
        }

        private void HandleRaceBroadcast(FishingRaceBroadcast bc)
        {
            ApplyRaceState(bc.Race, bc.Finished);
        }

        private void ApplyRaceState(FishingRaceState race, bool finished)
        {
            if (race == null || finished || !race.Active)
            {
                _fishingRaceBar?.ApplyRaceState(null, NowServerMs);
                for (int i = 0; i < 4; i++) _seatRigs[i].SetRaceLeader(false);
                if (finished && race != null && race.WinnerPlayerId != 0)
                {
                    _audio?.PlayJackpot();
                    BuyuCelebrationBanner.Show(_popupLayer, _catalog, BuyuArtCatalog.RaceCrown,
                        $"60秒渔王冠军 · {race.WinnerName}",
                        $"独享冠军奖池 +{race.WinnerBonusCoins:N0} 灵币 · +{race.WinnerShards} 灵玉碎片", 3.2f);
                    SetStatus($"同桌渔王竞速赛落幕！{race.WinnerName} 摘得金冠，独享 +{race.WinnerBonusCoins:N0} 灵币 +{race.WinnerShards} 碎片！");
                }
                return;
            }

            _fishingRaceBar?.ApplyRaceState(race, NowServerMs);
            for (int i = 0; i < 4; i++)
            {
                bool isLeader = race.LeaderSeatIndex == i && i < race.Scores.Count && race.Scores[i] > 0;
                _seatRigs[i].SetRaceLeader(isLeader);
            }
        }

        private void TickFlyingCoins(float dt)
        {
            for (int i = _flyingCoins.Count - 1; i >= 0; i--)
            {
                var c = _flyingCoins[i];
                c.Elapsed += dt;
                if (c.Elapsed < 0f) continue;
                float t = Mathf.Clamp01(c.Elapsed / c.Duration);
                if (t >= 1f)
                {
                    if (c.Go != null) Destroy(c.Go);
                    _flyingCoins.RemoveAt(i);
                    continue;
                }
                c.Rect.anchoredPosition = FishingCurveEvaluator.EvaluatePosition(c.Start, c.Ctrl, c.End, t * t * (3f - 2f * t));
            }
        }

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

        private void HandleAimAndFireInput(float dt, bool fever)
        {
            _fireCooldown = Mathf.Max(0f, _fireCooldown - dt);
            var localRig = _seatRigs[_localSeatIndex];
            if (!localRig.IsOccupied) return;

            // Dual Keyboard/Gamepad + Mouse/Touch input (Steam Deck / PC Controller / Future Switch-PS5-Xbox)
            float axisX = Input.GetAxisRaw("Horizontal");
            float axisY = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(axisX) > 0.15f || Mathf.Abs(axisY) > 0.15f)
            {
                _usingGamepadCursor = true;
                float halfW = _stageRect.rect.width * 0.46f;
                float halfH = _stageRect.rect.height * 0.46f;
                _gamepadCursorStage += new Vector2(axisX, axisY) * (760f * dt);
                _gamepadCursorStage.x = Mathf.Clamp(_gamepadCursorStage.x, -halfW, halfW);
                _gamepadCursorStage.y = Mathf.Clamp(_gamepadCursorStage.y, -halfH, halfH);
            }

            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.JoystickButton1))
            {
                if (_localSwordReady) FireGuanhaiSword();
            }
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.JoystickButton2)) TriggerSkill(DomainSkillId.Freeze);
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.JoystickButton3)) TriggerSkill(DomainSkillId.Thunder);
            if (Input.GetKeyDown(KeyCode.Alpha5)) TriggerSkill(DomainSkillId.Guard);
            if (Input.GetKeyDown(KeyCode.LeftBracket) || Input.GetKeyDown(KeyCode.JoystickButton4)) AdjustBet(-1);
            if (Input.GetKeyDown(KeyCode.RightBracket) || Input.GetKeyDown(KeyCode.JoystickButton5)) AdjustBet(1);
            if (Input.GetKeyDown(KeyCode.C)) CycleCannon();

            TryGetPrimaryPointer(out Vector2 screenPos, out bool pointerHeld, out bool overUi);
            if (pointerHeld || Input.touchCount > 0) _usingGamepadCursor = false;

            Vector2 pointerLocal = _gamepadCursorStage;
            bool hasPointer = _usingGamepadCursor ||
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_stageRect, screenPos, null, out pointerLocal);

            if (hasPointer)
            {
                Vector2 dir = pointerLocal - localRig.GetTurretStagePosition(_stageRect);
                localRig.SetAimAngle(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            }

            bool clickedStage = pointerHeld && !overUi;
            bool gamepadFire = Input.GetKey(KeyCode.JoystickButton0);
            bool wantFire = (clickedStage || _autoFire || Input.GetKey(KeyCode.Space) || gamepadFire) && _fireCooldown <= 0f;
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
            _fireCooldown = fever ? 0.11f : 0.22f;

            if (_offlineMode)
            {
                if (_localCoins < _localBet) return;
                _localCoins -= _localBet;
                RefreshCannonHud();
                localRig.PlayMuzzleFlash(_fxLayer, _stageRect);
                SpawnBulletVisual(++_offlineNextId, _localSeatIndex, _localCannonId, _localBet, true, aimDeg, targetId);
            }
            else if (_session.FishingLink.State == FishingLinkState.Verified)
            {
                var req = new FishingFireRequest { ClientShotSeq = ++_shotSeq, AimAngleDeg = aimDeg, TargetFishId = targetId };
                _session.FishingLink.SendRoomMessage(FishingFireRequest.Descriptor.FullName, req.ToByteArray());
            }
        }

        private void SpawnBulletVisual(ulong bulletId, uint seatIndex, uint cannonId, uint cannonBet, bool isLocal, float aimAngleDeg, ulong targetFishId)
        {
            var rig = _seatRigs[seatIndex];
            // Item 9: Dedicated cannon-exclusive projectile (facing UP 90 deg, headAnchor [0.5, 0.309375])
            string projId = _catalog.GetCannonProjectileId(cannonId);
            var asset = _catalog.GetAsset(projId);
            var img = CreateImage(_bulletLayer, $"Bullet_{bulletId}");
            img.sprite = BuyuArtLoader.LoadSprite(asset);
            img.rectTransform.pivot = new Vector2(asset.pivotX, 1f - asset.pivotY);
            img.rectTransform.sizeDelta = new Vector2(asset.displayWidth, asset.displayHeight);

            Vector2 muzzlePos = rig.GetMuzzleStagePosition(_stageRect);
            img.rectTransform.anchoredPosition = muzzlePos;

            float rad = aimAngleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, aimAngleDeg - 90f);

            _bullets.Add(new ActiveBullet
            {
                BulletId = bulletId, SeatIndex = seatIndex, CannonId = cannonId, CannonBet = cannonBet,
                IsLocal = isLocal, TargetFishId = targetFishId, Position = muzzlePos,
                Velocity = dir * 1080f, Image = img, LifeRemaining = 4.0f,
            });
        }

        private void TickBullets(float dt)
        {
            float halfW = _stageRect.rect.width * 0.5f;
            float halfH = _stageRect.rect.height * 0.5f;

            for (int i = _bullets.Count - 1; i >= 0; i--)
            {
                var b = _bullets[i];
                b.LifeRemaining -= dt;
                if (b.LifeRemaining <= 0f) { Destroy(b.Image.gameObject); _bullets.RemoveAt(i); continue; }

                if (b.TargetFishId != 0 && _fishes.TryGetValue(b.TargetFishId, out var locked) && !locked.Capturing)
                {
                    Vector2 toTarget = locked.GetBodyCenterStagePosition() - b.Position;
                    if (toTarget.sqrMagnitude > 1f) b.Velocity = toTarget.normalized * 1080f;
                }

                b.Position += b.Velocity * dt;
                if (b.Position.x < -halfW || b.Position.x > halfW) { b.Velocity.x = -b.Velocity.x; b.Position.x = Mathf.Clamp(b.Position.x, -halfW, halfW); }
                if (b.Position.y < -halfH || b.Position.y > halfH) { b.Velocity.y = -b.Velocity.y; b.Position.y = Mathf.Clamp(b.Position.y, -halfH, halfH); }

                b.Image.rectTransform.anchoredPosition = b.Position;
                float moveDeg = Mathf.Atan2(b.Velocity.y, b.Velocity.x) * Mathf.Rad2Deg;
                b.Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, moveDeg - 90f);

                BuyuFishView hitFish = null;
                foreach (var kv in _fishes) { if (kv.Value.ContainsStagePoint(b.Position)) { hitFish = kv.Value; break; } }
                if (hitFish != null)
                {
                    if (b.IsLocal) ReportBulletHit(b, hitFish);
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
                var bc = new FishingCaptureBroadcast
                {
                    SeatIndex = _localSeatIndex, PlayerId = devPlayerId, BulletId = b.BulletId,
                    FishId = fish.FishId, Captured = captured, IsBoss = fish.IsBoss,
                };
                if (captured && fish.SpecialTag != FishSpecialTag.FishSpecialNone)
                {
                    bc.TriggeredSpecial = fish.SpecialTag;
                    if (fish.SpecialTag == FishSpecialTag.FishSpecialGoldenLucky)
                        reward *= 2;
                    else if (fish.SpecialTag == FishSpecialTag.FishSpecialSwordCrate)
                    {
                        _localSwordReady = true;
                        _seatRigs[_localSeatIndex].SetSwordReady(true);
                        if (_fireSwordBtnGo != null) _fireSwordBtnGo.SetActive(true);
                    }
                    else
                    {
                        int maxSweep = fish.SpecialTag == FishSpecialTag.FishSpecialShockwaveBomb ? 4 : 3;
                        foreach (var kv in _fishes)
                        {
                            if (kv.Key == fish.FishId || kv.Value.IsBoss || kv.Value.Capturing) continue;
                            bc.ChainFishIds.Add(kv.Key);
                            reward += _localBet * 6L;
                            if (bc.ChainFishIds.Count >= maxSweep) break;
                        }
                    }
                }
                _localCoins += reward;
                uint nextEnergy = _localSpiritEnergy + (captured ? 25u : 0u);
                ulong nextFever = _localFeverUntilMs;
                if (nextEnergy >= 100u) { nextEnergy = 0; nextFever = NowServerMs + 8000UL; }
                bc.RewardCoins = reward;
                bc.PlayerCoins = _localCoins;
                bc.SpiritEnergy = nextEnergy;
                bc.FeverUntilMs = nextFever;

                HandleCaptureBroadcast(bc);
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
            _localBet = (uint)Math.Clamp(_localBet + delta * step, spec.MinBet, spec.MaxBet);
            SendCannonSwitch();
        }

        private void SendCannonSwitch()
        {
            RefreshCannonHud();
            if (_offlineMode)
            {
                _seatRigs[_localSeatIndex].ApplySeatState(devPlayerId, devDisplayName, devPortraitIndex, _localCannonId, _localBet, _localCoins, 90f, true, true, 0);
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
            if (_skillCooldownEnd.TryGetValue(skill, out float until) && Time.unscaledTime < until) return;
            _skillCooldownEnd[skill] = Time.unscaledTime + 2.0f;

            ulong targetId = 0;
            foreach (var kv in _fishes) { if (!kv.Value.Capturing) { targetId = kv.Key; break; } }

            var protoSkill = (FishingSkillType)(int)skill;
            if (_offlineMode)
            {
                HandleSkillBroadcast(new FishingSkillBroadcast
                {
                    SeatIndex = _localSeatIndex, PlayerId = devPlayerId, Skill = protoSkill, TargetFishId = targetId,
                    FrozenUntilMs = skill == DomainSkillId.Freeze ? NowServerMs + 5000UL : _frozenUntilMs,
                    GuardUntilMs = skill == DomainSkillId.Guard ? NowServerMs + 10000UL : 0UL,
                    RemainingCoins = _localCoins,
                });
                return;
            }
            if (_session.FishingLink.State == FishingLinkState.Verified)
            {
                var req = new FishingCastSkillRequest { Skill = protoSkill, TargetX = 0f, TargetY = 0f, TargetFishId = targetId };
                _session.FishingLink.SendRoomMessage(FishingCastSkillRequest.Descriptor.FullName, req.ToByteArray());
            }
        }

        private void ApplyTrackLock(ulong fishId)
        {
            if (_lockedFishId != 0 && _fishes.TryGetValue(_lockedFishId, out var prev)) prev.SetLocked(false);
            _lockedFishId = fishId;
            if (fishId != 0 && _fishes.TryGetValue(fishId, out var next)) next.SetLocked(true);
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
                FishSpecialTag tag = FishSpecialTag.FishSpecialNone;
                if (sp < 34)
                {
                    float roll = UnityEngine.Random.value;
                    if (roll < 0.08f) tag = FishSpecialTag.FishSpecialChainLightning;
                    else if (roll < 0.14f) tag = FishSpecialTag.FishSpecialShockwaveBomb;
                    else if (roll < 0.22f) tag = FishSpecialTag.FishSpecialGoldenLucky;
                    else if (roll < 0.28f) tag = FishSpecialTag.FishSpecialSwordCrate;
                }
                SpawnFishFromProto(new FishEntityInfo
                {
                    FishId = ++_offlineNextId, SpeciesIndex = sp, ActorId = _catalog.ResolveFishActorId(sp, null),
                    SpawnTimeMs = nowMs, DurationMs = (uint)UnityEngine.Random.Range(12000, 20000),
                    Multiplier = 5, IsBoss = sp >= 34, MaxHp = sp >= 34 ? 1200u : 1u, CurHp = sp >= 34 ? 1200u : 1u,
                    StartX = left ? -1050f : 1050f, StartY = UnityEngine.Random.Range(-260f, 260f),
                    CtrlX = UnityEngine.Random.Range(-220f, 220f), CtrlY = UnityEngine.Random.Range(-280f, 280f),
                    EndX = left ? 1050f : -1050f, EndY = UnityEngine.Random.Range(-260f, 260f),
                    SpecialTag = tag,
                });
            }
        }

        private void RefreshCannonHud()
        {
            if (_catalog == null) return;
            var cannon = _catalog.GetCannonByIndex(_localCannonId);
            if (_cannonNameLabel != null) _cannonNameLabel.text = cannon.name;
            if (_betValueLabel != null) _betValueLabel.text = $"{_localBet} 倍";
            if (_localCoinHudLabel != null) _localCoinHudLabel.text = $"灵币：{_localCoins:N0}";
        }

        private void SpawnPopup(Vector2 pos, string text, Color color, int fontSize)
        {
            var lbl = CreateLabel(_popupLayer, "Popup", text, fontSize, pos, new Vector2(640f, 54f));
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = color;
            _popups.Add(new FloatingPopup { Label = lbl, Remaining = 1.4f });
        }

        private void TickPopups(float dt)
        {
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                var p = _popups[i];
                p.Remaining -= dt;
                if (p.Remaining <= 0f) { if (p.Label != null) Destroy(p.Label.gameObject); _popups.RemoveAt(i); continue; }
                p.Label.rectTransform.anchoredPosition += new Vector2(0f, 58f * dt);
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
            foreach (var sw in _swords) if (sw.Image != null) Destroy(sw.Image.gameObject);
            _swords.Clear();
            foreach (var c in _flyingCoins) if (c.Go != null) Destroy(c.Go);
            _flyingCoins.Clear();
            foreach (var p in _popups) if (p.Label != null) Destroy(p.Label.gameObject);
            _popups.Clear();
            _lockedFishId = 0;
            _frozenUntilMs = 0;
            _localSwordReady = false;
            if (_fireSwordBtnGo != null) _fireSwordBtnGo.SetActive(false);
            _factionBondBadge?.ApplyBond(null);
            _fishingRaceBar?.ApplyRaceState(null, 0);
            for (int i = 0; i < 4; i++)
            {
                if (_seatRigs[i] != null)
                {
                    _seatRigs[i].SetRaceLeader(false);
                    _seatRigs[i].SetSwordReady(false);
                }
            }
        }

        private void SetStatus(string msg)
        {
            if (_lobbyStatusLabel != null) _lobbyStatusLabel.text = msg;
            if (_tableStatusLabel != null) _tableStatusLabel.text = msg;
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
