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
            public BuyuClipPlayer Player;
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
        private GameplayRotationCatalogDto _rotationCatalog = BuyuMetaApiClient.CreateOfflineRotationCatalog();

        private CanvasScaler _rootCanvasScaler;
        private RectTransform _canvasRoot;
        private RectTransform _overlayRoot;
        private GameObject _startRoot;
        private GameObject _loadingRoot;
        private Image _loadingFill;
        private Text _loadingLabel;
        private GameObject _lobbyRoot;
        private GameObject _tableRoot;

        private RectTransform _stageRect;
        private RectTransform _worldShakeRoot;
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
        private BuyuRotationHudBar _rotationHudBar;
        private BuyuCloneVoteModal _cloneVoteModal;
        private FishingRotationState _activeRotationState;
        private ulong _cloneVotePromptedRoomId;
        private ulong _cloneVotedRoomId;
        private bool _inPrivateRoom;
        private GameObject _fireSwordBtnGo;
        private GameObject _quickGuardBtnGo;
        private float _quickGuardTimer;
        private ulong _localGuardUntilMs;
        private uint _localParryStreakStacks;
        private GameObject _onboardRibbonGo;
        private Text _onboardRibbonLabel;
        private bool _onboardShotDone;
        private bool _onboardSkillDone;
        private bool _onboardCatchDone;
        private GameObject _bossShareBtnGo;
        private float _bossShareBtnTimer;
        private string _lastBossShareTitle;
        private FishingBossSettleBroadcast _lastBossShareData;
        private ulong _bossExposedUntilMs;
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
        private GameObject _tableStatusPillGo;
        private Text _tableSeaTitleLabel;
        private Image _tablePortraitFrameImg;
        private Image _tablePortraitImg;
        private Text _tablePlayerNameLabel;
        private Text _tableHeroSubtitleLabel;
        private Image _tableTopProgressFill;
        private Text _tableJadeHudLabel;
        private Image _autoFireSlotBg;
        private Text _roomBadgeLabel;
        private Text _localCoinHudLabel;
        private float _shakeTrauma;
        private Text _cannonNameLabel;
        private Text _betValueLabel;

        private readonly BuyuCannonRig[] _seatRigs = new BuyuCannonRig[4];
        private readonly Dictionary<ulong, BuyuFishView> _fishes = new();
        private readonly List<ActiveBullet> _bullets = new();
        private readonly List<ActiveSword> _swords = new();
        private readonly List<FlyingCoin> _flyingCoins = new();
        private readonly List<FloatingPopup> _popups = new();
        private readonly List<ulong> _expiredFishScratch = new();
        private readonly HashSet<ulong> _snapshotFishIds = new();
        private readonly Stack<Image> _bulletPool = new();
        private readonly Stack<FlyingCoin> _coinPool = new();
        private readonly Stack<BuyuClipPlayer> _fxPool = new();
        private readonly Stack<Text> _popupPool = new();
        private const int MaxBulletPoolSize = 48;
        private const int MaxCoinPoolSize = 64;
        private const int MaxFxPoolSize = 24;
        private const int MaxPopupPoolSize = 24;
        private readonly Dictionary<DomainSkillId, float> _skillCooldownEnd = new();
        private bool _lastFeverActive;
        private uint _lastFeverEnergy = uint.MaxValue;
        private int _lastFeverTenths = -1;
        private float _heartbeatTimer;
        private uint _heartbeatSeq;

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
                        BuyuSessionAuth.UseEphemeralSession();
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
#else
            try
            {
                string url = Application.absoluteURL;
                int q = string.IsNullOrEmpty(url) ? -1 : url.IndexOf('?');
                if (q >= 0 && q + 1 < url.Length)
                {
                    string query = url.Substring(q + 1);
                    int hash = query.IndexOf('#');
                    if (hash >= 0) query = query.Substring(0, hash);
                    foreach (string part in query.Split('&'))
                    {
                        int eq = part.IndexOf('=');
                        string key = (eq >= 0 ? part.Substring(0, eq) : part).Trim().ToLowerInvariant();
                        string val = eq >= 0 ? Uri.UnescapeDataString(part.Substring(eq + 1).Replace('+', ' ')).Trim() : string.Empty;
                        if (key == "mute" && (string.IsNullOrEmpty(val) || val == "1" || string.Equals(val, "true", StringComparison.OrdinalIgnoreCase)))
                            muteAudio = true;
                        else if (key == "uid" && ulong.TryParse(val, out ulong parsedUid) && parsedUid > 0)
                        {
                            devPlayerId = parsedUid;
                            BuyuSessionAuth.UseEphemeralSession();
                        }
                        else if (key == "name" && !string.IsNullOrWhiteSpace(val))
                            devDisplayName = val;
                        else if (key == "portrait" && uint.TryParse(val, out uint parsedPortrait))
                            devPortraitIndex = parsedPortrait;
                        else if (key == "server" && (val.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || val.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
                            serverHttpBaseUrl = val.TrimEnd('/');
                    }
                }
            }
            catch
            {
                // Ignore malformed WebGL query strings
            }
#endif
            return muteAudio;
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            bool muteAudioFromCli = ApplyCommandLineOverrides();
            if (devPlayerId == 0)
                devPlayerId = BuyuSessionAuth.SavedPlayerId; // server-issued id from the last login
            if (devPlayerId == 0)
                devPlayerId = (ulong)UnityEngine.Random.Range(10000, 99999); // dev servers only; prod login assigns the real id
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
                () => _preferWsOnNative, v => _preferWsOnNative = v, SetStatus)
            {
                GetRotationCatalog = () => _rotationCatalog,
                EnterRotationModeOnline = rotMode => EnterSeaOnline(_currentSea, 0, rotMode),
                CreatePrivateRoomOnline = (sea, allowBots) => EnterSeaOnline(sea, 0, 0, privateRoom: true, allowBots: allowBots),
                ApplyOfflineTableTheme = themeId => ApplySharedRoomTheme(themeId, devDisplayName),
                GetActiveRoomId = () => _activeRoomId,
                TriggerOfflineCelebration = PlayOfflineCelebrationSpectacle,
            };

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
                    if (resp.rotation != null) _rotationCatalog = resp.rotation;
                    ApplyProfileDto(resp.profile);
                }
                TryJoinPendingInviteRoom();
            }, _ => TryJoinPendingInviteRoom()));
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && _ready && !_inTable)
                TryJoinPendingInviteRoom();
        }

        private void TryJoinPendingInviteRoom()
        {
            ulong inviteRoomId = PlatformServiceRegistry.Active.ConsumePendingInviteRoomId();
            if (inviteRoomId == 0) return;
            SetStatus($"检测到好友开黑邀请 · 正在一键直达房间 #{inviteRoomId} ...");
            EnterSeaOnline(DomainSeaZone.ShallowShores, inviteRoomId);
        }

        private void ApplyProfileDto(PlayerProfileDto p)
        {
            if (p == null) return;
            _profile = p;
            if (p.player_id != 0) devPlayerId = p.player_id; // identity comes from the server session, not the local guess
            _localCoins = p.coins;
            _localCannonId = Math.Max(1u, p.equipped_cannon);
            devDisplayName = p.display_name;
            devPortraitIndex = p.portrait_index;
            if (_audio != null)
                _audio.UseFestiveGuzhengSfx = string.Equals(GetActiveCosmeticForSlot("sfx_pack"), "cos_sfx_guzheng_gold", StringComparison.Ordinal);
            RefreshLobbyHud();
            RefreshCannonHud();
        }

        private static List<string> CollectCoreBootArtPaths(ArtDatabase db)
        {
            var list = new List<string>(420);
            if (db.assets != null)
            {
                foreach (var a in db.assets)
                {
                    if (a == null || string.IsNullOrEmpty(a.file)) continue;
                    // Defer non-FX fish animation frames until entering a sea so WebGL boots 4x faster
                    if (string.Equals(a.category, "animations", StringComparison.Ordinal) &&
                        !a.file.Contains("/dao-child/") && !a.file.Contains("/fx-"))
                        continue;
                    list.Add(a.file);
                }
            }
            if (db.clips != null)
            {
                foreach (var c in db.clips)
                {
                    if (c?.frames == null || c.frames.Length == 0) continue;
                    if (c.actorId == "dao-child" || c.id.StartsWith("fx-", StringComparison.Ordinal))
                    {
                        foreach (var f in c.frames)
                            if (f != null && !string.IsNullOrEmpty(f.file)) list.Add(f.file);
                    }
                    else if (string.Equals(c.action, "swim", StringComparison.Ordinal))
                    {
                        // Preload only frame 0 of each swim clip for Harbor Encyclopedia thumbnails
                        if (c.frames[0] != null && !string.IsNullOrEmpty(c.frames[0].file))
                            list.Add(c.frames[0].file);
                    }
                }
            }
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
                _session.FishingLink.ConnectReissuedRoom(assignment, verifyReq.ToByteArray());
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
            // Height-locked 1:1 scaling (scale = 1.000 at 1080p and ultrawide); narrow screens (<16:9) guard width cleanly
            scaler.matchWidthOrHeight = Screen.height > 0 && ((float)Screen.width / Screen.height) < (16f / 9f - 0.01f) ? 0f : 1f;
            _rootCanvasScaler = scaler;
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
            logo.preserveAspect = true;
            logo.rectTransform.anchorMin = logo.rectTransform.anchorMax = new Vector2(0.5f, 0.72f);
            logo.rectTransform.sizeDelta = new Vector2(660f, 330f);

            var guideGo = new GameObject("StartDaoChild", typeof(RectTransform), typeof(Image));
            guideGo.transform.SetParent(safeRt, false);
            var guideImg = guideGo.GetComponent<Image>();
            guideImg.raycastTarget = false;
            guideImg.rectTransform.anchorMin = guideImg.rectTransform.anchorMax = new Vector2(0.81f, 0.30f);
            var clipPlayer = guideGo.AddComponent<BuyuClipPlayer>();
            clipPlayer.Target = guideImg;
            clipPlayer.SetClip(_catalog.GetClip("dao-child/celebrate"), autoPlay: true);

            // Matching 01-start.png: Prominent primary CTA + symmetrical secondary Announcement & Settings buttons below
            BuyuUiToolkit.CreateRegisteredButton(safeRt, _catalog, "primary", "开始捕鱼",
                new Vector2(0.5f, 0.31f), Vector2.zero, ShowLobby, 1.05f);

            BuyuUiToolkit.CreateRegisteredButton(safeRt, _catalog, "secondary", "仙港公告",
                new Vector2(0.40f, 0.17f), Vector2.zero, () =>
                    BuyuUiToolkit.ShowRewardPopup(_overlayRoot, _catalog, "仙港公告", "全 5 端多人联机捕鱼现已开放！全套多人美术（6 炮专属弹丸、Boss 共斗怒态、阵型横幅与爆金转环）已全面实装！"), 0.86f);
            BuyuUiToolkit.CreateRegisteredButton(safeRt, _catalog, "secondary", "系统设置",
                new Vector2(0.60f, 0.17f), Vector2.zero, () => _panels.OpenSettingsPanel(false), 0.86f);

            // Bottom dark-jade info ribbon so account & platform info stays readable over bright dock planks
            var footerPill = CreateImage(safeRt, "StartFooterPill");
            footerPill.sprite = _catalog.LoadSprite(BuyuArtCatalog.SeatSelfBadge);
            BuyuUiToolkit.ApplySlicedHeightScale(footerPill, 42f);
            footerPill.color = new Color(1f, 1f, 1f, 0.90f);
            footerPill.rectTransform.anchorMin = footerPill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            footerPill.rectTransform.pivot = new Vector2(0.5f, 0f);
            footerPill.rectTransform.anchoredPosition = new Vector2(0f, 18f);
            footerPill.rectTransform.sizeDelta = new Vector2(960f, 42f);

            var acctTag = BuyuUiToolkit.CreateText(footerPill.rectTransform, "StartAccountBadge", _catalog.PrimaryFont,
                $"当前账号：{devDisplayName} (UID {devPlayerId})   ·   游四海，战龙王，逍遥做渔仙 · {CurrentPlatformLabel}",
                18, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 12);
            BuyuUiToolkit.AddTextShadow(acctTag, 0.80f);
            acctTag.rectTransform.anchorMin = new Vector2(0.06f, 0.10f);
            acctTag.rectTransform.anchorMax = new Vector2(0.94f, 0.90f);
            acctTag.rectTransform.offsetMin = acctTag.rectTransform.offsetMax = Vector2.zero;

            // Top-right anchored utility icons (works across 16:9, 21:9 Free Aspect & mobile!)
            CreateAnchoredIconButton(safeRt, "StartNotice", "icons/mail", new Vector2(1f, 1f), new Vector2(-124f, -52f), new Vector2(58f, 58f), () =>
                BuyuUiToolkit.ShowRewardPopup(_overlayRoot, _catalog, "仙港公告", "全 5 端多人联机捕鱼现已开放！全套多人美术（6 炮专属弹丸、Boss 共斗怒态、阵型横幅与爆金转环）已全面实装！"));
            CreateAnchoredIconButton(safeRt, "StartSettings", "icons/settings", new Vector2(1f, 1f), new Vector2(-52f, -52f), new Vector2(58f, 58f), () => _panels.OpenSettingsPanel(false));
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
            lobbyGarland.rectTransform.sizeDelta = new Vector2(1920f, 190f);

            var logo = CreateImage(lobbySafeRt, "OfficialLogo");
            logo.sprite = _catalog.LoadSprite(_catalog.Database.logoAssetId);
            logo.preserveAspect = true;
            var logoRt = logo.rectTransform;
            logoRt.anchorMin = logoRt.anchorMax = new Vector2(0.5f, 1f);
            logoRt.pivot = new Vector2(0.5f, 1f);
            logoRt.anchoredPosition = new Vector2(0f, -2f);
            logoRt.sizeDelta = new Vector2(310f, 152f);

            // Bottom-left character companion tucked cleanly clear of the 4 centered sea cards
            _lobbyDaoGuideGo = new GameObject("DaoChildGuide", typeof(RectTransform), typeof(Image), typeof(Button));
            _lobbyDaoGuideGo.transform.SetParent(lobbySafeRt, false);
            var guideImg = _lobbyDaoGuideGo.GetComponent<Image>();
            guideImg.rectTransform.anchorMin = guideImg.rectTransform.anchorMax = new Vector2(0.065f, 0.24f);
            guideImg.rectTransform.localScale = Vector3.one * 0.65f;
            var guidePlayer = _lobbyDaoGuideGo.AddComponent<BuyuClipPlayer>();
            guidePlayer.Target = guideImg;
            guidePlayer.SetClip(_catalog.GetClip("dao-child/idle"), autoPlay: true);
            _lobbyDaoGuideGo.GetComponent<Button>().onClick.AddListener(() => _panels.OpenProfilePanel());

            // Multiplayer-v2 Classics Hero standing showcase (关羽 / 鲁智深 / 孙悟空)
            var heroGo = new GameObject("ClassicsHeroShowcase", typeof(RectTransform), typeof(Image), typeof(Button), typeof(BuyuHeroIdleBob));
            heroGo.transform.SetParent(lobbySafeRt, false);
            _lobbyClassicsHeroImg = heroGo.GetComponent<Image>();
            _lobbyClassicsHeroImg.preserveAspect = true;
            _lobbyClassicsHeroImg.rectTransform.anchorMin = _lobbyClassicsHeroImg.rectTransform.anchorMax = new Vector2(0.075f, 0.30f);
            _lobbyClassicsHeroImg.rectTransform.sizeDelta = new Vector2(210f, 210f);
            heroGo.GetComponent<Button>().onClick.AddListener(() => _panels.OpenProfilePanel());
            _lobbyHeroTagLabel = BuyuUiToolkit.CreateText(_lobbyClassicsHeroImg.rectTransform, "HeroTag", _catalog.DisplayFont, "", 15, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 11);
            BuyuUiToolkit.AddTextOutline(_lobbyHeroTagLabel, 0.85f);
            _lobbyHeroTagLabel.rectTransform.anchorMin = _lobbyHeroTagLabel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            _lobbyHeroTagLabel.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            _lobbyHeroTagLabel.rectTransform.sizeDelta = new Vector2(220f, 28f);
            heroGo.SetActive(false);

            // Top-left Profile Capsule (matching 03-lobby.png: 9-sliced cream capsule with DarkInk name + coin icon + InkAmber value)
            var profGo = new GameObject("ProfileCapsule", typeof(RectTransform), typeof(Image), typeof(Button));
            profGo.transform.SetParent(lobbySafeRt, false);
            var profImg = profGo.GetComponent<Image>();
            profImg.sprite = _catalog.LoadSprite("ui/hud/resource-capsule");
            BuyuUiToolkit.ApplySlicedHeightScale(profImg, 84f);
            var profRt = profImg.rectTransform;
            profRt.anchorMin = profRt.anchorMax = new Vector2(0f, 1f);
            profRt.pivot = new Vector2(0f, 1f);
            profRt.anchoredPosition = new Vector2(24f, -16f);
            profRt.sizeDelta = new Vector2(368f, 84f);
            profGo.GetComponent<Button>().onClick.AddListener(() => _panels.OpenProfilePanel());

            _lobbyPortraitFrameImg = CreateImage(profRt, "PlayerPortraitFrame");
            _lobbyPortraitFrameImg.sprite = _catalog.LoadSprite("ui/panels/portrait-frame");
            _lobbyPortraitFrameImg.preserveAspect = true;
            _lobbyPortraitFrameImg.rectTransform.anchorMin = _lobbyPortraitFrameImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _lobbyPortraitFrameImg.rectTransform.anchoredPosition = new Vector2(46f, 0f);
            _lobbyPortraitFrameImg.rectTransform.sizeDelta = new Vector2(68f, 68f);

            _lobbyPortraitImg = CreateImage(_lobbyPortraitFrameImg.rectTransform, "PlayerPortrait");
            _lobbyPortraitImg.preserveAspect = true;
            _lobbyPortraitImg.rectTransform.anchorMin = _lobbyPortraitImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _lobbyPortraitImg.rectTransform.anchoredPosition = Vector2.zero;
            _lobbyPortraitImg.rectTransform.sizeDelta = new Vector2(54f, 54f);

            _lobbyNameLabel = BuyuUiToolkit.CreateText(profRt, "PlayerName", _catalog.DisplayFont, "", 19, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
            _lobbyNameLabel.rectTransform.anchorMin = _lobbyNameLabel.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _lobbyNameLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            _lobbyNameLabel.rectTransform.anchoredPosition = new Vector2(88f, 16f);
            _lobbyNameLabel.rectTransform.sizeDelta = new Vector2(236f, 28f);

            var lobbyCoinIc = CreateImage(profRt, "CoinMiniIcon");
            lobbyCoinIc.sprite = _catalog.LoadSprite("icons/coin");
            lobbyCoinIc.preserveAspect = true;
            lobbyCoinIc.rectTransform.anchorMin = lobbyCoinIc.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            lobbyCoinIc.rectTransform.anchoredPosition = new Vector2(98f, -15f);
            lobbyCoinIc.rectTransform.sizeDelta = new Vector2(24f, 24f);

            _lobbyCoinsLabel = BuyuUiToolkit.CreateText(profRt, "LobbyCoins", _catalog.PrimaryFont, "", 19, BuyuUiToolkit.InkAmber, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
            _lobbyCoinsLabel.rectTransform.anchorMin = _lobbyCoinsLabel.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _lobbyCoinsLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            _lobbyCoinsLabel.rectTransform.anchoredPosition = new Vector2(116f, -15f);
            _lobbyCoinsLabel.rectTransform.sizeDelta = new Vector2(210f, 28f);

            // Top-right Resource Capsules + Mail & Settings buttons (anchored to top-right so always visible on any aspect ratio!)
            _lobbyJadeLabel = CreateTopRightResourcePill(lobbySafeRt, "icons/jade", "灵玉", new Vector2(-384f, -24f), 204f, () => _panels.OpenShopPanel("supplies"));
            _lobbyShardsLabel = CreateTopRightResourcePill(lobbySafeRt, "icons/jade-shard", "碎片", new Vector2(-172f, -24f), 204f, () => _panels.OpenBagPanel());
            CreateAnchoredIconButton(lobbySafeRt, "LobbyTopMail", "icons/mail", new Vector2(1f, 1f), new Vector2(-120f, -52f), new Vector2(54f, 54f), () => _panels.OpenMailPanel());
            CreateAnchoredIconButton(lobbySafeRt, "LobbyTopSettings", "icons/settings", new Vector2(1f, 1f), new Vector2(-52f, -52f), new Vector2(54f, 54f), () => _panels.OpenSettingsPanel(false));

            // 4 Symmetrical 1:1 Transparent-Portal Sea Zone Cards (lobby-sea-card-shell 332x464, scale = 1.000)
            var seas = _catalog.PlayableSeas;
            var cardLayout = BuyuTableHudV2Layout.Load().lobbySeaCardShell;
            float[] cardAnchorsX = { 0.220f, 0.407f, 0.593f, 0.780f };
            for (int i = 0; i < seas.Count; i++)
            {
                var spec = seas[i];
                var cardRootGo = new GameObject($"SeaCard_{spec.Zone}", typeof(RectTransform));
                cardRootGo.transform.SetParent(lobbySafeRt, false);
                var cardRt = cardRootGo.GetComponent<RectTransform>();
                cardRt.anchorMin = cardRt.anchorMax = new Vector2(cardAnchorsX[i % cardAnchorsX.Length], 0.565f);
                cardRt.sizeDelta = new Vector2(cardLayout.size[0], cardLayout.size[1]);

                // 1) Masked aspect-preserving sea scene BEHIND the transparent portal hole (zero squashing!)
                var portalMaskGo = new GameObject("SeaPortalMask", typeof(RectTransform), typeof(RectMask2D));
                portalMaskGo.transform.SetParent(cardRt, false);
                var portalMaskRt = portalMaskGo.GetComponent<RectTransform>();
                BuyuUiToolkit.PlaceTopLeftRect(portalMaskRt, cardLayout.portalRect);

                var thumb = CreateImage(portalMaskRt, "SeaThumbnail");
                thumb.sprite = _catalog.LoadSprite(spec.SceneAssetId);
                thumb.preserveAspect = true;
                float portalH = cardLayout.portalRect[3];
                thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                thumb.rectTransform.anchoredPosition = Vector2.zero;
                thumb.rectTransform.sizeDelta = new Vector2(portalH * (16f / 9f), portalH);

                // 2) 1:1 Sculpted Daoist Q-style Sea Card Shell OVER the portal edge
                var shell = CreateImage(cardRt, "CardShellFrame");
                shell.sprite = _catalog.LoadSprite(BuyuArtCatalog.LobbySeaCardShell);
                shell.type = Image.Type.Simple;
                StretchFull(shell.rectTransform);

                // 3) Calligraphic Daoist Sea Title centered inside the top dark-jade crest
                var title = BuyuUiToolkit.CreateText(cardRt, "Title", _catalog.DisplayFont, spec.Title, 25, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 16);
                BuyuUiToolkit.PlaceTopLeftRect(title.rectTransform, cardLayout.titlePlaqueRect);
                BuyuUiToolkit.AddTextShadow(title, 0.88f);

                // 4) High-contrast subtitle + "联机入桌" CTA inside the cream footer apron
                var sub = BuyuUiToolkit.CreateText(cardRt, "Sub", _catalog.PrimaryFont, spec.Subtitle, 16, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 11);
                BuyuUiToolkit.PlaceTopLeftRect(sub.rectTransform, cardLayout.subtitleRect);

                var cta = BuyuUiToolkit.CreateRegisteredButton(cardRt, _catalog, "primary", "联机入桌",
                    new Vector2(0f, 1f), new Vector2(cardLayout.ctaCenter[0], -cardLayout.ctaCenter[1]), () => EnterSeaOnline(spec.Zone, 0), 0.66f);
                cta.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            }

            BuyuUiToolkit.CreateRegisteredButton(lobbySafeRt, _catalog, "secondary", "浏览多人房间",
                new Vector2(0.19f, 0.22f), Vector2.zero, () => _panels.OpenRoomsPanel(DomainSeaZone.ShallowShores), 0.68f);
            BuyuUiToolkit.CreateRegisteredButton(lobbySafeRt, _catalog, "primary", "公平晋级大奖赛",
                new Vector2(0.40f, 0.22f), Vector2.zero, () => _panels.OpenTournamentPanel(false), 0.72f);
            BuyuUiToolkit.CreateRegisteredButton(lobbySafeRt, _catalog, "primary", "周轮换 · 海印",
                new Vector2(0.61f, 0.22f), Vector2.zero, () => _panels.OpenRotationAndSealPanel(), 0.70f);
            BuyuUiToolkit.CreateRegisteredButton(lobbySafeRt, _catalog, "secondary", "离线预览渔场",
                new Vector2(0.82f, 0.22f), Vector2.zero, () => EnterSeaOffline(DomainSeaZone.ShallowShores), 0.68f);

            // Subtle dark-jade status pill above bottom nav rail
            var lobbyStatusPill = CreateImage(lobbySafeRt, "LobbyStatusPill");
            lobbyStatusPill.sprite = _catalog.LoadSprite(BuyuArtCatalog.SeatSelfBadge);
            BuyuUiToolkit.ApplySlicedHeightScale(lobbyStatusPill, 32f);
            lobbyStatusPill.color = new Color(1f, 1f, 1f, 0.88f);
            lobbyStatusPill.rectTransform.anchorMin = lobbyStatusPill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            lobbyStatusPill.rectTransform.pivot = new Vector2(0.5f, 0f);
            lobbyStatusPill.rectTransform.anchoredPosition = new Vector2(0f, 122f);
            lobbyStatusPill.rectTransform.sizeDelta = new Vector2(960f, 32f);

            _lobbyStatusLabel = BuyuUiToolkit.CreateText(lobbyStatusPill.rectTransform, "LobbyStatus", _catalog.PrimaryFont,
                $"运行端：{CurrentPlatformLabel} · 独立多人捕鱼战斗服已就绪",
                16, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 11);
            BuyuUiToolkit.AddTextShadow(_lobbyStatusLabel, 0.80f);
            _lobbyStatusLabel.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
            _lobbyStatusLabel.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            _lobbyStatusLabel.rectTransform.offsetMin = _lobbyStatusLabel.rectTransform.offsetMax = Vector2.zero;

            // Bottom Navigation Rail (9-sliced bottom-rail + dark-jade label pills matching 03-lobby.png!)
            var navRail = CreateImage(lobbySafeRt, "LobbyNavRail");
            navRail.sprite = _catalog.LoadSprite("ui/hud/bottom-rail");
            BuyuUiToolkit.ApplySlicedHeightScale(navRail, 108f);
            var navRt = navRail.rectTransform;
            navRt.anchorMin = navRt.anchorMax = new Vector2(0.5f, 0f);
            navRt.pivot = new Vector2(0.5f, 0f);
            navRt.anchoredPosition = new Vector2(0f, 8f);
            navRt.sizeDelta = new Vector2(1540f, 108f);

            var navItems = new (string icon, string label, Action action)[]
            {
                ("icons/cannon",          "炮台", () => _panels.OpenCannonsPanel()),
                ("icons/skill",           "技能", () => _panels.OpenSkillsPanel()),
                ("icons/book",            "图鉴", () => _panels.OpenEncyclopediaPanel()),
                ("ui/additions/backpack", "背包", () => _panels.OpenBagPanel()),
                ("icons/task",            "任务", () => _panels.OpenTasksPanel(false)),
                ("icons/achievement",     "成就", () => _panels.OpenTasksPanel(true)),
                ("icons/gift",            "迎新", () => _panels.OpenSignInPanel()),
                ("icons/shell",           "活动", () => _panels.OpenEventsPanel()),
                ("icons/shop",            "商城", () => _panels.OpenShopPanel()),
                ("icons/mail",            "邮件", () => _panels.OpenMailPanel()),
                ("icons/friend",          "好友", () => _panels.OpenFriendsPanel()),
                ("icons/rank",            "排行", () => _panels.OpenRankingPanel("coins")),
                ("icons/settings",        "设置", () => _panels.OpenSettingsPanel(false)),
            };
            for (int i = 0; i < navItems.Length; i++)
                CreateLabeledNavIcon(navRt, navItems[i].icon, navItems[i].label, new Vector2(146f + i * 104f, 60f), navItems[i].action);

            RefreshLobbyHud();
        }

        private Text CreateTopRightResourcePill(RectTransform parent, string iconId, string prefix, Vector2 topRightPos, float width, Action onPlusClick = null)
        {
            var pill = CreateImage(parent, $"Pill_{iconId}");
            pill.sprite = _catalog.LoadSprite("ui/hud/resource-capsule");
            BuyuUiToolkit.ApplySlicedHeightScale(pill, 52f);
            pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = new Vector2(1f, 1f);
            pill.rectTransform.pivot = new Vector2(1f, 1f);
            pill.rectTransform.anchoredPosition = topRightPos;
            pill.rectTransform.sizeDelta = new Vector2(width, 52f);

            var ic = CreateImage(pill.rectTransform, "Icon");
            ic.sprite = _catalog.LoadSprite(iconId);
            ic.preserveAspect = true;
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(36f, 0f);
            ic.rectTransform.sizeDelta = new Vector2(34f, 34f);

            var lbl = BuyuUiToolkit.CreateText(pill.rectTransform, "Value", _catalog.DisplayFont, $"{prefix} 0", 17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0.12f);
            lbl.rectTransform.anchorMax = new Vector2(1f, 0.88f);
            lbl.rectTransform.offsetMin = new Vector2(58f, 0f);
            lbl.rectTransform.offsetMax = new Vector2(onPlusClick != null ? -48f : -28f, 0f);

            if (onPlusClick != null)
            {
                var plusGo = new GameObject("PlusBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                plusGo.transform.SetParent(pill.rectTransform, false);
                var pImg = plusGo.GetComponent<Image>();
                pImg.sprite = _catalog.LoadSprite("icons/plus");
                pImg.preserveAspect = true;
                var pRt = pImg.rectTransform;
                pRt.anchorMin = pRt.anchorMax = new Vector2(1f, 0.5f);
                pRt.anchoredPosition = new Vector2(-32f, 0f);
                pRt.sizeDelta = new Vector2(28f, 28f);
                plusGo.GetComponent<Button>().onClick.AddListener(() => onPlusClick.Invoke());
            }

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
            rt.anchoredPosition = bottomLeftPos + new Vector2(0f, 10f);
            rt.sizeDelta = new Vector2(54f, 54f);
            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

            // Dark-jade pill badge below icon (matching 03-lobby.png!) so label never washes out on cream rail
            var pill = CreateImage(rt, "LabelPill");
            pill.sprite = _catalog.LoadSprite(BuyuArtCatalog.SeatSelfBadge);
            BuyuUiToolkit.ApplySlicedHeightScale(pill, 26f);
            pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            pill.rectTransform.anchoredPosition = new Vector2(0f, -13f);
            pill.rectTransform.sizeDelta = new Vector2(86f, 26f);

            var lbl = BuyuUiToolkit.CreateText(pill.rectTransform, "Label", _catalog.DisplayFont, label, 14, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 10);
            BuyuUiToolkit.AddTextShadow(lbl, 0.85f);
            lbl.rectTransform.anchorMin = new Vector2(0.14f, 0.08f);
            lbl.rectTransform.anchorMax = new Vector2(0.86f, 0.92f);
            lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;
        }

        private void RefreshLobbyHud()
        {
            if (_profile == null || _catalog == null) return;
            string portraitId = _catalog.GetPortraitId(_profile.portrait_index);
            string frameCos = null;
            _profile.equipped_cosmetics?.TryGetValue("frame", out frameCos);
            string frameAsset = _catalog.GetPortraitFrameId(frameCos);
            bool hasFortune = string.Equals(frameAsset, BuyuArtCatalog.FrameFortuneGold, StringComparison.Ordinal);

            if (_lobbyPortraitImg != null) _lobbyPortraitImg.sprite = _catalog.LoadSprite(portraitId);
            if (_lobbyPortraitFrameImg != null)
            {
                _lobbyPortraitFrameImg.sprite = _catalog.LoadSprite(frameAsset);
                _lobbyPortraitFrameImg.rectTransform.sizeDelta = hasFortune ? new Vector2(74f, 74f) : new Vector2(66f, 66f);
            }
            if (_tablePortraitImg != null) _tablePortraitImg.sprite = _catalog.LoadSprite(portraitId);
            if (_tablePortraitFrameImg != null)
            {
                // Top-header-bar already paints its own ornate golden ring; only overlay special fortune frame cosmetic when equipped
                _tablePortraitFrameImg.gameObject.SetActive(hasFortune);
                if (hasFortune)
                {
                    _tablePortraitFrameImg.sprite = _catalog.LoadSprite(frameAsset);
                    _tablePortraitFrameImg.rectTransform.sizeDelta = new Vector2(88f, 88f);
                }
            }

            string titlePrefix = "";
            if (_profile.equipped_cosmetics != null && _profile.equipped_cosmetics.TryGetValue("title", out var titleId))
            {
                if (titleId == "cos_title_fortune_master") titlePrefix = "[八方来财] ";
                else if (titleId == "cos_title_fishing_sage") titlePrefix = "[灵海渔圣] ";
            }
            if (_lobbyNameLabel != null) _lobbyNameLabel.text = $"{titlePrefix}{_profile.display_name} (#{_profile.player_id})";
            if (_lobbyCoinsLabel != null) _lobbyCoinsLabel.text = $"灵币 {_profile.coins:N0}";
            if (_lobbyJadeLabel != null) _lobbyJadeLabel.text = $"灵玉 {_profile.jade:N0}";
            if (_lobbyShardsLabel != null) _lobbyShardsLabel.text = $"碎片 {_profile.shards:N0}";

            if (_tablePlayerNameLabel != null) _tablePlayerNameLabel.text = $"{titlePrefix}{_profile.display_name}";
            if (_tableHeroSubtitleLabel != null)
            {
                if (_catalog.TryGetClassicsHero(_profile.portrait_index, out var activeH))
                    _tableHeroSubtitleLabel.text = $"{activeH.Name} · {activeH.BlessingName}";
                else
                    _tableHeroSubtitleLabel.text = $"UID {_profile.player_id} · 聚气仙缘";
            }
            if (_tableJadeHudLabel != null) _tableJadeHudLabel.text = $"{_profile.jade:N0}";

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

            _worldShakeRoot = CreateLayer(_stageRect, "WorldShakeLayer");
            _seaBackdrop = CreateImage(_worldShakeRoot, "SeaBackdrop");
            StretchFull(_seaBackdrop.rectTransform);

            _fishLayer = CreateDynamicLayer(_worldShakeRoot, "FishLayer");
            _bulletLayer = CreateDynamicLayer(_worldShakeRoot, "BulletLayer");
            _fxLayer = CreateDynamicLayer(_worldShakeRoot, "FxLayer");
            _seatLayer = CreateLayer(_stageRect, "SeatLayer");
            _popupLayer = CreateDynamicLayer(_stageRect, "PopupLayer");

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

            // Multiplayer Social Visual Sharing: shared festive room theme garland sits gracefully along top ocean edge
            _tableSharedThemeGarland = CreateImage(hudSafeRt, "SharedRoomThemeGarland");
            _tableSharedThemeGarland.sprite = _catalog.LoadSprite(BuyuArtCatalog.HarborFestiveGarland);
            _tableSharedThemeGarland.color = new Color(1f, 1f, 1f, 0.84f);
            _tableSharedThemeGarland.rectTransform.anchorMin = _tableSharedThemeGarland.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _tableSharedThemeGarland.rectTransform.pivot = new Vector2(0.5f, 1f);
            _tableSharedThemeGarland.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            _tableSharedThemeGarland.rectTransform.sizeDelta = new Vector2(1920f, 145f);
            _tableSharedThemeGarland.gameObject.SetActive(false);

            // Shared room theme badge docked cleanly on left open ocean margin below Faction Bond badge (zero top-bar overlap!)
            var themePill = CreateImage(hudSafeRt, "SharedRoomThemePill");
            themePill.sprite = _catalog.LoadSprite(BuyuArtCatalog.SeatSelfBadge);
            BuyuUiToolkit.ApplySlicedHeightScale(themePill, 32f);
            themePill.color = new Color(1f, 1f, 1f, 0.90f);
            themePill.rectTransform.anchorMin = themePill.rectTransform.anchorMax = new Vector2(0f, 0.355f);
            themePill.rectTransform.pivot = new Vector2(0f, 0.5f);
            themePill.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            themePill.rectTransform.sizeDelta = new Vector2(248f, 34f);
            themePill.gameObject.SetActive(false);

            _tableSharedThemeLabel = BuyuUiToolkit.CreateText(themePill.rectTransform, "SharedRoomThemeLabel", _catalog.DisplayFont, "", 13, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 10);
            BuyuUiToolkit.AddTextShadow(_tableSharedThemeLabel, 0.85f);
            _tableSharedThemeLabel.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
            _tableSharedThemeLabel.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
            _tableSharedThemeLabel.rectTransform.offsetMin = _tableSharedThemeLabel.rectTransform.offsetMax = Vector2.zero;

            // Balanced 4-Player Seat Positions — zero overlap with 1:1 Top Header Bar (1548x178), Bottom Control Dock (980x170), Bounty Plaque, or Emote Rail!
            Vector2[] seatAnchors = { new(0.195f, 0.105f), new(0.805f, 0.105f), new(0.215f, 0.775f), new(0.785f, 0.775f) };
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

            // =========================================================================
            // 1:1 TOP HUD HEADER BAR (top-header-bar.png 1548x178, scale = 1.000)
            // Driven strictly by Resources/Buyu/table-hud-v2-layout.json!
            // =========================================================================
            var hudLayout = BuyuTableHudV2Layout.Load();
            var th = hudLayout.topHeaderBar;
            var topHeader = CreateImage(hudSafeRt, "TopHudHeaderBar");
            topHeader.sprite = _catalog.LoadSprite(BuyuArtCatalog.TableTopHeaderBar);
            topHeader.type = Image.Type.Simple;
            var topRt = topHeader.rectTransform;
            topRt.anchorMin = topRt.anchorMax = new Vector2(0.5f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = new Vector2(0f, -2f);
            topRt.sizeDelta = new Vector2(th.size[0], th.size[1]);

            // 1) Left emerald medallion -> Back to Harbor button
            CreateSocketIconButton(topRt, "BackHarbor", "icons/back", th.backSocket, 46f, LeaveTableToLobby);

            // 2) Left golden portrait ring -> Player Avatar + clickable Profile zone
            var avatarHitGo = new GameObject("TablePlayerProfile", typeof(RectTransform), typeof(Image), typeof(Button));
            avatarHitGo.transform.SetParent(topRt, false);
            var avatarHitImg = avatarHitGo.GetComponent<Image>();
            avatarHitImg.color = Color.clear;
            avatarHitImg.raycastTarget = true;
            BuyuUiToolkit.PlaceTopLeftRect(avatarHitImg.rectTransform, new[]
            {
                th.avatarSocket[0],
                th.avatarSocket[1],
                (th.playerNameRect[0] + th.playerNameRect[2]) - th.avatarSocket[0],
                th.avatarSocket[3],
            });
            avatarHitGo.GetComponent<Button>().onClick.AddListener(() => _panels.OpenProfilePanel());

            var avatarSlotGo = new GameObject("AvatarSocket", typeof(RectTransform));
            avatarSlotGo.transform.SetParent(topRt, false);
            var avatarSlotRt = avatarSlotGo.GetComponent<RectTransform>();
            BuyuUiToolkit.PlaceTopLeftRect(avatarSlotRt, th.avatarSocket);

            _tablePortraitImg = CreateImage(avatarSlotRt, "Portrait");
            _tablePortraitImg.preserveAspect = true;
            _tablePortraitImg.rectTransform.anchorMin = _tablePortraitImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _tablePortraitImg.rectTransform.sizeDelta = new Vector2(68f, 68f);

            _tablePortraitFrameImg = CreateImage(avatarSlotRt, "PortraitFrame");
            _tablePortraitFrameImg.preserveAspect = true;
            _tablePortraitFrameImg.rectTransform.anchorMin = _tablePortraitFrameImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _tablePortraitFrameImg.rectTransform.sizeDelta = new Vector2(88f, 88f);
            _tablePortraitFrameImg.gameObject.SetActive(false);

            // 3) Player Name, Blessing Subtitle, and live Spirit Progress Fill inside cleaned recessed trough
            _tablePlayerNameLabel = BuyuUiToolkit.CreateText(topRt, "PlayerName", _catalog.DisplayFont, devDisplayName, 19, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
            BuyuUiToolkit.PlaceTopLeftRect(_tablePlayerNameLabel.rectTransform, th.playerNameRect);

            _tableHeroSubtitleLabel = BuyuUiToolkit.CreateText(topRt, "HeroSubtitle", _catalog.PrimaryFont, "聚气仙缘", 13, BuyuUiToolkit.MutedInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 10);
            BuyuUiToolkit.PlaceTopLeftRect(_tableHeroSubtitleLabel.rectTransform, th.playerSubtitleRect);

            _tableTopProgressFill = CreateImage(topRt, "TopProgressFill");
            _tableTopProgressFill.sprite = _catalog.LoadSprite("ui/hud/progress-fill");
            _tableTopProgressFill.type = Image.Type.Filled;
            _tableTopProgressFill.fillMethod = Image.FillMethod.Horizontal;
            _tableTopProgressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _tableTopProgressFill.fillAmount = 0.25f;
            BuyuUiToolkit.PlaceTopLeftRect(_tableTopProgressFill.rectTransform, th.progressTrackRect);

            // 4) Center Jade Sea Title Plaque + Hanging Room Subtitle Plaque
            _tableSeaTitleLabel = BuyuUiToolkit.CreateText(topRt, "SeaTitleText", _catalog.DisplayFont, "青澜浅海", 28, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 16);
            BuyuUiToolkit.PlaceTopLeftRect(_tableSeaTitleLabel.rectTransform, th.seaTitleRect);
            BuyuUiToolkit.AddTextShadow(_tableSeaTitleLabel, 0.88f);

            _roomBadgeLabel = BuyuUiToolkit.CreateText(topRt, "RoomIdText", _catalog.DisplayFont, "房间 #--", 15, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 11);
            BuyuUiToolkit.PlaceTopLeftRect(_roomBadgeLabel.rectTransform, th.roomSubtitleRect);
            BuyuUiToolkit.AddTextShadow(_roomBadgeLabel, 0.85f);

            // 5) Right Baked Coin & Jade Capsules + Transparent Hit Targets over baked '+' medallions + Settings medallion
            _localCoinHudLabel = CreateTopBarCurrencySlot(topRt, "CoinSlot", "icons/coin", "20,000", th.coinCapsuleRect, th.coinPlusRect, BuyuUiToolkit.InkAmber, () => _panels.OpenBagPanel());
            _tableJadeHudLabel = CreateTopBarCurrencySlot(topRt, "JadeSlot", "icons/jade", "120", th.jadeCapsuleRect, th.jadePlusRect, BuyuUiToolkit.DarkInk, () => _panels.OpenShopPanel("supplies"));
            CreateSocketIconButton(topRt, "TableHelp", "icons/settings", th.settingsSocket, 46f, () => _panels.OpenSettingsPanel(true));

            // Left-Margin Tactical Dock: Bounty Plaque + Three-Realms Faction Bond Badge (zero overlap with Seat 2 or Seat 0!)
            var bountyAsset = _catalog.GetAsset(BuyuArtCatalog.TableBountyPlaque);
            var bountyCard = CreateImage(hudSafeRt, "BountyPlaque");
            bountyCard.sprite = BuyuArtLoader.LoadSprite(bountyAsset);
            var bRt = bountyCard.rectTransform;
            bRt.anchorMin = bRt.anchorMax = new Vector2(0f, 0.60f);
            bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = new Vector2(14f, 0f);
            bRt.sizeDelta = new Vector2(248f, 130f);
            _bountyLabel = BuyuUiToolkit.CreateText(bRt, "BountyText", _catalog.PrimaryFont, "全桌悬赏：等待刷新...", 14, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 10);
            _bountyLabel.lineSpacing = 0.92f;
            _bountyLabel.rectTransform.anchorMin = new Vector2(82f / 641f, 1f - 197f / 337f);
            _bountyLabel.rectTransform.anchorMax = new Vector2(560f / 641f, 1f - 114f / 337f);
            _bountyLabel.rectTransform.offsetMin = _bountyLabel.rectTransform.offsetMax = Vector2.zero;

            // Multiplayer-v3 Item 1: Left-mid Three-Realms Faction Bond HUD badge cleanly below BountyPlaque
            _factionBondBadge = BuyuFactionBondBadge.Create(hudSafeRt, _catalog, new Vector2(0f, 0.455f), new Vector2(14f, 0f));

            // Multiplayer-v3 Item 4: Top-center 60s Fishing Race mini scorebar (docked cleanly under Top Header Bar)
            _fishingRaceBar = BuyuFishingRaceBar.Create(hudSafeRt, _catalog);

            // Tournament-v1: Top-center live Fair Multi-Round Elimination Bracket HUD
            _tournamentHudBar = BuyuTournamentHudBar.Create(hudSafeRt, _catalog);

            // Rotation-v4: Top-center live Weekly Rotation HUD strip (Clone Frenzy / Polarity Tide / Koi Escort / Faction Leyline)
            _rotationHudBar = BuyuRotationHudBar.Create(hudSafeRt, _catalog, OpenCloneVoteModal);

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
            swRt.anchoredPosition = new Vector2(0f, 272f);
            swRt.sizeDelta = new Vector2(320f, 80f);
            var swIcon = CreateImage(swRt, "SwordIcon");
            swIcon.sprite = _catalog.LoadSprite(BuyuArtCatalog.ProjectileGuanhaiSword);
            swIcon.preserveAspect = true;
            swIcon.rectTransform.anchorMin = swIcon.rectTransform.anchorMax = new Vector2(0.24f, 0.5f);
            swIcon.rectTransform.anchoredPosition = Vector2.zero;
            swIcon.rectTransform.sizeDelta = new Vector2(44f, 44f);
            var swLbl = BuyuUiToolkit.CreateText(swRt, "SwordLabel", _catalog.DisplayFont, "发射贯海仙剑！", 19, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 13);
            swLbl.rectTransform.anchorMin = swLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            swLbl.rectTransform.anchoredPosition = new Vector2(28f, 0f);
            swLbl.rectTransform.sizeDelta = new Vector2(180f, 34f);
            swordBtn.onClick.AddListener(FireGuanhaiSword);
            swordBtnGo.SetActive(false);
            _fireSwordBtnGo = swordBtnGo;

            // Batch 1: One-Tap Quick Guard Counter button shown only during Boss telegraph warning when unguarded
            var quickGuardCtrl = BuyuUiToolkit.CreateRegisteredButton(hudSafeRt, _catalog, "primary", "一键护持反震！",
                new Vector2(0.5f, 0f), new Vector2(0f, 272f), () =>
                {
                    if (_quickGuardBtnGo != null) _quickGuardBtnGo.SetActive(false);
                    _quickGuardTimer = 0f;
                    TriggerSkill(DomainSkillId.Guard);
                }, 0.78f);
            quickGuardCtrl.gameObject.name = "QuickGuardCounterBtn";
            quickGuardCtrl.gameObject.SetActive(false);
            _quickGuardBtnGo = quickGuardCtrl.gameObject;

            // Item 6: Real cannon-rage-energy-frame / -fill / -aura (1248x240, fillRect [201,119,1049,163])
            _feverBar = BuyuClippedBar.Create(
                hudSafeRt, _catalog,
                BuyuArtCatalog.RageEnergyFrame,
                BuyuArtCatalog.RageEnergyFill,
                BuyuArtCatalog.RageEnergyAura,
                new Vector2(336f, 64f),
                Rect.MinMaxRect(201f, 119f, 1049f, 163f),
                new Vector2(1248f, 240f),
                15);
            var feverRt = _feverBar.GetComponent<RectTransform>();
            feverRt.anchorMin = feverRt.anchorMax = new Vector2(0.5f, 0f);
            feverRt.anchoredPosition = new Vector2(0f, 184f);
            _feverBar.SetProgress(0f, "仙气 0/100", false);

            // Live combat/network status toast pill tucked cleanly above the fever bar
            var statusPill = CreateImage(hudSafeRt, "TableStatusPill");
            statusPill.sprite = _catalog.LoadSprite(BuyuArtCatalog.SeatSelfBadge);
            BuyuUiToolkit.ApplySlicedHeightScale(statusPill, 30f);
            statusPill.color = new Color(1f, 1f, 1f, 0.84f);
            statusPill.rectTransform.anchorMin = statusPill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            statusPill.rectTransform.anchoredPosition = new Vector2(0f, 224f);
            statusPill.rectTransform.sizeDelta = new Vector2(680f, 30f);
            _tableStatusPillGo = statusPill.gameObject;

            _tableStatusLabel = BuyuUiToolkit.CreateText(statusPill.rectTransform, "TableStatus", _catalog.PrimaryFont, "", 14, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 11);
            BuyuUiToolkit.AddTextShadow(_tableStatusLabel, 0.80f);
            _tableStatusLabel.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
            _tableStatusLabel.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
            _tableStatusLabel.rectTransform.offsetMin = _tableStatusLabel.rectTransform.offsetMax = Vector2.zero;
            _tableStatusPillGo.SetActive(false);

            // Right-margin Live Shared Theme Switcher button (for Theme / Light Card / Steam DLC hosts)
            var thmGo = new GameObject("TableThemeSwitchBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            thmGo.transform.SetParent(hudSafeRt, false);
            var thmBg = thmGo.GetComponent<Image>();
            thmBg.sprite = _catalog.LoadSprite("ui/hud/slot-normal");
            thmBg.rectTransform.anchorMin = thmBg.rectTransform.anchorMax = new Vector2(1f, 0.835f);
            thmBg.rectTransform.anchoredPosition = new Vector2(-46f, 0f);
            thmBg.rectTransform.sizeDelta = new Vector2(64f, 64f);
            var thmIc = CreateImage(thmBg.rectTransform, "Icon");
            thmIc.sprite = _catalog.LoadSprite("icons/cannon-skin");
            thmIc.preserveAspect = true;
            thmIc.rectTransform.anchorMin = thmIc.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);
            thmIc.rectTransform.sizeDelta = new Vector2(40f, 40f);
            var thmPill = CreateImage(thmBg.rectTransform, "LabelPill");
            thmPill.sprite = _catalog.LoadSprite(BuyuArtCatalog.SeatSelfBadge);
            BuyuUiToolkit.ApplySlicedHeightScale(thmPill, 22f);
            thmPill.rectTransform.anchorMin = thmPill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            thmPill.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            thmPill.rectTransform.sizeDelta = new Vector2(64f, 22f);
            var thmLbl = BuyuUiToolkit.CreateText(thmPill.rectTransform, "Label", _catalog.DisplayFont, "换主题", 12, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 9);
            BuyuUiToolkit.AddTextShadow(thmLbl, 0.85f);
            BuyuUiToolkit.StretchFull(thmLbl.rectTransform);
            thmGo.GetComponent<Button>().onClick.AddListener(() => _panels.OpenTableThemeSwitcherModal(_offlineMode ? 0UL : _activeRoomId));

            // Right-margin Social Celebration ("放烟花请客") button tucked cleanly above the Emote Rail
            var celGo = new GameObject("TableCelebrateBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            celGo.transform.SetParent(hudSafeRt, false);
            var celBg = celGo.GetComponent<Image>();
            celBg.sprite = _catalog.LoadSprite("ui/hud/slot-selected");
            celBg.rectTransform.anchorMin = celBg.rectTransform.anchorMax = new Vector2(1f, 0.750f);
            celBg.rectTransform.anchoredPosition = new Vector2(-46f, 0f);
            celBg.rectTransform.sizeDelta = new Vector2(64f, 64f);
            var celIc = CreateImage(celBg.rectTransform, "Icon");
            celIc.sprite = _catalog.LoadSprite("icons/multiplayer-v3/table-red-packet");
            celIc.preserveAspect = true;
            celIc.rectTransform.anchorMin = celIc.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);
            celIc.rectTransform.sizeDelta = new Vector2(40f, 40f);
            var celPill = CreateImage(celBg.rectTransform, "LabelPill");
            celPill.sprite = _catalog.LoadSprite(BuyuArtCatalog.SeatSelfBadge);
            BuyuUiToolkit.ApplySlicedHeightScale(celPill, 22f);
            celPill.rectTransform.anchorMin = celPill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            celPill.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            celPill.rectTransform.sizeDelta = new Vector2(64f, 22f);
            var celLbl = BuyuUiToolkit.CreateText(celPill.rectTransform, "Label", _catalog.DisplayFont, "放烟花", 12, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 9);
            BuyuUiToolkit.AddTextShadow(celLbl, 0.85f);
            BuyuUiToolkit.StretchFull(celLbl.rectTransform);
            celGo.GetComponent<Button>().onClick.AddListener(() => _panels.OpenTableCelebrationModal(_offlineMode ? 0UL : _activeRoomId));

            // First-60s Anti-Stereotype Onboarding Ribbon (shown once to brand-new players, auto-hides on completion)
            var obPill = CreateImage(hudSafeRt, "First60sOnboardRibbon");
            obPill.sprite = _catalog.LoadSprite(BuyuArtCatalog.SeatSelfBadge);
            BuyuUiToolkit.ApplySlicedHeightScale(obPill, 38f);
            obPill.color = new Color(1f, 0.98f, 0.90f, 0.94f);
            obPill.rectTransform.anchorMin = obPill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            obPill.rectTransform.pivot = new Vector2(0.5f, 1f);
            obPill.rectTransform.anchoredPosition = new Vector2(0f, -112f);
            obPill.rectTransform.sizeDelta = new Vector2(900f, 38f);
            _onboardRibbonGo = obPill.gameObject;
            _onboardRibbonLabel = BuyuUiToolkit.CreateText(obPill.rectTransform, "OnboardTxt", _catalog.PrimaryFont, "", 15, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 11);
            BuyuUiToolkit.AddTextShadow(_onboardRibbonLabel, 0.85f);
            _onboardRibbonLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.08f);
            _onboardRibbonLabel.rectTransform.anchorMax = new Vector2(0.97f, 0.92f);
            _onboardRibbonLabel.rectTransform.offsetMin = _onboardRibbonLabel.rectTransform.offsetMax = Vector2.zero;
            _onboardRibbonGo.SetActive(false);

            // Non-blocking clickable "斩龙战报/分享" button shown briefly after Boss Co-op kill
            var bsBtn = BuyuUiToolkit.CreateRegisteredButton(hudSafeRt, _catalog, "primary", "斩龙战报 · 一键分享",
                new Vector2(0.5f, 0.82f), Vector2.zero, () =>
                {
                    if (_lastBossShareData != null)
                        _panels.OpenBossShareReportModal(_lastBossShareTitle, _lastBossShareData, _activeRoomId);
                    if (_bossShareBtnGo != null) _bossShareBtnGo.SetActive(false);
                }, 0.62f);
            _bossShareBtnGo = bsBtn.gameObject;
            _bossShareBtnGo.SetActive(false);

            // Item 8: All 6 Tactical Emote Icon Buttons cleanly stacked on right margin with dark-jade short labels
            var emotes = _catalog.TacticalEmotes;
            for (int i = 0; i < emotes.Count; i++)
            {
                var em = emotes[i];
                var eGo = new GameObject($"Emote_{em.EmoteId}", typeof(RectTransform), typeof(Image), typeof(Button));
                eGo.transform.SetParent(hudSafeRt, false);
                var eBg = eGo.GetComponent<Image>();
                eBg.sprite = _catalog.LoadSprite("ui/hud/slot-normal");
                eBg.rectTransform.anchorMin = eBg.rectTransform.anchorMax = new Vector2(1f, 0.662f - i * 0.084f);
                eBg.rectTransform.anchoredPosition = new Vector2(-46f, 0f);
                eBg.rectTransform.sizeDelta = new Vector2(64f, 64f);

                var ic = CreateImage(eBg.rectTransform, "Icon");
                ic.sprite = _catalog.LoadSprite(em.IconAssetId);
                ic.preserveAspect = true;
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.56f);
                ic.rectTransform.sizeDelta = new Vector2(44f, 44f);

                var ePill = CreateImage(eBg.rectTransform, "EmoteLabelPill");
                ePill.sprite = _catalog.LoadSprite(BuyuArtCatalog.SeatSelfBadge);
                BuyuUiToolkit.ApplySlicedHeightScale(ePill, 22f);
                ePill.rectTransform.anchorMin = ePill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                ePill.rectTransform.anchoredPosition = new Vector2(0f, 3f);
                ePill.rectTransform.sizeDelta = new Vector2(64f, 22f);

                var eLbl = BuyuUiToolkit.CreateText(ePill.rectTransform, "Label", _catalog.DisplayFont, em.ShortLabel, 12, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 9);
                BuyuUiToolkit.AddTextShadow(eLbl, 0.85f);
                eLbl.rectTransform.anchorMin = new Vector2(0.14f, 0.06f);
                eLbl.rectTransform.anchorMax = new Vector2(0.86f, 0.94f);
                eLbl.rectTransform.offsetMin = eLbl.rectTransform.offsetMax = Vector2.zero;

                string capturedId = em.EmoteId;
                eGo.GetComponent<Button>().onClick.AddListener(() => SendQuickEmote(capturedId));
            }

            // =========================================================================
            // 1:1 BOTTOM CONTROL DOCK (bottom-control-dock.png 980x170, scale = 1.000)
            // Driven strictly by Resources/Buyu/table-hud-v2-layout.json!
            // =========================================================================
            var bd = hudLayout.bottomControlDock;
            var rail = CreateImage(hudSafeRt, "BottomRail");
            rail.sprite = _catalog.LoadSprite(BuyuArtCatalog.TableBottomControlDock);
            rail.type = Image.Type.Simple;
            var railRt = rail.rectTransform;
            railRt.anchorMin = railRt.anchorMax = new Vector2(0.5f, 0f);
            railRt.pivot = new Vector2(0.5f, 0f);
            railRt.anchoredPosition = new Vector2(0f, 4f);
            railRt.sizeDelta = new Vector2(bd.size[0], bd.size[1]);

            var skills = _catalog.Skills;
            float skillPitch = bd.skillTrayRect[2] / (float)Math.Max(1, skills.Count);
            float skillCenterY = bd.skillTrayRect[1] + bd.skillTrayRect[3] * 0.5f;
            for (int i = 0; i < skills.Count; i++)
            {
                var sk = skills[i];
                var btnGo = new GameObject($"Skill_{sk.Key}", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(railRt, false);
                var slotBg = btnGo.GetComponent<Image>();
                slotBg.sprite = _catalog.LoadSprite("ui/hud/slot-normal");
                var rt = slotBg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(bd.skillTrayRect[0] + skillPitch * (i + 0.5f), -skillCenterY);
                rt.sizeDelta = new Vector2(56f, 56f);

                var icon = CreateImage(rt, "Icon");
                icon.sprite = _catalog.LoadSprite(sk.IconAssetId);
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.57f);
                icon.rectTransform.sizeDelta = new Vector2(38f, 38f);

                // Dark-jade mini pill tucked inside bottom of slot so label is 100% legible
                var skPill = CreateImage(rt, "LabelPill");
                skPill.sprite = _catalog.LoadSprite(BuyuArtCatalog.SeatSelfBadge);
                BuyuUiToolkit.ApplySlicedHeightScale(skPill, 20f);
                skPill.rectTransform.anchorMin = skPill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                skPill.rectTransform.anchoredPosition = new Vector2(0f, 2f);
                skPill.rectTransform.sizeDelta = new Vector2(54f, 20f);

                var lbl = BuyuUiToolkit.CreateText(skPill.rectTransform, "Label", _catalog.DisplayFont, sk.Title, 12, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 9);
                BuyuUiToolkit.AddTextShadow(lbl, 0.85f);
                lbl.rectTransform.anchorMin = new Vector2(0.14f, 0.06f);
                lbl.rectTransform.anchorMax = new Vector2(0.86f, 0.94f);
                lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;

                var capturedSkill = sk.Skill;
                btnGo.GetComponent<Button>().onClick.AddListener(() => TriggerSkill(capturedSkill));
            }

            // Centerpiece emerald medallions (- / +) and cream bet readout oval
            CreateSocketIconButton(railRt, "BetMinus", "icons/minus", bd.betMinusSocket, 44f, () => AdjustBet(-1));

            var betBoxGo = new GameObject("BetReadoutBox", typeof(RectTransform));
            betBoxGo.transform.SetParent(railRt, false);
            var betBoxRt = betBoxGo.GetComponent<RectTransform>();
            BuyuUiToolkit.PlaceTopLeftRect(betBoxRt, bd.betReadoutRect);

            _betValueLabel = BuyuUiToolkit.CreateText(betBoxRt, "BetValue", _catalog.DisplayFont, "1 倍", 22, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 14);
            _betValueLabel.rectTransform.anchorMin = new Vector2(0.04f, 0.42f);
            _betValueLabel.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            _betValueLabel.rectTransform.offsetMin = _betValueLabel.rectTransform.offsetMax = Vector2.zero;

            _cannonNameLabel = BuyuUiToolkit.CreateText(betBoxRt, "CannonName", _catalog.PrimaryFont, "葫芦炮", 13, BuyuUiToolkit.InkAmber, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 10);
            _cannonNameLabel.rectTransform.anchorMin = new Vector2(0.04f, 0.04f);
            _cannonNameLabel.rectTransform.anchorMax = new Vector2(0.96f, 0.46f);
            _cannonNameLabel.rectTransform.offsetMin = _cannonNameLabel.rectTransform.offsetMax = Vector2.zero;

            CreateSocketIconButton(railRt, "BetPlus", "icons/plus", bd.betPlusSocket, 44f, () => AdjustBet(1));

            // Right parchment tray: Cannon Switch & Auto-Fire toggle buttons cleanly centered
            float actCenterY = bd.actionTrayRect[1] + bd.actionTrayRect[3] * 0.5f;
            float actLeftX = bd.actionTrayRect[0] + bd.actionTrayRect[2] * 0.28f;
            float actRightX = bd.actionTrayRect[0] + bd.actionTrayRect[2] * 0.72f;
            CreateRailActionSlot(railRt, "PrevCannon", "icons/cannon", "换炮", actLeftX, actCenterY, CycleCannon);
            _autoFireSlotBg = CreateRailActionSlot(railRt, "AutoFire", "icons/auto", "自动", actRightX, actCenterY, () =>
            {
                _autoFire = !_autoFire;
                if (_autoFireSlotBg != null)
                    _autoFireSlotBg.sprite = _catalog.LoadSprite(_autoFire ? "ui/hud/slot-selected" : "ui/hud/slot-normal");
                SetStatus(_autoFire ? "自动开炮：已开启" : "自动开炮：已关闭");
            });

            RefreshLobbyHud();
            RefreshCannonHud();
        }

        private Image CreateRailActionSlot(RectTransform parent, string name, string iconId, string label, float xTopLeft, float yTopLeft, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            bg.sprite = _catalog.LoadSprite("ui/hud/slot-normal");
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(xTopLeft, -yTopLeft);
            rt.sizeDelta = new Vector2(58f, 58f);

            var ic = CreateImage(rt, "Icon");
            ic.sprite = _catalog.LoadSprite(iconId);
            ic.preserveAspect = true;
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.57f);
            ic.rectTransform.sizeDelta = new Vector2(38f, 38f);

            var pill = CreateImage(rt, "LabelPill");
            pill.sprite = _catalog.LoadSprite(BuyuArtCatalog.SeatSelfBadge);
            BuyuUiToolkit.ApplySlicedHeightScale(pill, 20f);
            pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            pill.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            pill.rectTransform.sizeDelta = new Vector2(56f, 20f);

            var lbl = BuyuUiToolkit.CreateText(pill.rectTransform, "Label", _catalog.DisplayFont, label, 12, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 9);
            BuyuUiToolkit.AddTextShadow(lbl, 0.85f);
            lbl.rectTransform.anchorMin = new Vector2(0.14f, 0.06f);
            lbl.rectTransform.anchorMax = new Vector2(0.86f, 0.94f);
            lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;

            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
            return bg;
        }

        private Text CreateTopBarCurrencySlot(RectTransform parent, string name, string iconId, string initialText, int[] capsuleRectPx, int[] plusRectPx, Color textColor, Action onPlusClick)
        {
            var boxGo = new GameObject(name, typeof(RectTransform));
            boxGo.transform.SetParent(parent, false);
            var boxRt = boxGo.GetComponent<RectTransform>();
            BuyuUiToolkit.PlaceTopLeftRect(boxRt, capsuleRectPx);

            var ic = CreateImage(boxRt, "Icon");
            ic.sprite = _catalog.LoadSprite(iconId);
            ic.preserveAspect = true;
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(16f, 0f);
            ic.rectTransform.sizeDelta = new Vector2(26f, 26f);

            var lbl = BuyuUiToolkit.CreateText(boxRt, "Value", _catalog.DisplayFont, initialText, 18, textColor, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            lbl.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            lbl.rectTransform.offsetMin = new Vector2(32f, 0f);
            lbl.rectTransform.offsetMax = new Vector2(-4f, 0f);

            // Transparent hit button directly over the baked emerald '+' medallion (no double '+' icon!)
            var plusGo = new GameObject($"{name}_PlusHit", typeof(RectTransform), typeof(Image), typeof(Button));
            plusGo.transform.SetParent(parent, false);
            var pImg = plusGo.GetComponent<Image>();
            pImg.color = Color.clear;
            pImg.raycastTarget = true;
            BuyuUiToolkit.PlaceTopLeftRect(pImg.rectTransform, plusRectPx);
            plusGo.GetComponent<Button>().onClick.AddListener(() => onPlusClick?.Invoke());
            return lbl;
        }

        private void CreateSocketIconButton(RectTransform parent, string name, string iconId, int[] socketRectPx, float iconSize, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var hit = go.GetComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            BuyuUiToolkit.PlaceTopLeftRect(hit.rectTransform, socketRectPx);

            var ic = CreateImage(hit.rectTransform, "Icon");
            ic.sprite = _catalog.LoadSprite(iconId);
            ic.preserveAspect = true;
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ic.rectTransform.anchoredPosition = Vector2.zero;
            ic.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);

            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
        }

        private void CreateAnchoredIconButton(Transform parent, string name, string iconId, Vector2 anchor, Vector2 anchoredPos, Vector2 size, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _catalog.LoadSprite(iconId);
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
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

        public void EnterSeaOnline(DomainSeaZone sea, ulong preferredRoomId = 0, uint rotationMode = 0, bool privateRoom = false, bool allowBots = true)
        {
            StartCoroutine(EnsureSeaArtPreloaded(() => EnterSeaOnlineCore(sea, preferredRoomId, rotationMode, privateRoom, allowBots)));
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

        private void EnterSeaOnlineCore(DomainSeaZone sea, ulong preferredRoomId, uint rotationMode = 0, bool privateRoom = false, bool allowBots = true)
        {
            _inTournament = false;
            _inPrivateRoom = privateRoom;
            _currentSea = sea;
            _offlineMode = false;
            SetStatus(privateRoom
                ? $"正在创建好友私密桌（{_catalog.GetSeaSpec(sea).Title}）..."
                : $"正在向独立捕鱼战斗服申请进入 {_catalog.GetSeaSpec(sea).Title} ...");

            var req = new JoinSeaHttpRequest
            {
                player_id = devPlayerId,
                display_name = devDisplayName,
                portrait_index = devPortraitIndex,
                sea_zone = (uint)sea,
                preferred_room_id = preferredRoomId,
                rotation_mode = rotationMode,
                private_room = privateRoom,
                allow_bots = allowBots,
            };

            StartCoroutine(_session.Gateway.JoinSea(req, resp =>
            {
                if (resp == null || resp.code != 0)
                {
                    SetStatus($"进桌失败：{resp?.error ?? "空响应"}");
                    return;
                }

                var resolvedSea = (DomainSeaZone)Math.Max(1u, resp.sea_zone);
                _currentSea = resolvedSea;
                _inPrivateRoom = resp.is_private;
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
                OpenTableBackdrop(resolvedSea);
                SetStatus(resp.is_private
                    ? $"已创建好友私密桌 #{resp.room_id}（座位 {resp.seat_index + 1}）· 点空位或右侧「换主题」可复制一键直达链接邀好友！"
                    : $"已分配房间 #{resp.room_id} 座位 {resp.seat_index + 1}，正在直连 {endpoint} ...");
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
            var spec = _catalog.GetSeaSpec(sea);
            _seaBackdrop.sprite = _catalog.LoadSprite(spec.SceneAssetId);
            if (_tableSeaTitleLabel != null)
                _tableSeaTitleLabel.text = spec.Title;
            if (_roomBadgeLabel != null)
                _roomBadgeLabel.text = _offlineMode
                    ? $"离线试玩 · {spec.MinBet}-{spec.MaxBet}倍"
                    : (_inPrivateRoom ? $"私密桌 #{_activeRoomId} · {spec.MinBet}-{spec.MaxBet}倍" : $"房间 #{_activeRoomId} · {spec.MinBet}-{spec.MaxBet}倍");
            RefreshLobbyHud();
            RefreshCannonHud();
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
                    // Item 8: Real 9-sliced chat-bubble + tactical emote icon (or 4-player Table Celebration Fireworks!)
                    var em = FishingEmoteBroadcast.Parser.ParseFrom(frame.Payload);
                    if (!string.IsNullOrEmpty(em.EmoteId) && em.EmoteId.StartsWith("celebrate:", StringComparison.Ordinal))
                    {
                        PlayCelebrationVisuals(em.DisplayName, em.Text);
                        break;
                    }
                    if (!string.IsNullOrEmpty(em.EmoteId) && em.EmoteId.StartsWith("theme:", StringComparison.Ordinal))
                    {
                        string themeId = em.EmoteId.Substring("theme:".Length);
                        ApplySharedRoomTheme(themeId, em.DisplayName);
                        string label = themeId == "cos_room_dragon_palace_feast" ? "东海龙宫盛宴" : (themeId == "cos_room_spring_banquet" ? "新春聚宝海宴" : "默认海景");
                        SetStatus($"★ {em.DisplayName} 已为全桌切换共享主题：【{label}】！");
                        break;
                    }
                    Vector2 pos = em.SeatIndex < 4
                        ? _seatRigs[em.SeatIndex].GetTurretStagePosition(_stageRect) + new Vector2(0f, em.SeatIndex >= 2 ? -115f : 115f)
                        : Vector2.zero;
                    string emoteText = em.Text;
                    if (em.PlayerId == devPlayerId && string.Equals(GetActiveCosmeticForSlot("voice_pack"), "cos_voice_spring_festive", StringComparison.Ordinal))
                        emoteText = GetFestiveVoiceQuip(em.EmoteId, em.Text);
                    BuyuSeatChatBubble.Show(_popupLayer, _catalog, pos, _catalog.GetTacticalEmoteIconId(em.EmoteId), $"{em.DisplayName}：{emoteText}");
                    break;
                }
                case "fishing.FishingRotationBroadcast":
                case "FishingRotationBroadcast":
                {
                    var rotBc = FishingRotationBroadcast.Parser.ParseFrom(frame.Payload);
                    ApplyRotationState(rotBc.Rotation, isSnapshot: false);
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
                    string headline = string.Equals(GetActiveCosmeticForSlot("mvp_banner"), "cos_mvp_dragon_slayer", StringComparison.Ordinal)
                        ? $"★ 御海斩龙荣耀 · 诛{bossTitle} ★"
                        : $"同桌共斗·诛{bossTitle}";
                    BuyuJackpotOverlay.Show(_popupLayer, _catalog, headline, bs.TotalPoolCoins, 3.2f);
                    string summary = $"全桌共斗击败 {bossTitle}！总奖池 {bs.TotalPoolCoins:N0} 灵币\n";
                    foreach (var e in bs.Entries)
                        summary += $"{e.DisplayName}{(e.IsKiller ? "【诛龙一击】" : "")}：伤害 {e.Damage} → +{e.CoopCoins:N0} 灵币 +{e.DropShards} 碎片\n";
                    SetStatus(summary.Replace("\n", " | "));
                    _lastBossShareTitle = bossTitle;
                    _lastBossShareData = bs;
                    _bossShareBtnTimer = 12f;
                    if (_bossShareBtnGo != null) _bossShareBtnGo.SetActive(true);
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
                                "灵币不足以继续开炮！可立即免费领取【灵泉救济金 +3,000 灵币】（每周可领 21 次 · 周一 05:00 自动刷新），助你继续畅玩！",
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
                                            SetStatus(r?.error ?? "本周灵泉救济次数已领完，请打开背包使用钱袋或降低炮倍");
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
                case "fishing.FishingHeartbeatResponse":
                case "FishingHeartbeatResponse":
                {
                    var hb = FishingHeartbeatResponse.Parser.ParseFrom(frame.Payload);
                    if (hb.ServerTimeMs > 0)
                        _serverClockOffsetMs = hb.ServerTimeMs - (ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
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
            _bossExposedUntilMs = snap.BossExposedUntilMs;
            for (int i = 0; i < 4; i++) _seatRigs[i].SetVacant();
            foreach (var s in snap.Seats) ApplySeatProto(s);
            _snapshotFishIds.Clear();
            foreach (var f in snap.Fishes)
            {
                _snapshotFishIds.Add(f.FishId);
                SpawnFishFromProto(f);
            }
            if (_fishes.Count > 0)
            {
                _expiredFishScratch.Clear();
                foreach (var kv in _fishes)
                {
                    if (!_snapshotFishIds.Contains(kv.Key))
                        _expiredFishScratch.Add(kv.Key);
                }
                for (int i = 0; i < _expiredFishScratch.Count; i++)
                {
                    ulong staleId = _expiredFishScratch[i];
                    if (_fishes.TryGetValue(staleId, out var staleView))
                    {
                        _fishes.Remove(staleId);
                        if (staleView != null) Destroy(staleView.gameObject);
                    }
                }
            }
            UpdateBountyBanner(snap.ActiveBounty);
            ApplyFactionBond(snap.ActiveBond, newlyActivated: false);
            ApplySharedRoomTheme(snap.SharedRoomThemeId, snap.SharedRoomThemeOwner);
            ApplyRotationState(snap.ActiveRotation, isSnapshot: true);
            InitFirst60sOnboardingIfNeeded();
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
                var nextSpec = _catalog.GetSeaSpec(nextSea);
                if (_seaBackdrop != null)
                    _seaBackdrop.sprite = _catalog.LoadSprite(nextSpec.SceneAssetId);
                if (_tableSeaTitleLabel != null)
                    _tableSeaTitleLabel.text = nextSpec.Title;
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
            bool isSpring = string.Equals(themeId, "cos_room_spring_banquet", StringComparison.Ordinal);
            bool isPalace = string.Equals(themeId, "cos_room_dragon_palace_feast", StringComparison.Ordinal);
            bool active = isSpring || isPalace;
            if (_tableSharedThemeGarland != null)
            {
                _tableSharedThemeGarland.gameObject.SetActive(active);
                _tableSharedThemeGarland.color = isPalace ? new Color(0.75f, 0.96f, 1f, 1f) : Color.white;
            }
            if (_tableSharedThemeLabel != null)
            {
                if (_tableSharedThemeLabel.transform.parent != null)
                    _tableSharedThemeLabel.transform.parent.gameObject.SetActive(active);
                if (active)
                {
                    string themeName = isPalace ? "东海龙宫盛宴" : "新春聚宝海宴";
                    _tableSharedThemeLabel.text = $"★ 共享主题：{themeName}";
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
                _localGuardUntilMs = s.GuardUntilMs;
                _localParryStreakStacks = s.ParryStreakStacks;
                _localSwordReady = s.SwordReady;
                if (_fireSwordBtnGo != null) _fireSwordBtnGo.SetActive(_localSwordReady);
                if (_quickGuardBtnGo != null && _localGuardUntilMs > NowServerMs) _quickGuardBtnGo.SetActive(false);
                RefreshCannonHud();
            }
            _seatRigs[s.SeatIndex].ApplySeatState(
                s.PlayerId, s.DisplayName, s.PortraitIndex,
                s.CannonId, s.CannonBet, s.Coins, s.AimAngleDeg,
                isLocal, s.Online, s.GuardUntilMs,
                s.AvatarFrameId, s.TitleBadge);
            _seatRigs[s.SeatIndex].SetSwordReady(s.SwordReady);
            if (string.Equals(s.RoomThemeId, "cos_room_spring_banquet", StringComparison.Ordinal) ||
                string.Equals(s.RoomThemeId, "cos_room_dragon_palace_feast", StringComparison.Ordinal))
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

            // Multiplayer-v2 Item 3: Dedicated Boss Counter-Attack Warning Plaque + One-Tap Quick Guard Counter!
            if (atk.WarningMs > 0)
            {
                _audio?.PlayBossAttack();
                BuyuBossCounterWarning.Show(_popupLayer, _catalog,
                    $"{bossName}【{atk.AttackTitle}】预警 · 速开护持灵盾", atk.WarningMs / 1000f);
                if (_quickGuardBtnGo != null && _localGuardUntilMs <= NowServerMs)
                {
                    var qRt = (RectTransform)_quickGuardBtnGo.transform;
                    qRt.anchoredPosition = new Vector2(0f, (_fireSwordBtnGo != null && _fireSwordBtnGo.activeSelf) ? 356f : 272f);
                    _quickGuardBtnGo.SetActive(true);
                    _quickGuardTimer = Mathf.Clamp(atk.WarningMs / 1000f, 1.5f, 4.5f);
                }
                SetStatus($"预警：{bossName} 正在蓄力【{atk.AttackTitle}】，立即点击「一键护持反震」触发全桌破绽！");
                return;
            }

            if (_quickGuardBtnGo != null) _quickGuardBtnGo.SetActive(false);
            _quickGuardTimer = 0f;

            if (_fishes.TryGetValue(atk.FishId, out var boss))
                boss.PlayBossAttack();

            AddScreenShake(0.75f);
            _audio?.PlayBossAttack();
            BuyuBossCounterWarning.Show(_popupLayer, _catalog, $"{bossName} · {atk.AttackTitle}！", 1.5f);

            if (atk.BossExposedPct > 0 && atk.BossExposedUntilMs > NowServerMs)
            {
                _bossExposedUntilMs = atk.BossExposedUntilMs;
                _audio?.PlayExposeBreak();
                if (boss != null) boss.SetExposed(true);
                SpawnPopup(new Vector2(0f, 110f), $"★ 振刀破绽！Boss 易伤 +{atk.BossExposedPct}%（8 秒爆发）★", BuyuUiToolkit.WarmGold, 30);
            }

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
                    _localParryStreakStacks = Math.Min(5u, _localParryStreakStacks + 1u);
                    _audio?.PlayGuardCounter();
                    string stackText = _localParryStreakStacks > 0 ? $" · 破招蓄锋×{_localParryStreakStacks}(+{_localParryStreakStacks * 8}%)" : "";
                    SpawnPopup(seatPos, $"【灵盾反震】+{oc.CounterCoins:N0} 灵币{stackText}", new Color(0.55f, 1f, 0.78f), 28);
                    SetStatus($"护持灵盾成功格挡 {atk.AttackTitle}，触发反震 +{oc.CounterCoins:N0} 灵币{stackText}！");
                }
                else
                {
                    _localParryStreakStacks = 0;
                    SpawnPopup(seatPos, $"遭 {atk.AttackTitle} 震荡！下次预警点击「一键护持反震」", new Color(1f, 0.65f, 0.45f), 24);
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
                if (cap.SeaSealRefundCoins > 0)
                {
                    Vector2 seatPos = _seatRigs[Math.Min(3u, cap.SeatIndex)].GetTurretStagePosition(_stageRect) + new Vector2(0f, 68f);
                    SpawnPopup(seatPos, $"招财海印返还 +{cap.SeaSealRefundCoins} 灵币", new Color(0.60f, 1f, 0.78f), 20);
                }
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
                    if (cap.HitExposedBoss)
                    {
                        AddScreenShake(0.38f);
                        if (cap.PlayerId == devPlayerId)
                            SpawnPopup(pos + new Vector2(0f, 44f), "破绽暴击！", BuyuUiToolkit.WarmGold, 22);
                    }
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
                        AddScreenShake(0.68f);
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
                    bool goldRainFx = cap.PlayerId == devPlayerId && string.Equals(GetActiveCosmeticForSlot("bullet_fx"), "cos_fx_gold_ingot_rain", StringComparison.Ordinal);
                    int coinBurst = cap.IsBoss ? 10 : (cap.RewardCoins >= shooterBet * 15 ? 6 : 3);
                    if (goldRainFx) coinBurst += 3;
                    SpawnFlyingCoins(pos, seatPos, coinBurst);
                    if (cap.PlayerId == devPlayerId) AdvanceOnboardingStep(caught: true);

                    if (cap.TriggeredSpecial == FishSpecialTag.FishSpecialNone)
                    {
                        if (!cap.IsBoss && cap.RewardCoins >= shooterBet * 20)
                        {
                            _audio?.PlayJackpot();
                            AddScreenShake(0.50f);
                            BuyuJackpotOverlay.Show(_popupLayer, _catalog, goldRainFx ? "招财元宝雨·爆金" : "仙海爆金", cap.RewardCoins, 2.0f);
                        }
                        else
                        {
                            if (cap.PlayerId == devPlayerId) _audio?.PlayCoin((int)cap.ComboCount);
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
                FlyingCoin c = null;
                while (_coinPool.Count > 0 && c == null)
                {
                    var candidate = _coinPool.Pop();
                    if (candidate != null && candidate.Go != null) c = candidate;
                }
                if (c == null)
                {
                    var go = new GameObject("FX_FlyingCoin", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(_fxLayer, false);
                    var img = go.GetComponent<Image>();
                    img.raycastTarget = false;
                    var rt = img.rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                    var player = go.AddComponent<BuyuClipPlayer>();
                    player.Target = img;
                    c = new FlyingCoin { Go = go, Rect = rt, Player = player };
                }
                Vector2 scatter = new Vector2(UnityEngine.Random.Range(-54f, 54f), UnityEngine.Random.Range(-42f, 42f));
                c.Rect.anchoredPosition = fromStage + scatter;
                c.Go.SetActive(true);
                c.Player.SetClip(coinClip, autoPlay: true);
                c.Player.SetFrame(i % coinClip.frames.Length);

                Vector2 mid = (fromStage + toStage) * 0.5f + new Vector2(UnityEngine.Random.Range(-110f, 110f), 90f);
                c.Start = fromStage + scatter;
                c.Ctrl = mid;
                c.End = toStage;
                c.Elapsed = -i * 0.045f;
                c.Duration = 0.68f;
                _flyingCoins.Add(c);
            }
        }

        private void HandleSkillBroadcast(FishingSkillBroadcast sk)
        {
            if (sk.PlayerId == devPlayerId)
            {
                _localCoins = sk.RemainingCoins;
                RefreshCannonHud();
                AdvanceOnboardingStep(skillUsed: true);
                if (sk.UsedBagItem)
                    SetStatus("已自动消耗背包仙符释放技能（免扣灵币）！");
            }
            if (sk.FrozenUntilMs > _frozenUntilMs) _frozenUntilMs = sk.FrozenUntilMs;
            if (sk.GuardUntilMs > 0 && sk.SeatIndex < 4)
            {
                _seatRigs[sk.SeatIndex].SetGuardUntil(sk.GuardUntilMs);
                if (sk.PlayerId == devPlayerId)
                {
                    _localGuardUntilMs = sk.GuardUntilMs;
                    if (_quickGuardBtnGo != null) _quickGuardBtnGo.SetActive(false);
                    _quickGuardTimer = 0f;
                }
            }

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
            if (_rootCanvasScaler != null && Screen.height > 0)
            {
                float targetMatch = ((float)Screen.width / Screen.height) < (16f / 9f - 0.01f) ? 0f : 1f;
                if (!Mathf.Approximately(_rootCanvasScaler.matchWidthOrHeight, targetMatch))
                    _rootCanvasScaler.matchWidthOrHeight = targetMatch;
            }
            if (!_ready || !_inTable) return;

            ulong nowMs = NowServerMs;
            float dt = Time.unscaledDeltaTime;

            if (_shakeTrauma > 0f && _worldShakeRoot != null)
            {
                _shakeTrauma = Mathf.Max(0f, _shakeTrauma - dt * 2.2f);
                float baseMaxPx = (_audio != null && _audio.ReduceFlashAndShake) ? 4.5f : 14f;
                float mag = baseMaxPx * (_shakeTrauma * _shakeTrauma);
                if (mag > 0.05f)
                {
                    float t = Time.unscaledTime;
                    _worldShakeRoot.anchoredPosition = new Vector2(
                        Mathf.Sin(t * 47f) * mag,
                        Mathf.Cos(t * 59f) * mag * 0.8f);
                }
                else
                {
                    _worldShakeRoot.anchoredPosition = Vector2.zero;
                }
            }

            if (!_offlineMode && _session != null && _session.FishingLink != null && _session.FishingLink.State == FishingLinkState.Verified)
            {
                _heartbeatTimer += dt;
                if (_heartbeatTimer >= 15f)
                {
                    _heartbeatTimer = 0f;
                    var hb = new FishingHeartbeatRequest
                    {
                        Seq = ++_heartbeatSeq,
                        ClientMs = (ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    };
                    try { _session.FishingLink.SendRoomMessage(FishingHeartbeatRequest.Descriptor.FullName, hb.ToByteArray()); } catch { }
                }
            }
            else
            {
                _heartbeatTimer = 0f;
            }

            if (_freezeOverlay != null)
            {
                bool shouldFreeze = _frozenUntilMs > nowMs;
                if (_freezeOverlay.gameObject.activeSelf != shouldFreeze)
                    _freezeOverlay.gameObject.SetActive(shouldFreeze);
            }

            bool fever = _localFeverUntilMs > nowMs;
            int feverTenths = fever ? Mathf.Max(0, (int)((_localFeverUntilMs - nowMs) / 100UL)) : -1;
            if (_feverBar != null && (fever != _lastFeverActive || _localSpiritEnergy != _lastFeverEnergy || feverTenths != _lastFeverTenths))
            {
                _lastFeverActive = fever;
                _lastFeverEnergy = _localSpiritEnergy;
                _lastFeverTenths = feverTenths;
                float energyRatio = fever ? 1f : Mathf.Clamp01(_localSpiritEnergy / 100f);
                string txt = fever ? $"仙炮狂暴！{feverTenths / 10.0:0.0}s" : $"仙气 {_localSpiritEnergy}/100";
                _feverBar.SetProgress(energyRatio, txt, fever);
                if (_tableTopProgressFill != null)
                    _tableTopProgressFill.fillAmount = energyRatio;
            }
            else if (_feverBar == null && _tableTopProgressFill != null)
            {
                _tableTopProgressFill.fillAmount = fever ? 1f : Mathf.Clamp01(_localSpiritEnergy / 100f);
            }

            for (int i = 0; i < 4; i++) _seatRigs[i].TickVisual(nowMs);
            _fishingRaceBar?.TickCountdown(nowMs);
            _tournamentHudBar?.TickCountdown(nowMs);
            _rotationHudBar?.TickCountdown(nowMs);
            _cloneVoteModal?.TickCountdown(nowMs);

            if (_quickGuardTimer > 0f)
            {
                _quickGuardTimer -= dt;
                if ((_quickGuardTimer <= 0f || _localGuardUntilMs > nowMs) && _quickGuardBtnGo != null)
                {
                    _quickGuardTimer = 0f;
                    _quickGuardBtnGo.SetActive(false);
                }
            }

            if (_bossShareBtnTimer > 0f)
            {
                _bossShareBtnTimer -= dt;
                if (_bossShareBtnTimer <= 0f && _bossShareBtnGo != null)
                    _bossShareBtnGo.SetActive(false);
            }

            bool bossExposedNow = _bossExposedUntilMs > nowMs;
            _expiredFishScratch.Clear();
            foreach (var kv in _fishes)
            {
                if (kv.Value.IsBoss) kv.Value.SetExposed(bossExposedNow);
                kv.Value.TickMotion(nowMs, _frozenUntilMs, dt);
                if (kv.Value.Expired) _expiredFishScratch.Add(kv.Key);
            }
            for (int i = 0; i < _expiredFishScratch.Count; i++)
            {
                ulong id = _expiredFishScratch[i];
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
            if (isLocal)
            {
                string swordSkin = GetActiveCosmeticForSlot("sword_skin");
                if (swordSkin == "cos_sword_ruyi_staff")
                {
                    img.color = new Color(1f, 0.88f, 0.38f, 1f);
                    SpawnPopup(Vector2.zero, "【齐天金箍棒】贯海出击！", BuyuUiToolkit.WarmGold, 28);
                }
                else if (swordSkin == "cos_sword_fire_spear")
                {
                    img.color = new Color(1f, 0.45f, 0.30f, 1f);
                    SpawnPopup(Vector2.zero, "【哪吒火尖枪】烈焰穿海！", new Color(1f, 0.52f, 0.32f), 28);
                }
                else if (swordSkin == "cos_sword_green_dragon")
                {
                    img.color = new Color(0.48f, 1f, 0.78f, 1f);
                    SpawnPopup(Vector2.zero, "【青龙偃月刀】破浪斩海！", new Color(0.48f, 1f, 0.78f), 28);
                }
            }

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
            AddScreenShake(0.85f);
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
            if (wheel.WinnerPlayerId == devPlayerId)
            {
                _localCoins = wheel.WinnerCoins;
                if (wheel.FeverUntilMs > _localFeverUntilMs) _localFeverUntilMs = wheel.FeverUntilMs;
                RefreshCannonHud();
            }

            // Sentinel WinSliceIndex == 255: Table Celebration Firework Red Packet (skip wheel spin!)
            if (wheel.WinSliceIndex != 255)
            {
                _audio?.PlayJackpot();
                // Multiplayer-v3 Item 3a: 3-layer centered 8-slice Spring Festival Fortune Wheel for all 4 seats!
                BuyuSpringFortuneWheelOverlay.Show(
                    _overlayRoot, _catalog,
                    wheel.WinnerName, wheel.WinSliceIndex, wheel.PrizeLabel,
                    wheel.RewardCoins, wheel.RewardShards,
                    onReveal: () => _audio?.PlayCoin());
            }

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
                _rotationHudBar?.SetDockedBelowOtherBar(false);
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
            _rotationHudBar?.SetDockedBelowOtherBar(true);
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
                    ReturnCoinToPool(c);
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
            Image img = null;
            while (_bulletPool.Count > 0 && img == null)
            {
                var candidate = _bulletPool.Pop();
                if (candidate != null) img = candidate;
            }
            if (img == null)
            {
                img = CreateImage(_bulletLayer, "Bullet");
            }
            else if (img.transform.parent != _bulletLayer)
            {
                img.transform.SetParent(_bulletLayer, false);
            }
            img.color = Color.white;
            img.sprite = BuyuArtLoader.LoadSprite(asset);
            img.rectTransform.pivot = new Vector2(asset.pivotX, 1f - asset.pivotY);
            img.rectTransform.sizeDelta = new Vector2(asset.displayWidth, asset.displayHeight);
            img.gameObject.SetActive(true);
            if (isLocal)
            {
                AdvanceOnboardingStep(shot: true);
                string bfx = GetActiveCosmeticForSlot("bullet_fx");
                if (bfx == "cos_fx_gold_ingot_rain") img.color = new Color(1f, 0.92f, 0.56f, 1f);
                else if (bfx == "cos_fx_jade_lightning") img.color = new Color(0.62f, 1f, 0.88f, 1f);
            }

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
                if (b.LifeRemaining <= 0f) { ReturnBulletToPool(b.Image); _bullets.RemoveAt(i); continue; }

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
                    ReturnBulletToPool(b.Image);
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
            BuyuClipPlayer player = null;
            while (_fxPool.Count > 0 && player == null)
            {
                var candidate = _fxPool.Pop();
                if (candidate != null) player = candidate;
            }
            if (player == null)
            {
                var go = new GameObject("FX_Pooled", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_fxLayer, false);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                player = go.AddComponent<BuyuClipPlayer>();
                player.Target = img;
            }
            var pRt = (RectTransform)player.transform;
            if (pRt.parent != _fxLayer) pRt.SetParent(_fxLayer, false);
            pRt.anchoredPosition = stagePos;
            pRt.localRotation = Quaternion.identity;
            pRt.localScale = Vector3.one;
            if (player.Target != null) player.Target.color = Color.white;
            player.gameObject.SetActive(true);
            player.SetClip(clip, autoPlay: true, onComplete: () =>
            {
                if (player == null) return;
                if (this == null || _fxPool.Count >= MaxFxPoolSize)
                {
                    Destroy(player.gameObject);
                    return;
                }
                player.gameObject.SetActive(false);
                _fxPool.Push(player);
            });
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
            if (_localCoinHudLabel != null) _localCoinHudLabel.text = $"{_localCoins:N0}";
        }

        private void SpawnPopup(Vector2 pos, string text, Color color, int fontSize)
        {
            Text lbl = null;
            while (_popupPool.Count > 0 && lbl == null)
            {
                var candidate = _popupPool.Pop();
                if (candidate != null) lbl = candidate;
            }
            if (lbl == null)
            {
                lbl = CreateLabel(_popupLayer, "Popup", text, fontSize, pos, new Vector2(640f, 54f));
                lbl.font = _catalog.DisplayFont;
                lbl.alignment = TextAnchor.MiddleCenter;
                BuyuUiToolkit.AddTextOutline(lbl, 0.88f);
            }
            else
            {
                if (lbl.transform.parent != _popupLayer) lbl.transform.SetParent(_popupLayer, false);
                lbl.rectTransform.anchoredPosition = pos;
                lbl.fontSize = fontSize;
                lbl.text = text;
                lbl.gameObject.SetActive(true);
            }
            lbl.color = color;
            _popups.Add(new FloatingPopup { Label = lbl, Remaining = 1.4f });
        }

        private void TickPopups(float dt)
        {
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                var p = _popups[i];
                p.Remaining -= dt;
                if (p.Remaining <= 0f) { ReturnPopupToPool(p.Label); _popups.RemoveAt(i); continue; }
                p.Label.rectTransform.anchoredPosition += new Vector2(0f, 58f * dt);
                var c = p.Label.color;
                c.a = Mathf.Clamp01(p.Remaining / 0.6f);
                p.Label.color = c;
            }
        }

        private void AddScreenShake(float traumaDelta)
        {
            _shakeTrauma = Mathf.Clamp01(Mathf.Max(_shakeTrauma, traumaDelta));
        }

        private void ReturnBulletToPool(Image img)
        {
            if (img == null) return;
            if (_bulletPool.Count >= MaxBulletPoolSize) { Destroy(img.gameObject); return; }
            img.gameObject.SetActive(false);
            _bulletPool.Push(img);
        }

        private void ReturnCoinToPool(FlyingCoin c)
        {
            if (c == null || c.Go == null) return;
            if (_coinPool.Count >= MaxCoinPoolSize) { Destroy(c.Go); return; }
            c.Player?.Pause();
            c.Go.SetActive(false);
            _coinPool.Push(c);
        }

        private void ReturnPopupToPool(Text lbl)
        {
            if (lbl == null) return;
            if (_popupPool.Count >= MaxPopupPoolSize) { Destroy(lbl.gameObject); return; }
            lbl.gameObject.SetActive(false);
            _popupPool.Push(lbl);
        }

        private void ClearTableEntities()
        {
            foreach (var kv in _fishes) if (kv.Value != null) Destroy(kv.Value.gameObject);
            _fishes.Clear();
            foreach (var b in _bullets) ReturnBulletToPool(b.Image);
            _bullets.Clear();
            foreach (var sw in _swords) if (sw.Image != null) Destroy(sw.Image.gameObject);
            _swords.Clear();
            foreach (var c in _flyingCoins) ReturnCoinToPool(c);
            _flyingCoins.Clear();
            foreach (var p in _popups) ReturnPopupToPool(p.Label);
            _popups.Clear();
            _shakeTrauma = 0f;
            if (_worldShakeRoot != null) _worldShakeRoot.anchoredPosition = Vector2.zero;
            _heartbeatTimer = 0f;
            _lastFeverEnergy = uint.MaxValue;
            _lastFeverTenths = -1;
            _lockedFishId = 0;
            _frozenUntilMs = 0;
            _localGuardUntilMs = 0;
            _localParryStreakStacks = 0;
            _quickGuardTimer = 0f;
            _localSwordReady = false;
            if (_fireSwordBtnGo != null) _fireSwordBtnGo.SetActive(false);
            if (_quickGuardBtnGo != null) _quickGuardBtnGo.SetActive(false);
            _factionBondBadge?.ApplyBond(null);
            _fishingRaceBar?.ApplyRaceState(null, 0);
            _rotationHudBar?.Hide();
            _activeRotationState = null;
            if (_cloneVoteModal != null)
            {
                Destroy(_cloneVoteModal.gameObject);
                _cloneVoteModal = null;
            }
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
            if (_tableStatusPillGo != null) _tableStatusPillGo.SetActive(!string.IsNullOrWhiteSpace(msg));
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
            lbl.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = lbl.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return lbl;
        }

        private static RectTransform CreateDynamicLayer(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            StretchFull(rt);
            return rt;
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

        private string GetActiveCosmeticForSlot(string slot)
        {
            if (_profile == null || string.IsNullOrEmpty(slot)) return null;
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (_profile.active_trial_list != null)
            {
                foreach (var tr in _profile.active_trial_list)
                    if (tr != null && tr.slot == slot && tr.expires_at_ms > nowMs)
                        return tr.cosmetic_id;
            }
            if (_profile.equipped_cosmetics != null && _profile.equipped_cosmetics.TryGetValue(slot, out var eq))
                return eq;
            return null;
        }

        private static string GetFestiveVoiceQuip(string emoteId, string fallback)
        {
            return emoteId switch
            {
                "focus-boss" => "此龙王与我有缘，众仙集火！",
                "ice-now"    => "大师兄快冰封，别让金鱼跑了！",
                "nice"       => "恭喜发财，全桌暴富！",
                "thanks"     => "多谢道友沾喜气，回头请喝仙茶！",
                "hold-on"    => "快开护持灵盾，准备振刀破绽！",
                _            => fallback,
            };
        }

        private void PlayCelebrationVisuals(string senderName, string bannerText)
        {
            _audio?.PlayCelebrationFireworks();
            AddScreenShake(0.55f);
            BuyuCelebrationBanner.Show(_popupLayer, _catalog, "icons/multiplayer-v3/table-red-packet",
                $"★ {senderName} 请全桌同乐 ★", bannerText, 3.4f);
            // Burst celebratory golden coins across the sea canvas
            SpawnFlyingCoins(new Vector2(-260f, 180f), new Vector2(260f, -140f), 8);
            SpawnFlyingCoins(new Vector2(260f, 180f), new Vector2(-260f, -140f), 8);
            SetStatus($"★ {senderName}：{bannerText}");
        }

        private void PlayOfflineCelebrationSpectacle(string celebrationId)
        {
            var cel = _monetizationCatalog?.table_celebrations?.Find(c => c.id == celebrationId);
            string text = cel != null ? cel.banner_text : "燃放【新春财神烟花】，请全桌道友抢招财红包！";
            long packetCoins = cel != null ? cel.teammate_packet_coins : 800;
            PlayCelebrationVisuals(devDisplayName, text);
            BuyuTableRedPacketPopup.Show(_popupLayer, _catalog, ++_offlineNextId, devDisplayName, packetCoins, 16f, ClaimTableRedPacket);
        }

        private void InitFirst60sOnboardingIfNeeded()
        {
            if (_onboardRibbonGo == null || PlayerPrefs.GetInt("buyu_onboard_v2_done", 0) != 0)
            {
                if (_onboardRibbonGo != null) _onboardRibbonGo.SetActive(false);
                return;
            }
            _onboardShotDone = false;
            _onboardSkillDone = false;
            _onboardCatchDone = false;
            RefreshOnboardingRibbon();
        }

        private void AdvanceOnboardingStep(bool shot = false, bool skillUsed = false, bool caught = false)
        {
            if (_onboardRibbonGo == null || !_onboardRibbonGo.activeSelf) return;
            if (shot) _onboardShotDone = true;
            if (skillUsed) _onboardSkillDone = true;
            if (caught) _onboardCatchDone = true;
            RefreshOnboardingRibbon();
        }

        private void RefreshOnboardingRibbon()
        {
            if (_onboardRibbonGo == null || _onboardRibbonLabel == null) return;
            if (_onboardShotDone && _onboardSkillDone && _onboardCatchDone)
            {
                PlayerPrefs.SetInt("buyu_onboard_v2_done", 1);
                PlayerPrefs.Save();
                _onboardRibbonGo.SetActive(false);
                SpawnPopup(new Vector2(0f, 120f), "★ 仙渔上手完成！0 氪公平 · 随时开黑畅玩 ★", BuyuUiToolkit.WarmGold, 26);
                return;
            }
            string s1 = _onboardShotDone ? "[✓]开炮蓄仙气" : "[1]点击海面开炮";
            string s2 = _onboardSkillDone ? "[✓]仙法/护持振刀" : "[2]放仙法或预警点【护持】振刀";
            string s3 = _onboardCatchDone ? "[✓]爆金斩鱼" : "[3]捕鱼爆金/拾贯海仙剑清屏";
            _onboardRibbonLabel.text = $"新手60秒破冰（0氪公平·绝无逼充）：{s1}  →  {s2}  →  {s3}";
            _onboardRibbonGo.SetActive(true);
        }

        private void ApplyRotationState(FishingRotationState rot, bool isSnapshot)
        {
            bool wasVoting = _activeRotationState != null && _activeRotationState.CloneVoting;
            _activeRotationState = rot;
            if (rot == null)
            {
                _rotationHudBar?.Hide();
                return;
            }
            _rotationHudBar?.ApplyState(rot, NowServerMs);

            if (!string.IsNullOrEmpty(rot.SummaryText))
            {
                string prefix = rot.Mode != RotationMode.None ? $"【{rot.ModeTitle}】" : $"【{rot.TideTitle}】";
                SetStatus($"{prefix}{rot.SummaryText}");
            }

            if (rot.Mode == RotationMode.CloneFrenzy && rot.CloneVoting)
            {
                if (_activeRoomId > 0 && _cloneVotePromptedRoomId != _activeRoomId && _cloneVotedRoomId != _activeRoomId)
                {
                    _cloneVotePromptedRoomId = _activeRoomId;
                    OpenCloneVoteModal();
                }
            }
            else if (wasVoting && !rot.CloneVoting)
            {
                if (_cloneVoteModal != null)
                {
                    Destroy(_cloneVoteModal.gameObject);
                    _cloneVoteModal = null;
                }
                _audio?.PlayJackpot();
                SpawnPopup(new Vector2(0f, 120f), $"★ {rot.SummaryText} ★", BuyuUiToolkit.WarmGold, 26);
            }
            else if (!isSnapshot && rot.Mode == RotationMode.PolarityTide)
            {
                SpawnPopup(new Vector2(0f, 110f), rot.ActivePolarity == 2 ? "☽ 阴潮开启：大鱼/Boss 2×！" : "☀ 阳潮开启：小鱼群 2×！", BuyuUiToolkit.WarmGold, 25);
            }
        }

        private void OpenCloneVoteModal()
        {
            if (_activeRotationState == null || _activeRotationState.Mode != RotationMode.CloneFrenzy || !_activeRotationState.CloneVoting)
            {
                SetStatus("当前不在万炮同源 10 秒暗投阶段");
                return;
            }
            if (_cloneVoteModal != null)
            {
                Destroy(_cloneVoteModal.gameObject);
                _cloneVoteModal = null;
            }
            _cloneVoteModal = BuyuCloneVoteModal.Show(
                _overlayRoot, _catalog,
                _activeRotationState.CloneVoteEndsMs > 0 ? _activeRotationState.CloneVoteEndsMs : NowServerMs + 10000UL,
                _localCannonId,
                onSubmitVote: (cannonId, skill) =>
                {
                    _cloneVoteModal = null;
                    _cloneVotedRoomId = _activeRoomId;
                    if (_session.FishingLink.State == FishingLinkState.Verified)
                    {
                        var req = new FishingCloneVoteRequest { CannonId = cannonId, Skill = skill };
                        _session.FishingLink.SendRoomMessage(FishingCloneVoteRequest.Descriptor.FullName, req.ToByteArray());
                        SetStatus("已提交万炮同源暗投！等待同桌道友或倒计时结束即刻全桌镜像生效...");
                    }
                },
                onDismiss: () => _cloneVoteModal = null);
        }

#if UNITY_EDITOR
        /// <summary>Editor-only visual audit helper to inspect Start, Lobby, Table (populated multiplayer HUD), and Modal screens.</summary>
        public bool IsVisualAuditReady => _ready;
        public void VisualAuditShowStart() => ShowStartScreen();
        public void VisualAuditShowLobby() => ShowLobby();
        public void VisualAuditOpenShopModal() => _panels?.OpenShopPanel("cosmetics");
        public void VisualAuditOpenEncyclopediaModal() => _panels?.OpenEncyclopediaPanel();
        public void VisualAuditOpenRotationModal() => _panels?.OpenRotationAndSealPanel();
        public void VisualAuditOpenRoomsModal() => _panels?.OpenRoomsPanel(DomainSeaZone.ShallowShores);
        public void VisualAuditOpenThemeModal() => _panels?.OpenTableThemeSwitcherModal(1001UL);
        public void VisualAuditOpenCloneVoteModal()
        {
            _activeRotationState = new FishingRotationState
            {
                Mode = RotationMode.CloneFrenzy,
                ModeTitle = "万炮同源 · 克隆狂欢",
                TideTitle = "金潮 · 锋芒周",
                CloneVoting = true,
                CloneVoteEndsMs = NowServerMs + 9000UL,
                CloneVoteCount = 2,
                SummaryText = "万炮同源暗投中（2 票）· 选出本桌统一仙炮与急律仙法",
            };
            OpenCloneVoteModal();
        }
        public void VisualAuditCloseModals()
        {
            _panels?.CloseAll();
            if (_cloneVoteModal != null)
            {
                Destroy(_cloneVoteModal.gameObject);
                _cloneVoteModal = null;
            }
        }

        public void VisualAuditShowPopulatedTable()
        {
            _offlineMode = true;
            _activeRoomId = 1001;
            _inPrivateRoom = true;
            _currentSea = DomainSeaZone.ShallowShores;
            _localSeatIndex = 0;
            _localCannonId = 1;
            _localBet = 2;
            _localCoins = 23850;
            _localSpiritEnergy = 98;
            OpenTableBackdrop(DomainSeaZone.ShallowShores);

            for (int i = 0; i < 4; i++) _seatRigs[i].SetVacant();
            _seatRigs[0].ApplySeatState(devPlayerId, "青云渔仙", 0, 1, 2, 23850, 72f, true, true, 0);
            _seatRigs[1].ApplySeatState(20002, "天蓬招财君", 13, 2, 2, 18640, 122f, false, true, 0);
            _seatRigs[2].ApplySeatState(20003, "风火小哪吒", 14, 5, 1, 14920, -52f, false, true, 0);

            UpdateBountyBanner(new TableBountyInfo { TargetName = "海马", RewardShards = 3, RewardShells = 5 });
            ApplyFactionBond(new FactionBondInfo
            {
                BondType = FactionBondType.FactionBondJourneyWest,
                Title = "齐天闹海",
                MemberCount = 2,
                BonusDesc = "连锁/灵爆收益 +15% · 灵贝掉落 +1",
            }, false);
            ApplySharedRoomTheme("cos_room_spring_banquet", "青云渔仙");

            var race = new FishingRaceState
            {
                Active = true,
                EndsAtMs = NowServerMs + 52000UL,
                LeaderSeatIndex = 0,
            };
            race.Scores.Add(26580);
            race.Scores.Add(18060);
            race.Scores.Add(9300);
            race.Scores.Add(0);
            ApplyRaceState(race, false);

            ApplyRotationState(new FishingRotationState
            {
                Mode = RotationMode.PolarityTide,
                ModeTitle = "阴阳潮汐 · 倍率易势",
                TideTitle = "金潮 · 锋芒周",
                ActivePolarity = 2,
                NextPhaseAtMs = NowServerMs + 22000UL,
                SummaryText = "阴潮易势：大鱼/Boss 收益 2× 且穿甲 +25%",
            }, isSnapshot: true);

            SpawnOfflineWave(7);
            SpawnFishFromProto(new FishEntityInfo
            {
                FishId = ++_offlineNextId, SpeciesIndex = 34, ActorId = "34-jinlongli",
                SpawnTimeMs = NowServerMs - 6000UL, DurationMs = 16000,
                Multiplier = 100, IsBoss = true, MaxHp = 1200, CurHp = 1128,
                StartX = -400f, StartY = -30f, CtrlX = 0f, CtrlY = 10f, EndX = 400f, EndY = -20f,
            });
            RefreshCannonHud();
            SetStatus("私密桌 #1001 · 青澜浅海 · 【金潮 · 锋芒周】阴潮易势：大鱼/Boss 收益 2×");
        }
#endif
    }
}
