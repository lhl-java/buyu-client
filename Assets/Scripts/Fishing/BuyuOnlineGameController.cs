using System;
using System.Collections;
using System.Collections.Generic;
using Buyu;
using BuyuClient.Art;
using BuyuClient.Audio;
using BuyuClient.Net;
using BuyuClient.Platform;
using BuyuClient.Proto.Fishing;
using BuyuClient.Theme;
using BuyuClient.UI;
using Google.Protobuf;
using TMPro;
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
            public TextMeshProUGUI TmpLabel;
            public float Remaining;
        }

        private sealed class AmbientSeaMote
        {
            public RectTransform Rect;
            public Image Img;
            public float SpeedY;
            public float Phase;
            public float BaseX;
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
        private Image _loadingBgImage;
        private Image _loadingFill;
        private Text _loadingLabel;
        private Text _loadingPercentLabel;
        private Text _loadingTipLabel;
        private GameObject _lobbyRoot;
        private GameObject _tableRoot;
        private Image _startHarborBg;
        private Image _lobbyHarborBg;
        private Image _lobbyProfileImg;
        private Image _lobbyNavDockImg;
        private readonly List<RectTransform> _lobbySeaCardRoots = new();
        private readonly List<Image> _lobbySeaCardShells = new();
        private readonly List<Image> _lobbyTopPillsAndMedallions = new();
        private readonly List<RectTransform> _lobbyDockButtons = new();
        private readonly List<RectTransform> _lobbyDockLabels = new();
        private Image _tableTopHeaderImg;
        private Image _tableBottomDockImg;
        private Image _tableRightDockImg;
        private RectTransform _tableSafeHudRt;
        private BuyuCoopResonanceHudWidget _coopResonanceWidget;
        private BuyuInteractiveTutorialOverlay _tutorialOverlay;
        private RectTransform _workshopModal;
        private uint _coopResonancePct;
        private bool _inBlitz90s;
        private float _blitzTimerSec;
        private BlitzSettleResultDto _lastBlitzResult;
        private bool _forceReplayTutorialNextTable;

        private RectTransform _stageRect;
        private RectTransform _worldShakeRoot;
        private RectTransform _fishLayer;
        private RectTransform _bulletLayer;
        private RectTransform _fxLayer;
        private RectTransform _seatLayer;
        private RectTransform _popupLayer;

        private Image _seaBackdrop;
        private Material _seaWaterMat;
        private readonly List<AmbientSeaMote> _ambientMotes = new();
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
        private GameObject _fireLaserBtnGo;
        private GameObject _roguePerkPillGo;
        private Text _roguePerkLabel;
        private BuyuRogueDraftModal _rogueDraftModal;
        private BuyuBonusEggModal _bonusEggModal;
        private bool _localLaserReady;
        private readonly List<string> _activeRoguePerkTitles = new();
        private float _hitstopTimer;
        private GameObject _quickGuardBtnGo;
        private float _quickGuardTimer;
        private ulong _localGuardUntilMs;
        private uint _localParryStreakStacks;
        private GameObject _bossShareBtnGo;
        private float _bossShareBtnTimer;
        private string _lastBossShareTitle;
        private FishingBossSettleBroadcast _lastBossShareData;
        private ulong _bossExposedUntilMs;
        private Text _bountyLabel;
        private Text _lobbyStatusLabel;
        private GameObject _lobbyStatusPillGo;
        private Text _lobbyCoinsLabel;
        private Image _lobbyProgressFill;
        private Text _lobbyJadeLabel;
        private Text _lobbyShardsLabel;
        private Image _lobbyPortraitFrameImg;
        private Image _lobbyPortraitImg;
        private Text _lobbyNameLabel;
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
        private readonly Stack<TextMeshProUGUI> _tmpPopupPool = new();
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
        private ICityPackageGate _cityGate;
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
            _catalog = new BuyuArtCatalog();
            BuildLoadingUI();

            if (CityPackageGate.Settings != null)
            {
                _cityGate = new CityPackageGate(_overlayRoot, _catalog,
                    (p, text) => SetLoadingProgress(p, text, "首次进入仙港需要下载主城资源"));
                yield return _cityGate.Ensure(BuyuThemeManager.Instance.ActiveTheme, CityPackageGate.Harbor, null);
            }
            else
            {
#if !UNITY_EDITOR
            // Tier 1 boot preload: Core UI, Harbor, Icons, Portraits, Cannons & VFX first (6-way parallel)
            // so WebGL & WeChat Mini-Game boot into the Harbor swiftly without blocking on all 36 fish species.
            var db = _catalog.Database;
            var corePaths = CollectCoreBootArtPaths(db);
            yield return BuyuArtLoader.PreloadRuntimeAssetsAsync(corePaths, p =>
            {
                SetLoadingProgress(p, "正在进入仙港", "合理使用追踪与冰封，可优先捕捉高倍灵鱼。");
            });
#else
            SetLoadingProgress(0.68f, "正在进入渔场", "合理使用锁定，可优先捕捉目标鱼。");
            yield return null;
#endif
            }
            if (_loadingRoot != null) _loadingRoot.SetActive(false);
#if BUYU_PACKAGED_WEBGL
            // The download dialog shares the progress fill, but never the full-screen loading shell.
            Destroy(_loadingRoot);
            BuyuArtLoader.ReleaseExclusive(_catalog.GetAsset(BuyuArtCatalog.V4LoadingShellEmpty).file);
#endif

            _panels = new BuyuMetaPanelsController(
                this, _overlayRoot, _catalog, _metaApi, _session.Gateway,
                () => _profile, ApplyProfileDto, () => _shopCatalog, () => _monetizationCatalog, () => _tournamentCatalog,
                (sea, rid) => EnterSeaOnline(sea, rid),
                cupId => EnterTournamentOnline(cupId),
                () => _preferWsOnNative, v => _preferWsOnNative = v, SetStatus)
            {
                CityGate = _cityGate,
                GetCurrentSeaId = () => _inTable ? (int)_currentSea : CityPackageGate.Harbor,
                RequestTheme = RequestTheme,
                RequestOrientation = (next, apply) =>
                {
                    if (_cityGate == null) apply();
                    else if (!_cityGate.Busy) StartCoroutine(_cityGate.EnsureOrientation(next, apply));
                },
                RequestFeature = (feature, open) =>
                {
                    if (_cityGate == null || _cityGate.HasFeature(feature)) return false;
                    if (!_cityGate.Busy) StartCoroutine(_cityGate.EnsureFeature(feature, open));
                    return true;
                },
                GetRotationCatalog = () => _rotationCatalog,
                EnterRotationModeOnline = rotMode => EnterSeaOnline(_currentSea, 0, rotMode),
                CreatePrivateRoomOnline = (sea, allowBots) => EnterSeaOnline(sea, 0, 0, privateRoom: true, allowBots: allowBots),
                ApplyOfflineTableTheme = themeId => ApplySharedRoomTheme(themeId, devDisplayName),
                GetActiveRoomId = () => _activeRoomId,
                TriggerOfflineCelebration = PlayOfflineCelebrationSpectacle,
                OnOpenWorkshopAndBlitzHub = OpenWorkshopAndBlitzModal,
                OnReplayInteractiveTutorial = () =>
                {
                    if (_inTable && _tableSafeHudRt != null)
                        AttachOrRefreshTutorialOverlay(forceReplay: true);
                    else
                        StartCoroutine(EnsureSeaArtPreloaded(DomainSeaZone.ShallowShores, () =>
                        {
                            _forceReplayTutorialNextTable = true;
                            EnterSeaOfflineCore(DomainSeaZone.ShallowShores);
                        }));
                },
            };

            BuyuThemeManager.Instance.OnThemeOrOrientationChanged += HandleThemeOrOrientationChanged;
            BuildStartUI();
            BuildLobbyUI();
            if (_cityGate == null) BuildTableUI();
            ApplyActiveThemeAndOrientation(BuyuThemeManager.Instance.ActiveTheme, BuyuThemeManager.Instance.ActiveOrientation);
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
            if (_portraitPending) return;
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
            string petId = GetActiveCosmeticForSlot("companion_pet") ?? "cos_pet_default_xuangui";
            if (_seatRigs[_localSeatIndex] != null)
                _seatRigs[_localSeatIndex].SetCompanionPetCosmetic(petId);
            RefreshLobbyHud();
            RefreshCannonHud();
        }

        private static List<string> CollectCoreBootArtPaths(ArtDatabase db)
        {
            var list = new List<string>(420);
            string activeTheme = BuyuThemeManager.Instance.ActiveThemeKey;
            bool singleTheme = BuyuThemeManager.Instance.IsSingleThemeLocked;
            string orientFilter = "";
#if GAME_ORIENTATION_LANDSCAPE && !GAME_ORIENTATION_BOTH
            orientFilter = "landscape";
#elif GAME_ORIENTATION_PORTRAIT && !GAME_ORIENTATION_BOTH
            orientFilter = "portrait";
#endif
            if (db.assets != null)
            {
                foreach (var a in db.assets)
                {
                    if (a == null || string.IsNullOrEmpty(a.file)) continue;
                    if (singleTheme && a.file.StartsWith("assets/themes/", StringComparison.Ordinal) &&
                        !a.file.StartsWith($"assets/themes/{activeTheme}/", StringComparison.Ordinal) &&
                        !a.file.StartsWith("assets/themes/shared/", StringComparison.Ordinal))
                        continue;
                    if (orientFilter == "landscape" && a.file.Contains("/ui/portrait/", StringComparison.Ordinal))
                        continue;
                    if (orientFilter == "portrait" && a.file.Contains("/ui/landscape/modal-shell", StringComparison.Ordinal))
                        continue;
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

        private void RequestTheme(ThemeId next, Action then)
        {
            var manager = BuyuThemeManager.Instance;
            if (manager.IsSingleThemeLocked || _cityGate?.Busy == true) return;
            void Apply()
            {
                string previous = manager.ActiveThemeKey;
                manager.SetTheme(next);
                then?.Invoke();
                BuyuArtLoader.ReleaseTheme(previous);
                BuyuSpriteAtlasRegistry.ReleaseTheme(previous);
                Resources.UnloadUnusedAssets();
            }
            if (_cityGate == null) Apply();
            else StartCoroutine(_cityGate.Ensure(next, _inTable ? (int)_currentSea : CityPackageGate.Harbor, Apply));
        }

        private IEnumerator EnsureSeaArtPreloaded(DomainSeaZone sea, Action onReady, Action onCancel = null)
        {
            if (_cityGate != null)
            {
                yield return _cityGate.Ensure(BuyuThemeManager.Instance.ActiveTheme, (int)sea, onReady, onCancel);
                yield break;
            }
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
            BuyuThemeManager.Instance.OnThemeOrOrientationChanged -= HandleThemeOrOrientationChanged;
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
            // Xuanming V2 1:1 Loading Screen (loading-shell-empty 1920x1080 + exact layout.json sockets + bundled LXGWWenKaiLite, ZERO LegacyRuntime.ttf!)
            var lv4 = BuyuUiFidelityV4Layout.Load().loadingScreenV4;
            _loadingRoot = new GameObject("LoadingScreen", typeof(RectTransform));
            _loadingRoot.transform.SetParent(_canvasRoot, false);
            _loadingRoot.transform.SetAsFirstSibling();
            var rootRt = _loadingRoot.GetComponent<RectTransform>();
            StretchFull(rootRt);

            var stageGo = new GameObject("LoadingStage1920x1080", typeof(RectTransform), typeof(Image));
            stageGo.transform.SetParent(rootRt, false);
            _loadingBgImage = stageGo.GetComponent<Image>();
            _loadingBgImage.raycastTarget = false;
            var stageRt = _loadingBgImage.rectTransform;
            stageRt.anchorMin = stageRt.anchorMax = new Vector2(0.5f, 0.5f);
            stageRt.sizeDelta = new Vector2(lv4.size[0], lv4.size[1]);
            try
            {
                if (_catalog != null && _catalog.HasAsset(BuyuArtCatalog.V4LoadingShellEmpty))
                {
                    _loadingBgImage.sprite = _catalog.LoadSprite(BuyuArtCatalog.V4LoadingShellEmpty);
                    _loadingBgImage.color = Color.white;
                }
                else
                {
                    _loadingBgImage.color = new Color(0.06f, 0.22f, 0.24f, 1f);
                }
            }
            catch
            {
                _loadingBgImage.color = new Color(0.06f, 0.22f, 0.24f, 1f);
            }

            // Live horizontal jade progress fill strictly inside recessed bronze trough socket
            var fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(stageRt, false);
            _loadingFill = fillGo.GetComponent<Image>();
            _loadingFill.raycastTarget = false;
            try
            {
                if (_catalog != null && _catalog.HasAsset("ui/hud/progress-fill"))
                    _loadingFill.sprite = _catalog.LoadSprite("ui/hud/progress-fill");
            }
            catch { }
            _loadingFill.color = _loadingFill.sprite != null ? Color.white : new Color(0.24f, 0.72f, 0.48f, 1f);
            _loadingFill.type = Image.Type.Filled;
            _loadingFill.fillMethod = Image.FillMethod.Horizontal;
            _loadingFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _loadingFill.fillAmount = 0.68f;
            BuyuUiToolkit.PlaceTopLeftRect(_loadingFill.rectTransform, lv4.progressTrackRect);

            Font dispFont = _catalog != null ? _catalog.DisplayFont : BuyuArtLoader.LoadFont(BuyuArtLoader.DefaultDisplayFontFile);
            Font bodyFont = _catalog != null ? _catalog.PrimaryFont : dispFont;

            _loadingLabel = BuyuUiToolkit.CreateText(stageRt, "LoadingTitle", dispFont, "正在进入渔场", 42, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 22);
            BuyuUiToolkit.AddTextOutline(_loadingLabel, 0.85f);
            BuyuUiToolkit.PlaceTopLeftRect(_loadingLabel.rectTransform, lv4.titlePlaqueRect);

            _loadingPercentLabel = BuyuUiToolkit.CreateText(stageRt, "LoadingPercent", dispFont, "68%", 28, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextOutline(_loadingPercentLabel, 0.82f);
            BuyuUiToolkit.PlaceTopLeftRect(_loadingPercentLabel.rectTransform, lv4.percentRect);

            _loadingTipLabel = BuyuUiToolkit.CreateText(stageRt, "LoadingTip", bodyFont, "合理使用锁定，可优先捕捉目标鱼。", 22, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 14);
            BuyuUiToolkit.PlaceTopLeftRect(_loadingTipLabel.rectTransform, lv4.tipRect);
        }

        private void SetLoadingProgress(float progress01, string title = null, string tip = null)
        {
            float p = Mathf.Clamp01(progress01);
            if (_loadingFill != null) _loadingFill.fillAmount = p;
            if (_loadingPercentLabel != null) _loadingPercentLabel.text = $"{Mathf.RoundToInt(p * 100f)}%";
            if (!string.IsNullOrEmpty(title) && _loadingLabel != null) _loadingLabel.text = title;
            if (!string.IsNullOrEmpty(tip) && _loadingTipLabel != null) _loadingTipLabel.text = tip;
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
            _startHarborBg = bg;

            var safe = new GameObject("StartSafe", typeof(RectTransform), typeof(BuyuSafeAreaFitter));
            safe.transform.SetParent(_startRoot.transform, false);
            var safeRt = safe.GetComponent<RectTransform>();
            StretchFull(safeRt);

            // Clean 1:1 Start Screen matching 01-start.png: heroic carved title, grounded giant DaoChild on pier,
            // iconic sculpted emerald koi CTA plaque + twin icon secondary buttons (zero flat dark bottom strip!)
            var logo = CreateImage(safeRt, "BrandLogo");
            logo.sprite = _catalog.LoadSprite(_catalog.Database.logoAssetId);
            logo.preserveAspect = true;
            logo.rectTransform.anchorMin = logo.rectTransform.anchorMax = new Vector2(0.47f, 0.72f);
            logo.rectTransform.sizeDelta = new Vector2(820f, 410f);

            var guideGo = new GameObject("StartDaoChild", typeof(RectTransform), typeof(Image));
            guideGo.transform.SetParent(safeRt, false);
            var guideImg = guideGo.GetComponent<Image>();
            guideImg.raycastTarget = false;
            guideImg.rectTransform.anchorMin = guideImg.rectTransform.anchorMax = new Vector2(0.79f, 0.085f);
            guideImg.rectTransform.localScale = Vector3.one * 1.96f;
            var clipPlayer = guideGo.AddComponent<BuyuClipPlayer>();
            clipPlayer.Target = guideImg;
            clipPlayer.SetClip(_catalog.GetClip("dao-child/celebrate"), autoPlay: true);

            // 1:1 Hero Emerald Start Plaque (v6/start-play-plaque with sculpted golden koi & tassels)
            if (_catalog.HasAsset(BuyuArtCatalog.V6StartPlayPlaque))
            {
                var startBtnGo = new GameObject("StartPlayHeroBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                startBtnGo.transform.SetParent(safeRt, false);
                var sImg = startBtnGo.GetComponent<Image>();
                sImg.sprite = _catalog.LoadSprite(BuyuArtCatalog.V6StartPlayPlaque);
                sImg.preserveAspect = true;
                var sRt = sImg.rectTransform;
                sRt.anchorMin = sRt.anchorMax = new Vector2(0.47f, 0.305f);
                sRt.sizeDelta = new Vector2(540f, 152f);

                var sLbl = BuyuUiToolkit.CreateText(sRt, "StartLabel", _catalog.DisplayFont, "开始捕鱼", 42, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
                BuyuUiToolkit.AddTextOutline(sLbl, 0.90f);
                sLbl.rectTransform.anchorMin = new Vector2(0.26f, 0.14f);
                sLbl.rectTransform.anchorMax = new Vector2(0.88f, 0.86f);
                sLbl.rectTransform.offsetMin = sLbl.rectTransform.offsetMax = Vector2.zero;

                startBtnGo.GetComponent<Button>().onClick.AddListener(ShowLobby);
            }
            else
            {
                BuyuUiToolkit.CreateRegisteredButton(safeRt, _catalog, "primary", "开始捕鱼",
                    new Vector2(0.47f, 0.305f), Vector2.zero, ShowLobby, 1.32f);
            }

            // Twin sculpted secondary buttons with crisp icons matching 01-start.png ("公告" / "设置")
            var annCtrl = BuyuUiToolkit.CreateRegisteredButton(safeRt, _catalog, "secondary", "    公 告",
                new Vector2(0.37f, 0.145f), Vector2.zero, () =>
                    BuyuUiToolkit.ShowRewardPopup(_overlayRoot, _catalog, "仙港公告", "全 5 端多人联机捕鱼现已开放！不肝不氪、随时畅玩，含一网打尽鱼潮、青龙激光炮、肉鸽免费三选一与龙宫金蛋彩蛋！"), 1.00f);
            var annIc = CreateImage(annCtrl.transform, "AnnIcon");
            annIc.sprite = _catalog.LoadSprite("icons/mail");
            annIc.preserveAspect = true;
            annIc.rectTransform.anchorMin = annIc.rectTransform.anchorMax = new Vector2(0.24f, 0.5f);
            annIc.rectTransform.sizeDelta = new Vector2(40f, 40f);

            var setCtrl = BuyuUiToolkit.CreateRegisteredButton(safeRt, _catalog, "secondary", "    设 置",
                new Vector2(0.57f, 0.145f), Vector2.zero, () => _panels.OpenSettingsPanel(false), 1.00f);
            var setIc = CreateImage(setCtrl.transform, "SetIcon");
            setIc.sprite = _catalog.LoadSprite("icons/settings");
            setIc.preserveAspect = true;
            setIc.rectTransform.anchorMin = setIc.rectTransform.anchorMax = new Vector2(0.24f, 0.5f);
            setIc.rectTransform.sizeDelta = new Vector2(40f, 40f);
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
            _lobbyHarborBg = harborBg;

            var lobbySafe = new GameObject("LobbySafeHud", typeof(RectTransform), typeof(BuyuSafeAreaFitter));
            lobbySafe.transform.SetParent(_lobbyRoot.transform, false);
            var lobbySafeRt = lobbySafe.GetComponent<RectTransform>();
            StretchFull(lobbySafeRt);

            var v3 = BuyuUiFidelityV3Layout.Load();

            // 1) Top-Left 1:1 Sculpted Profile Scroll (lobby-profile-scroll 486x120, scale = 1.000)
            var ps = v3.lobbyProfileScroll;
            var profGo = new GameObject("ProfileScroll", typeof(RectTransform), typeof(Image), typeof(Button));
            profGo.transform.SetParent(lobbySafeRt, false);
            var profImg = profGo.GetComponent<Image>();
            profImg.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3LobbyProfileScroll);
            profImg.type = Image.Type.Simple;
            _lobbyProfileImg = profImg;
            var profRt = profImg.rectTransform;
            profRt.anchorMin = profRt.anchorMax = new Vector2(0f, 1f);
            profRt.pivot = new Vector2(0f, 1f);
            profRt.anchoredPosition = new Vector2(28f, -14f);
            profRt.sizeDelta = new Vector2(ps.size[0], ps.size[1]);
            profGo.GetComponent<Button>().onClick.AddListener(() => _panels.OpenProfilePanel());

            var avatarSlotGo = new GameObject("PlayerPortraitSocket", typeof(RectTransform));
            avatarSlotGo.transform.SetParent(profRt, false);
            var avatarSlotRt = avatarSlotGo.GetComponent<RectTransform>();
            BuyuUiToolkit.PlaceTopLeftRect(avatarSlotRt, ps.avatarSocket);

            _lobbyPortraitImg = CreateImage(avatarSlotRt, "PlayerPortrait");
            _lobbyPortraitImg.preserveAspect = true;
            _lobbyPortraitImg.rectTransform.anchorMin = _lobbyPortraitImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _lobbyPortraitImg.rectTransform.anchoredPosition = Vector2.zero;
            _lobbyPortraitImg.rectTransform.sizeDelta = new Vector2(68f, 68f);

            _lobbyPortraitFrameImg = CreateImage(avatarSlotRt, "PlayerPortraitFrame");
            _lobbyPortraitFrameImg.preserveAspect = true;
            _lobbyPortraitFrameImg.rectTransform.anchorMin = _lobbyPortraitFrameImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _lobbyPortraitFrameImg.rectTransform.anchoredPosition = Vector2.zero;
            _lobbyPortraitFrameImg.rectTransform.sizeDelta = new Vector2(88f, 88f);
            _lobbyPortraitFrameImg.gameObject.SetActive(false);

            // Clear right of the baked golden portrait medallion rim (x >= 166)
            int textStartX = Mathf.Max(ps.nameRect[0], 166);
            int textWidth = Mathf.Min(ps.nameRect[2], 442 - textStartX);
            _lobbyNameLabel = BuyuUiToolkit.CreateText(profRt, "PlayerName", _catalog.DisplayFont, "", 21, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 14);
            BuyuUiToolkit.PlaceTopLeftRect(_lobbyNameLabel.rectTransform, new[] { textStartX, 24, textWidth, 32 });

            var lobbyCoinIc = CreateImage(profRt, "CoinMiniIcon");
            lobbyCoinIc.sprite = _catalog.LoadSprite("icons/coin");
            lobbyCoinIc.preserveAspect = true;
            lobbyCoinIc.rectTransform.anchorMin = lobbyCoinIc.rectTransform.anchorMax = new Vector2(0f, 1f);
            lobbyCoinIc.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            lobbyCoinIc.rectTransform.anchoredPosition = new Vector2(textStartX + 12f, -71f);
            lobbyCoinIc.rectTransform.sizeDelta = new Vector2(22f, 22f);

            _lobbyCoinsLabel = BuyuUiToolkit.CreateText(profRt, "LobbyCoins", _catalog.PrimaryFont, "", 18, BuyuUiToolkit.InkAmber, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
            BuyuUiToolkit.PlaceTopLeftRect(_lobbyCoinsLabel.rectTransform, new[] { textStartX + 28, 58, textWidth - 28, 26 });

            // Fill directly inside the recessed progress trough baked into V3LobbyProfileScroll (zero double track)
            _lobbyProgressFill = CreateImage(profRt, "ProfileProgressFill");
            _lobbyProgressFill.sprite = _catalog.LoadSprite("ui/hud/progress-fill");
            _lobbyProgressFill.type = Image.Type.Filled;
            _lobbyProgressFill.fillMethod = Image.FillMethod.Horizontal;
            _lobbyProgressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _lobbyProgressFill.fillAmount = 0.65f;
            BuyuUiToolkit.PlaceTopLeftRect(_lobbyProgressFill.rectTransform, new[] { textStartX + 2, 85, 232, 10 });

            // 2) Top-Right Currency Pills + Sculpted Circular Quick Medallions (including V6 6-Char Workshop & 90s Blitz Hub!)
            _lobbyJadeLabel = CreateLobbyV3CurrencyPill(lobbySafeRt, "icons/jade", "灵玉", new Vector2(-842f, -28f), () => _panels.OpenShopPanel("supplies"));
            _lobbyShardsLabel = CreateLobbyV3CurrencyPill(lobbySafeRt, "icons/jade-shard", "碎片", new Vector2(-600f, -28f), () => _panels.OpenBagPanel());
            CreateLobbyTopMedallion(lobbySafeRt, "LobbyTopWorkshop", BuyuArtCatalog.AbilityDaShengShenTong, "工坊爽局", new Vector2(-492f, -14f), OpenWorkshopAndBlitzModal);
            CreateLobbyTopMedallion(lobbySafeRt, "LobbyTopTournament", BuyuArtCatalog.IconTournamentCup, "大奖赛", new Vector2(-398f, -14f), () => _panels.OpenTournamentPanel(false));
            CreateLobbyTopMedallion(lobbySafeRt, "LobbyTopRotation", "icons/shell", "周轮换", new Vector2(-304f, -14f), () => _panels.OpenRotationAndSealPanel());
            CreateLobbyTopMedallion(lobbySafeRt, "LobbyTopRooms", "icons/friend", "开黑房", new Vector2(-210f, -14f), () => _panels.OpenRoomsPanel(DomainSeaZone.ShallowShores));
            CreateLobbyTopMedallion(lobbySafeRt, "LobbyTopMail", "icons/mail", "邮件", new Vector2(-116f, -14f), () => _panels.OpenMailPanel());
            CreateLobbyTopMedallion(lobbySafeRt, "LobbyTopSettings", "icons/settings", "设置", new Vector2(-22f, -14f), () => _panels.OpenSettingsPanel(false));

            // 3) Subtle Top-Center Transient Status Pill (hidden by default so Lobby stays pure like 03-lobby.png)
            var lobbyStatusPill = CreateImage(lobbySafeRt, "LobbyStatusPill");
            lobbyStatusPill.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade);
            BuyuUiToolkit.ApplySlicedHeightScale(lobbyStatusPill, 32f);
            lobbyStatusPill.color = new Color(1f, 1f, 1f, 0.88f);
            lobbyStatusPill.rectTransform.anchorMin = lobbyStatusPill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            lobbyStatusPill.rectTransform.pivot = new Vector2(0.5f, 1f);
            lobbyStatusPill.rectTransform.anchoredPosition = new Vector2(0f, -44f);
            lobbyStatusPill.rectTransform.sizeDelta = new Vector2(620f, 32f);
            _lobbyStatusPillGo = lobbyStatusPill.gameObject;

            _lobbyStatusLabel = BuyuUiToolkit.CreateText(lobbyStatusPill.rectTransform, "LobbyStatus", _catalog.PrimaryFont,
                "", 15, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 11);
            BuyuUiToolkit.AddTextShadow(_lobbyStatusLabel, 0.80f);
            _lobbyStatusLabel.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
            _lobbyStatusLabel.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            _lobbyStatusLabel.rectTransform.offsetMin = _lobbyStatusLabel.rectTransform.offsetMax = Vector2.zero;
            _lobbyStatusPillGo.SetActive(false);

            // 4) 4 Symmetrical 1:1 Full-Bleed Portrait Sea Zone Cards (lobby-sea-card-frame 380x588, scale = 1.000)
            var seas = _catalog.PlayableSeas;
            var cf = v3.lobbySeaCardFrame;
            float[] cardOffsetX = { -630f, -210f, 210f, 630f };
            for (int i = 0; i < seas.Count; i++)
            {
                var spec = seas[i];
                var cardRootGo = new GameObject($"SeaCard_{spec.Zone}", typeof(RectTransform));
                cardRootGo.transform.SetParent(lobbySafeRt, false);
                var cardRt = cardRootGo.GetComponent<RectTransform>();
                cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 1f);
                cardRt.pivot = new Vector2(0.5f, 1f);
                cardRt.anchoredPosition = new Vector2(cardOffsetX[i % cardOffsetX.Length], -182f);
                cardRt.sizeDelta = new Vector2(cf.size[0] * 1.03f, cf.size[1] * 1.07f);

                // 4a) Masked top-aligned vertical signature ocean painting BEHIND the transparent arch portal
                var portalMaskGo = new GameObject("SeaPortalMask", typeof(RectTransform), typeof(RectMask2D));
                portalMaskGo.transform.SetParent(cardRt, false);
                var portalMaskRt = portalMaskGo.GetComponent<RectTransform>();
                BuyuUiToolkit.PlaceTopLeftRect(portalMaskRt, cf.portalRect);
                // Keep the painting behind the whole frame when the shell grows.
                portalMaskRt.offsetMax += new Vector2(cardRt.sizeDelta.x - cf.size[0], 0);
                portalMaskRt.offsetMin -= new Vector2(0, cardRt.sizeDelta.y - cf.size[1]);

                var thumb = CreateImage(portalMaskRt, "SeaPortraitIllustration");
                string portraitArtId = _catalog.GetSeaCardPortraitId(spec.Zone);
                thumb.sprite = _catalog.LoadSprite(_catalog.HasAsset(portraitArtId) ? portraitArtId : spec.SceneAssetId);
                thumb.preserveAspect = true;
                float portalW = portalMaskRt.rect.width;
                float spriteRatio = (thumb.sprite != null && thumb.sprite.rect.width > 1f)
                    ? (thumb.sprite.rect.height / thumb.sprite.rect.width)
                    : (908f / 364f);
                // Top-anchored inside portal so signature subject (Turtle/Whale/Dragon antlers) is NEVER cropped;
                // Card 1 (Shallow Koi) shifts up +125px so both island pavilion and leaping golden Koi sit clearly above the CTA!
                thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                thumb.rectTransform.pivot = new Vector2(0.5f, 1f);
                float cropOffsetY = spec.Zone == DomainSeaZone.ShallowShores ? 125f : 0f;
                thumb.rectTransform.anchoredPosition = new Vector2(0f, cropOffsetY);
                thumb.rectTransform.sizeDelta = new Vector2(portalW, Mathf.Max(cf.portalRect[3], portalW * spriteRatio));

                // 4b) 1:1 Sculpted Arched Sea Card Frame OVER the portrait edge
                var shell = CreateImage(cardRt, "CardShellFrame");
                shell.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3LobbySeaCardFrame);
                shell.type = Image.Type.Simple;
                StretchFull(shell.rectTransform);
                _lobbySeaCardRoots.Add(cardRt);
                _lobbySeaCardShells.Add(shell);

                // 4c) Bold Calligraphic Daoist Sea Title centered in the top jade crest (unobstructed fish art below — matching 03-lobby.png!)
                var title = BuyuUiToolkit.CreateText(cardRt, "Title", _catalog.DisplayFont, spec.Title, 29, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 18);
                BuyuUiToolkit.PlaceTopLeftRect(title.rectTransform, cf.titlePlaqueRect);
                BuyuUiToolkit.AddTextOutline(title, 0.90f);

                // 4e) Prominent emerald primary CTA button cleanly near arch bottom (no dark subtitle bar covering the fish!)
                var cta = BuyuUiToolkit.CreateRegisteredButton(cardRt, _catalog, "primary", "进入渔场 >",
                    new Vector2(0.5f, 0.125f), Vector2.zero, () => EnterSeaOnline(spec.Zone, 0), 0.74f);
                cta.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            }

            // 6) Full-Width 1:1 Sculpted Cloud-Scroll Bottom Navigation Dock (8 BIG chunky popping medallions matching 03-lobby.png!)
            var dk = v3.lobbyBottomDock;
            var navRail = CreateImage(lobbySafeRt, "LobbyNavDock");
            navRail.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3LobbyBottomDock);
            navRail.type = Image.Type.Simple;
            _lobbyNavDockImg = navRail;
            var navRt = navRail.rectTransform;
            navRt.anchorMin = navRt.anchorMax = new Vector2(0.5f, 0f);
            navRt.pivot = new Vector2(0.5f, 0f);
            navRt.anchoredPosition = new Vector2(0f, 8f);
            navRt.sizeDelta = new Vector2(dk.size[0], 172f);

            var navItems = new (string icon, string label, bool featured, Action action)[]
            {
                ("icons/cannon",          "炮台", true,  () => _panels.OpenCannonsPanel()),
                ("icons/skill",           "技能", false, () => _panels.OpenSkillsPanel()),
                ("icons/book",            "图鉴", false, () => _panels.OpenEncyclopediaPanel()),
                ("ui/additions/backpack", "背包", false, () => _panels.OpenBagPanel()),
                ("icons/task",            "任务", false, () => _panels.OpenTasksPanel(false)),
                ("icons/gift",            "迎新", false, () => _panels.OpenSignInPanel()),
                ("icons/shop",            "商城", false, () => _panels.OpenShopPanel("supplies")),
                ("icons/friend",          "好友", false, () => _panels.OpenFriendsPanel()),
                ("icons/rank",            "排行", false, () => _panels.OpenRankingPanel("coins")),
            };
            float dockStartX = 200f;
            float dockPitch = 157.5f;
            for (int i = 0; i < navItems.Length; i++)
                CreateLobbyDockItem(navRt, navItems[i].icon, navItems[i].label, navItems[i].featured, dockStartX + i * dockPitch, navItems[i].action);

            RefreshLobbyHud();
        }

        private Text CreateLobbyV3CurrencyPill(RectTransform parent, string iconId, string prefix, Vector2 topRightPos, Action onPlusClick = null)
        {
            var pl = BuyuUiFidelityV3Layout.Load().lobbyCurrencyPill;
            var pill = CreateImage(parent, $"Pill_{iconId}");
            pill.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3LobbyCurrencyPill);
            pill.type = Image.Type.Simple;
            _lobbyTopPillsAndMedallions.Add(pill);
            pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = new Vector2(1f, 1f);
            pill.rectTransform.pivot = new Vector2(1f, 1f);
            pill.rectTransform.anchoredPosition = topRightPos;
            pill.rectTransform.sizeDelta = new Vector2(pl.size[0], pl.size[1]);

            var ic = CreateImage(pill.rectTransform, "Icon");
            ic.sprite = _catalog.LoadSprite(iconId);
            ic.preserveAspect = true;
            BuyuUiToolkit.PlaceTopLeftRect(ic.rectTransform, pl.iconSocket);

            var lbl = BuyuUiToolkit.CreateText(pill.rectTransform, "Value", _catalog.DisplayFont, $"{prefix} 0", 19, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
            BuyuUiToolkit.PlaceTopLeftRect(lbl.rectTransform, pl.valueRect);

            if (onPlusClick != null)
            {
                // Transparent hit button directly over baked emerald '+' medallion (zero double '+')
                var plusGo = new GameObject("PlusHit", typeof(RectTransform), typeof(Image), typeof(Button));
                plusGo.transform.SetParent(pill.rectTransform, false);
                var pImg = plusGo.GetComponent<Image>();
                pImg.color = Color.clear;
                pImg.raycastTarget = true;
                BuyuUiToolkit.PlaceTopLeftRect(pImg.rectTransform, pl.plusHitRect);
                plusGo.GetComponent<Button>().onClick.AddListener(() => onPlusClick.Invoke());
            }
            return lbl;
        }

        private void CreateLobbyTopMedallion(RectTransform parent, string name, string iconId, string label, Vector2 topRightPos, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            bg.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3LobbyTopMedallion);
            bg.type = Image.Type.Simple;
            _lobbyTopPillsAndMedallions.Add(bg);
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = topRightPos;
            rt.sizeDelta = new Vector2(86f, 92f);

            var ic = CreateImage(rt, "Icon");
            ic.sprite = _catalog.LoadSprite(iconId);
            ic.preserveAspect = true;
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            ic.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(0f, -38f);
            ic.rectTransform.sizeDelta = new Vector2(40f, 40f);

            var lbl = BuyuUiToolkit.CreateText(rt, "Label", _catalog.DisplayFont, label, 16, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextOutline(lbl, 0.95f);
            lbl.rectTransform.anchorMin = lbl.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            lbl.rectTransform.pivot = new Vector2(0.5f, 1f);
            lbl.rectTransform.anchoredPosition = new Vector2(0f, 4f);
            lbl.rectTransform.sizeDelta = new Vector2(80f, 24f);

            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
        }

        private void CreateLobbyDockItem(RectTransform parent, string iconId, string label, bool featured, float centerX, Action onClick)
        {
            // Big chunky popping-up medallion matching 03-lobby.png rhythm!
            var go = new GameObject($"Dock_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var ped = go.GetComponent<Image>();
            ped.sprite = _catalog.LoadSprite(featured ? BuyuArtCatalog.V3LobbyDockPedestalFeatured : BuyuArtCatalog.V3LobbyDockPedestalNormal);
            ped.type = Image.Type.Simple;
            var rt = ped.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(centerX, -48f);
            rt.sizeDelta = new Vector2(104f, 104f);

            var ic = CreateImage(rt, "Icon");
            ic.sprite = _catalog.LoadSprite(iconId);
            ic.preserveAspect = true;
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.54f);
            ic.rectTransform.anchoredPosition = Vector2.zero;
            ic.rectTransform.sizeDelta = new Vector2(68f, 68f);

            var lbl = BuyuUiToolkit.CreateText(parent, $"DockLabel_{label}", _catalog.DisplayFont, label, 22,
                featured ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            lbl.rectTransform.anchorMin = lbl.rectTransform.anchorMax = new Vector2(0f, 1f);
            lbl.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            lbl.rectTransform.anchoredPosition = new Vector2(centerX, -124f);
            lbl.rectTransform.sizeDelta = new Vector2(114f, 32f);
            _lobbyDockButtons.Add(rt);
            _lobbyDockLabels.Add(lbl.rectTransform);

            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
        }

        private bool _portraitPending;
        private IEnumerator LoadLobbyPortrait(string file)
        {
            _portraitPending = true;
            while (_cityGate.Busy) yield return null;
            if (!BuyuArtLoader.Available(file))
                yield return _cityGate.EnsurePortrait(file);
            _portraitPending = false;
            // The profile can change while a previous selection is in flight.
            if (BuyuArtLoader.Available(file) || _catalog.GetAsset(_catalog.GetPortraitId(_profile.portrait_index)).file != file)
                RefreshLobbyHud();
            if (_ready && !_inTable) TryJoinPendingInviteRoom();
        }

        private void RefreshLobbyHud()
        {
            if (_profile == null || _catalog == null) return;
            string portraitId = _catalog.GetPortraitId(_profile.portrait_index);
            string frameCos = null;
            _profile.equipped_cosmetics?.TryGetValue("frame", out frameCos);
            string frameAsset = _catalog.GetPortraitFrameId(frameCos);
            bool hasFortune = string.Equals(frameAsset, BuyuArtCatalog.FrameFortuneGold, StringComparison.Ordinal);

            if (_lobbyPortraitImg != null)
            {
                string file = _catalog.GetAsset(portraitId).file;
                if (_cityGate == null || BuyuArtLoader.Available(file))
                    _lobbyPortraitImg.sprite = _catalog.LoadSprite(portraitId);
                else if (!_portraitPending)
                    StartCoroutine(LoadLobbyPortrait(file));
            }
            if (_lobbyPortraitFrameImg != null)
            {
                // V3LobbyProfileScroll already bakes its golden portrait ring; only overlay special fortune frame cosmetic when equipped
                _lobbyPortraitFrameImg.gameObject.SetActive(hasFortune);
                if (hasFortune)
                {
                    _lobbyPortraitFrameImg.sprite = _catalog.LoadSprite(frameAsset);
                    _lobbyPortraitFrameImg.rectTransform.sizeDelta = new Vector2(88f, 88f);
                }
            }
            if (_lobbyProgressFill != null)
            {
                float progress = Mathf.Clamp01(0.20f + ((_profile.coins % 50000L) / 50000f) * 0.75f);
                _lobbyProgressFill.fillAmount = progress;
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
            ApplySeaWaterCausticsMaterial();
            BuildAmbientSeaMotes(_worldShakeRoot);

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
            _tableSafeHudRt = hudSafeRt;

            // Shared room theme badge docked cleanly on left open ocean margin below Faction Bond badge (zero top-bar tassel clipping!)
            var themePill = CreateImage(hudSafeRt, "SharedRoomThemePill");
            themePill.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade);
            BuyuUiToolkit.ApplySlicedHeightScale(themePill, 32f);
            themePill.color = new Color(1f, 1f, 1f, 0.92f);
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

            // Balanced 4-Player Seat Positions — Seat 2/3 nudged to y=0.728 so Seat 2 BetPill cleanly clears TopHudHeaderBar even at 21:9 ultrawide!
            Vector2[] seatAnchors = { new(0.195f, 0.105f), new(0.805f, 0.105f), new(0.215f, 0.728f), new(0.785f, 0.728f) };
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
            _tableTopHeaderImg = topHeader;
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

            // Gameplay-v5: Dedicated free Azure Dragon Laser super-weapon launch button!
            var laserCtrl = BuyuUiToolkit.CreateRegisteredButton(hudSafeRt, _catalog, "primary", "发射青龙激光！(E)",
                new Vector2(0.5f, 0f), new Vector2(0f, 356f), FireDragonLaser, 0.80f);
            laserCtrl.gameObject.name = "FireDragonLaserBtn";
            laserCtrl.gameObject.SetActive(false);
            _fireLaserBtnGo = laserCtrl.gameObject;

            // Gameplay-v5: Compact free in-table Rogue Perks status strip (left edge below SharedRoomThemePill)
            var perkPill = CreateImage(hudSafeRt, "RoguePerkPill");
            perkPill.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade);
            BuyuUiToolkit.ApplySlicedHeightScale(perkPill, 32f);
            perkPill.color = new Color(1f, 1f, 1f, 0.94f);
            perkPill.rectTransform.anchorMin = perkPill.rectTransform.anchorMax = new Vector2(0f, 0.305f);
            perkPill.rectTransform.pivot = new Vector2(0f, 0.5f);
            perkPill.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            perkPill.rectTransform.sizeDelta = new Vector2(310f, 34f);
            perkPill.gameObject.SetActive(false);
            _roguePerkPillGo = perkPill.gameObject;
            _roguePerkLabel = BuyuUiToolkit.CreateText(perkPill.rectTransform, "RoguePerkText", _catalog.DisplayFont, "", 13, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextShadow(_roguePerkLabel, 0.85f);
            StretchFull(_roguePerkLabel.rectTransform);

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

            // Sleek dark-jade status toast pill lifted cleanly above the fever bar lotus crown
            var statusPill = CreateImage(hudSafeRt, "TableStatusPill");
            statusPill.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade);
            BuyuUiToolkit.ApplySlicedHeightScale(statusPill, 28f);
            statusPill.color = new Color(1f, 1f, 1f, 0.86f);
            statusPill.rectTransform.anchorMin = statusPill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            statusPill.rectTransform.anchoredPosition = new Vector2(0f, 238f);
            statusPill.rectTransform.sizeDelta = new Vector2(580f, 28f);
            _tableStatusPillGo = statusPill.gameObject;

            _tableStatusLabel = BuyuUiToolkit.CreateText(statusPill.rectTransform, "TableStatus", _catalog.PrimaryFont, "", 14, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 10);
            BuyuUiToolkit.AddTextShadow(_tableStatusLabel, 0.80f);
            _tableStatusLabel.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
            _tableStatusLabel.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            _tableStatusLabel.rectTransform.offsetMin = _tableStatusLabel.rectTransform.offsetMax = Vector2.zero;
            _tableStatusPillGo.SetActive(false);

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

            // Unified Sculpted Right Vertical Tactical Dock (theme + fireworks + 6 emotes, all 8 cleanly clear of bottom scroll finial!)
            var rightDock = CreateImage(hudSafeRt, "RightTacticalDock");
            rightDock.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3RightTacticalDock);
            rightDock.type = Image.Type.Sliced;
            rightDock.pixelsPerUnitMultiplier = 1f;
            _tableRightDockImg = rightDock;
            _coopResonanceWidget = BuyuCoopResonanceHudWidget.Create(hudSafeRt, _catalog, TriggerCoopDragonSoulUltimate);
            var rdRt = rightDock.rectTransform;
            rdRt.anchorMin = rdRt.anchorMax = new Vector2(1f, 0.51f);
            rdRt.pivot = new Vector2(1f, 0.5f);
            rdRt.anchoredPosition = new Vector2(-10f, 0f);
            rdRt.sizeDelta = new Vector2(90f, 650f);

            var emotes = _catalog.TacticalEmotes;
            int totalDockItems = 2 + emotes.Count;
            float dockTopPad = 60f;
            float dockStep = (650f - 150f) / Mathf.Max(1, totalDockItems - 1);

            CreateRightDockMedallion(rdRt, "TableThemeSwitchBtn", BuyuArtCatalog.V3HudCircleNormal, "icons/cannon-skin", "换主题", dockTopPad,
                () => _panels.OpenTableThemeSwitcherModal(_offlineMode ? 0UL : _activeRoomId));
            CreateRightDockMedallion(rdRt, "TableCelebrateBtn", BuyuArtCatalog.V3HudCircleActive, "icons/multiplayer-v3/table-red-packet", "放烟花", dockTopPad + dockStep,
                () => _panels.OpenTableCelebrationModal(_offlineMode ? 0UL : _activeRoomId));

            for (int i = 0; i < emotes.Count; i++)
            {
                var em = emotes[i];
                string capturedId = em.EmoteId;
                CreateRightDockMedallion(rdRt, $"Emote_{em.EmoteId}", BuyuArtCatalog.V3HudCircleIvory, em.IconAssetId, em.ShortLabel,
                    dockTopPad + (2 + i) * dockStep, () => SendQuickEmote(capturedId));
            }

            // =========================================================================
            // 1:1 BOTTOM CONTROL DOCK (bottom-control-dock.png 980x170, scale = 1.000)
            // Driven strictly by Resources/Buyu/table-hud-v2-layout.json!
            // =========================================================================
            var bd = hudLayout.bottomControlDock;
            var rail = CreateImage(hudSafeRt, "BottomRail");
            rail.sprite = _catalog.LoadSprite(BuyuArtCatalog.TableBottomControlDock);
            rail.type = Image.Type.Simple;
            _tableBottomDockImg = rail;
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
                float cx = bd.skillTrayRect[0] + skillPitch * (i + 0.5f);
                var capturedSkill = sk.Skill;
                CreateRailCircleSlot(railRt, $"Skill_{sk.Key}", sk.IconAssetId, sk.Title, cx, skillCenterY, 44f, () => TriggerSkill(capturedSkill));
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

            // Right parchment tray: Cannon Switch & Auto-Fire circular medallions (homologous V3HudCircleIvory / Active)
            float actCenterY = bd.actionTrayRect[1] + bd.actionTrayRect[3] * 0.5f;
            float actLeftX = bd.actionTrayRect[0] + bd.actionTrayRect[2] * 0.28f;
            float actRightX = bd.actionTrayRect[0] + bd.actionTrayRect[2] * 0.72f;
            CreateRailCircleSlot(railRt, "PrevCannon", "icons/cannon", "换炮", actLeftX, actCenterY, 46f, CycleCannon);
            _autoFireSlotBg = CreateRailCircleSlot(railRt, "AutoFire", "icons/auto", "自动", actRightX, actCenterY, 46f, () =>
            {
                _autoFire = !_autoFire;
                if (_autoFireSlotBg != null)
                    _autoFireSlotBg.sprite = _catalog.LoadSprite(_autoFire ? BuyuArtCatalog.V3HudCircleActive : BuyuArtCatalog.V3HudCircleIvory);
                SetStatus(_autoFire ? "自动开炮：已开启" : "自动开炮：已关闭");
            });

            RefreshLobbyHud();
            RefreshCannonHud();
        }

        private Image CreateRailCircleSlot(RectTransform parent, string name, string iconId, string label, float xTopLeft, float yTopLeft, float circleSize, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            bg.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3HudCircleIvory);
            bg.type = Image.Type.Simple;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(xTopLeft, -(yTopLeft - 7f));
            rt.sizeDelta = new Vector2(circleSize, circleSize);

            var ic = CreateImage(rt, "Icon");
            ic.sprite = _catalog.LoadSprite(iconId);
            ic.preserveAspect = true;
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ic.rectTransform.anchoredPosition = Vector2.zero;
            ic.rectTransform.sizeDelta = new Vector2(circleSize * 0.64f, circleSize * 0.64f);

            var lbl = BuyuUiToolkit.CreateText(parent, $"{name}_Label", _catalog.DisplayFont, label, 12, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 9);
            lbl.rectTransform.anchorMin = lbl.rectTransform.anchorMax = new Vector2(0f, 1f);
            lbl.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            lbl.rectTransform.anchoredPosition = new Vector2(xTopLeft, -(yTopLeft + 23f));
            lbl.rectTransform.sizeDelta = new Vector2(56f, 18f);

            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
            return bg;
        }

        private void CreateRightDockMedallion(RectTransform parent, string name, string ringAssetId, string iconId, string label, float yFromTop, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            bg.sprite = _catalog.LoadSprite(ringAssetId);
            bg.type = Image.Type.Simple;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -yFromTop);
            rt.sizeDelta = new Vector2(46f, 46f);

            var ic = CreateImage(rt, "Icon");
            ic.sprite = _catalog.LoadSprite(iconId);
            ic.preserveAspect = true;
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ic.rectTransform.anchoredPosition = Vector2.zero;
            ic.rectTransform.sizeDelta = new Vector2(28f, 28f);

            var lbl = BuyuUiToolkit.CreateText(parent, $"{name}_Label", _catalog.DisplayFont, label, 12, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 9);
            lbl.rectTransform.anchorMin = lbl.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            lbl.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            lbl.rectTransform.anchoredPosition = new Vector2(0f, -(yFromTop + 31f));
            lbl.rectTransform.sizeDelta = new Vector2(68f, 18f);

            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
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

        private void ShowStartScreen()
        {
            _inTable = false;
            _startRoot.SetActive(true);
            _lobbyRoot.SetActive(false);
            if (_tableRoot != null) _tableRoot.SetActive(false);
        }

        private void LeaveStartScreen()
        {
            if (_startRoot == null) return;
            _startRoot.SetActive(false);
#if BUYU_PACKAGED_WEBGL
            // Start can only be revisited in the Editor. Keep the shared harbor backdrop.
            Destroy(_startRoot);
            _startRoot = null;
            _startHarborBg = null;
            BuyuArtLoader.ReleaseExclusive(_catalog.GetAsset(_catalog.Database.logoAssetId).file);
            foreach (var frame in _catalog.GetClip("dao-child/celebrate").frames)
                BuyuArtLoader.ReleaseExclusive(frame.file);
#endif
        }

        private void ShowLobby()
        {
            if (_tutorialOverlay != null)
            {
                _tutorialOverlay.gameObject.SetActive(false);
                Destroy(_tutorialOverlay.gameObject);
                _tutorialOverlay = null;
            }
            _inBlitz90s = false;
            _blitzTimerSec = 0;
            _inTable = false;
            LeaveStartScreen();
            _lobbyRoot.SetActive(true);
            if (_tableRoot != null) _tableRoot.SetActive(false);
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
            // An invitation can point to any sea. Resolve the room before prompting for its art.
            if (preferredRoomId != 0 && _cityGate != null)
            {
                if (!_cityGate.Busy) EnterSeaOnlineCore(sea, preferredRoomId, rotationMode, privateRoom, allowBots);
                return;
            }
            StartCoroutine(EnsureSeaArtPreloaded(sea, () => EnterSeaOnlineCore(sea, preferredRoomId, rotationMode, privateRoom, allowBots)));
        }

        public void EnterTournamentOnline(string cupId)
        {
            string targetCup = string.IsNullOrEmpty(cupId) ? "cup_rookie_spring" : cupId;
            // The authoritative cup assignment below selects the destination.
            if (_cityGate?.Busy != true) EnterTournamentOnlineCore(targetCup);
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
                StartCoroutine(EnsureSeaArtPreloaded(sea, () =>
                {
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
                }, () => _inTournament = false));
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
                StartCoroutine(EnsureSeaArtPreloaded(resolvedSea, () =>
                {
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
                }));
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
            StartCoroutine(EnsureSeaArtPreloaded(sea, () => EnterSeaOfflineCore(sea)));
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
            // The battle HUD and cannon rigs first read sprites after the sea gate succeeds.
            if (_tableRoot == null)
            {
                BuildTableUI();
                var manager = BuyuThemeManager.Instance;
                ApplyActiveThemeAndOrientation(manager.ActiveTheme, manager.ActiveOrientation);
                RefreshLobbyHud();
            }
            _lastBlitzResult = null;
            _inTable = true;
            LeaveStartScreen();
            _lobbyRoot.SetActive(false);
            _tableRoot.SetActive(true);
            ClearTableEntities();
            _tournamentHudBar?.Hide();
            var spec = _catalog.GetSeaSpec(sea);
            _seaBackdrop.sprite = _catalog.LoadSprite(spec.SceneAssetId);
            if (_tableSeaTitleLabel != null)
                _tableSeaTitleLabel.text = spec.Title;
            if (_roomBadgeLabel != null)
                _roomBadgeLabel.text = _inBlitz90s
                    ? $"⚡90秒极速高潮局 · 剩 {Mathf.CeilToInt(_blitzTimerSec)}s"
                    : (_offlineMode
                        ? $"离线试玩 · {spec.MinBet}-{spec.MaxBet}倍"
                        : (_inPrivateRoom ? $"私密桌 #{_activeRoomId} · {spec.MinBet}-{spec.MaxBet}倍" : $"房间 #{_activeRoomId} · {spec.MinBet}-{spec.MaxBet}倍"));
            _coopResonancePct = _inBlitz90s ? 45u : 25u;
            _coopResonanceWidget?.SetProgress(_coopResonancePct, _inBlitz90s);
            string activePet = GetActiveCosmeticForSlot("companion_pet") ?? "cos_pet_default_xuangui";
            for (int i = 0; i < 4; i++)
                _seatRigs[i]?.SetCompanionPetCosmetic(i == _localSeatIndex ? activePet : "cos_pet_default_xuangui");
            AttachOrRefreshTutorialOverlay(forceReplay: _forceReplayTutorialNextTable);
            _forceReplayTutorialNextTable = false;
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
                    if (!string.IsNullOrEmpty(em.EmoteId) && em.EmoteId.StartsWith("event:", StringComparison.Ordinal))
                    {
                        HandleCasualV5TableEvent(em);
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
                        _tutorialOverlay?.NotifyPlayerTriggeredUltimateOrSword();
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
                    var blitz = _lastBlitzResult;
                    _lastBlitzResult = null;
                    _panels.OpenSettlementPanel(report, ShowLobby, blitz?.room_id == _activeRoomId ? blitz : null);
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
                StartCoroutine(EnsureSeaArtPreloaded(nextSea, () =>
                {
                    if (!_inTable || !_inTournament) return;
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
                }, ShowLobby));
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
                    else if ((int)cap.TriggeredSpecial == 5)
                    {
                        _audio?.PlayJackpot();
                        TriggerHitstop(0.038f);
                        AddScreenShake(0.62f);
                        PlayOneShotFx("fx-capture", pos);
                        SpawnPopup(pos + new Vector2(0f, 88f), "【一网打尽·同类秒杀】", BuyuUiToolkit.WarmGold, 34);
                        SweepChainedFishes(pos, seatPos, cap.ChainFishIds, true);
                    }
                    else if ((int)cap.TriggeredSpecial == 6)
                    {
                        _audio?.PlayJackpot();
                        SpawnPopup(pos + new Vector2(0f, 82f), "【青龙蓄能激光炮·免费就绪】", new Color(0.55f, 1f, 0.94f), 32);
                    }
                    else if ((int)cap.TriggeredSpecial == 7)
                    {
                        _audio?.PlayVortexPull();
                        TriggerHitstop(0.042f);
                        AddScreenShake(0.72f);
                        BuyuVortexWhirlpoolFx.Spawn(_fxLayer, _catalog, pos);
                        SpawnPopup(pos + new Vector2(0f, 92f), "【玄涡黑洞·吞海聚爆】", new Color(0.50f, 0.96f, 1f), 34);
                        SweepChainedFishes(pos, seatPos, cap.ChainFishIds, false);
                    }

                    // Item 13: Animated spinning flying coins arcing to winning seat!
                    bool goldRainFx = cap.PlayerId == devPlayerId && string.Equals(GetActiveCosmeticForSlot("bullet_fx"), "cos_fx_gold_ingot_rain", StringComparison.Ordinal);
                    int coinBurst = cap.IsBoss ? 10 : (cap.RewardCoins >= shooterBet * 15 ? 6 : 3);
                    if (goldRainFx) coinBurst += 3;
                    SpawnFlyingCoins(pos, seatPos, coinBurst);
                    if (cap.PlayerId == devPlayerId)
                    {
                        _tutorialOverlay?.NotifyPlayerFiredOrCaught();
                        if (cap.IsBoss || cap.RewardCoins >= shooterBet * 15)
                            _seatRigs[seatIdx]?.PlayCompanionCheer();
                        if (_coopResonancePct < 100u)
                        {
                            _coopResonancePct = Math.Min(100u, _coopResonancePct + (_inBlitz90s ? 18u : 12u));
                            _coopResonanceWidget?.SetProgress(_coopResonancePct, _inBlitz90s);
                        }
                    }

                    if (cap.TriggeredSpecial == FishSpecialTag.FishSpecialNone)
                    {
                        if (!cap.IsBoss && cap.RewardCoins >= shooterBet * 20)
                        {
                            _audio?.PlayJackpot();
                            TriggerHitstop(0.035f);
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
                _tutorialOverlay?.NotifyPlayerCastSkillOrGuard();
                if (_coopResonancePct < 100u)
                {
                    _coopResonancePct = Math.Min(100u, _coopResonancePct + 20u);
                    _coopResonanceWidget?.SetProgress(_coopResonancePct, _inBlitz90s);
                }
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
                bool portraitUi = BuyuThemeManager.Instance.ActiveOrientation == UiOrientation.Portrait;
                Vector2 targetRef = portraitUi ? new Vector2(1080f, 1920f) : new Vector2(1920f, 1080f);
                if (_rootCanvasScaler.referenceResolution != targetRef)
                    _rootCanvasScaler.referenceResolution = targetRef;
                // Keep the complete logical viewport visible while the browser resizes or in fullscreen.
                float targetMatch = (float)Screen.width / Screen.height < targetRef.x / targetRef.y - 0.01f ? 0f : 1f;
                if (!Mathf.Approximately(_rootCanvasScaler.matchWidthOrHeight, targetMatch))
                    _rootCanvasScaler.matchWidthOrHeight = targetMatch;
            }
            if (!_ready || !_inTable) return;
            if (_inBlitz90s && _blitzTimerSec > 0f)
            {
                _blitzTimerSec = Mathf.Max(0f, _blitzTimerSec - Time.unscaledDeltaTime);
                if (_roomBadgeLabel != null)
                    _roomBadgeLabel.text = $"⚡90秒极速高潮局 · 剩 {Mathf.CeilToInt(_blitzTimerSec)}s";
                if (_blitzTimerSec <= 0f)
                {
                    _inBlitz90s = false;
                    FinishBlitz90sMatch();
                }
            }

            ulong nowMs = NowServerMs;
            float rawDt = Time.unscaledDeltaTime;
            float dt = rawDt;
            if (_hitstopTimer > 0f)
            {
                _hitstopTimer = Mathf.Max(0f, _hitstopTimer - rawDt);
                dt = rawDt * 0.14f;
            }
            TickAmbientSeaMotes(dt);
            if (_seaWaterMat != null)
            {
                bool soft = _audio != null && _audio.ReduceFlashAndShake;
                _seaWaterMat.SetFloat("_WaveAmp", soft ? 0.0008f : 0.0028f);
                _seaWaterMat.SetFloat("_CausticStrength", soft ? 0.05f : 0.14f);
            }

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
                _tutorialOverlay?.NotifyPlayerTriggeredUltimateOrSword();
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

        private void HandleAimAndFireInput(float dt, bool fever)
        {
            _fireCooldown = Mathf.Max(0f, _fireCooldown - dt);
            var localRig = _seatRigs[_localSeatIndex];
            if (!localRig.IsOccupied) return;

            // Unified Input Adapter (supports both Unity Input System & legacy InputManager cleanly)
            Vector2 moveAxis = BuyuInputAdapter.GetMoveAxes();
            if (Mathf.Abs(moveAxis.x) > 0.15f || Mathf.Abs(moveAxis.y) > 0.15f)
            {
                _usingGamepadCursor = true;
                float halfW = _stageRect.rect.width * 0.46f;
                float halfH = _stageRect.rect.height * 0.46f;
                _gamepadCursorStage += moveAxis * (760f * dt);
                _gamepadCursorStage.x = Mathf.Clamp(_gamepadCursorStage.x, -halfW, halfW);
                _gamepadCursorStage.y = Mathf.Clamp(_gamepadCursorStage.y, -halfH, halfH);
            }

            if (BuyuInputAdapter.WasSuperSwordPressed() && _localSwordReady) FireGuanhaiSword();
            if (BuyuInputAdapter.WasSuperLaserPressed() && _localLaserReady) FireDragonLaser();
            if (BuyuInputAdapter.WasFreezePressed()) TriggerSkill(DomainSkillId.Freeze);
            if (BuyuInputAdapter.WasThunderPressed()) TriggerSkill(DomainSkillId.Thunder);
            if (BuyuInputAdapter.WasGuardPressed()) TriggerSkill(DomainSkillId.Guard);
            if (BuyuInputAdapter.WasBetDownPressed()) AdjustBet(-1);
            if (BuyuInputAdapter.WasBetUpPressed()) AdjustBet(1);
            if (BuyuInputAdapter.WasCycleCannonPressed()) CycleCannon();

            BuyuInputAdapter.TryGetPrimaryPointer(out Vector2 screenPos, out bool pointerHeld, out bool overUi, out bool hasTouch);
            if (pointerHeld || hasTouch) _usingGamepadCursor = false;

            Vector2 pointerLocal = _gamepadCursorStage;
            bool hasPointer = _usingGamepadCursor ||
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_stageRect, screenPos, null, out pointerLocal);

            if (hasPointer)
            {
                Vector2 dir = pointerLocal - localRig.GetTurretStagePosition(_stageRect);
                localRig.SetAimAngle(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            }

            bool clickedStage = pointerHeld && !overUi;
            bool wantFire = (clickedStage || _autoFire || BuyuInputAdapter.IsFireHeld()) && _fireCooldown <= 0f;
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
                _tutorialOverlay?.NotifyPlayerFiredOrCaught();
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
            _tutorialOverlay?.NotifyPlayerPickedPerkOrAdjustedBet();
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
            // Even after touring several seas, a practice wave uses only this sea's roster.
            var stock = CityPackageGate.Settings?.SpeciesFor((int)_currentSea);
            for (int i = 0; i < count; i++)
            {
                uint sp = (uint)(stock == null ? UnityEngine.Random.Range(1, _catalog.FishSwimClips.Count + 1)
                    : stock[UnityEngine.Random.Range(0, stock.Length)]);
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
            // P2 TextMeshPro SDF upgrade: zero bestFit font-atlas rebuilds on high-frequency combat popups!
            TextMeshProUGUI tmp = null;
            while (_tmpPopupPool.Count > 0 && tmp == null)
            {
                var candidate = _tmpPopupPool.Pop();
                if (candidate != null) tmp = candidate;
            }
            if (tmp == null)
            {
                tmp = BuyuTmpFontBridge.CreatePopupLabel(_popupLayer, _catalog.DisplayFont, text, fontSize, color, pos, new Vector2(680f, 56f));
            }
            else
            {
                if (tmp.transform.parent != _popupLayer) tmp.transform.SetParent(_popupLayer, false);
                tmp.rectTransform.anchoredPosition = pos;
                tmp.fontSize = fontSize;
                tmp.text = text;
                tmp.color = color;
                tmp.gameObject.SetActive(true);
            }
            if (tmp != null)
            {
                _popups.Add(new FloatingPopup { TmpLabel = tmp, Remaining = 1.4f });
                return;
            }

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
                if (p.Remaining <= 0f)
                {
                    if (p.TmpLabel != null) ReturnTmpPopupToPool(p.TmpLabel);
                    if (p.Label != null) ReturnPopupToPool(p.Label);
                    _popups.RemoveAt(i);
                    continue;
                }
                if (p.TmpLabel != null)
                {
                    p.TmpLabel.rectTransform.anchoredPosition += new Vector2(0f, 58f * dt);
                    var c = p.TmpLabel.color;
                    c.a = Mathf.Clamp01(p.Remaining / 0.6f);
                    p.TmpLabel.color = c;
                }
                else if (p.Label != null)
                {
                    p.Label.rectTransform.anchoredPosition += new Vector2(0f, 58f * dt);
                    var c = p.Label.color;
                    c.a = Mathf.Clamp01(p.Remaining / 0.6f);
                    p.Label.color = c;
                }
            }
        }

        private void ReturnTmpPopupToPool(TextMeshProUGUI tmp)
        {
            if (tmp == null) return;
            if (_tmpPopupPool.Count >= MaxPopupPoolSize) { Destroy(tmp.gameObject); return; }
            tmp.gameObject.SetActive(false);
            _tmpPopupPool.Push(tmp);
        }

        private void TriggerHitstop(float durationSec)
        {
            if (_audio != null && _audio.ReduceFlashAndShake) return;
            _hitstopTimer = Mathf.Max(_hitstopTimer, Mathf.Clamp(durationSec, 0.02f, 0.06f));
        }

        private void ApplySeaWaterCausticsMaterial()
        {
            if (_seaBackdrop == null) return;
            var resMat = Resources.Load<Material>("Buyu/BuyuWaterCaustics");
            if (resMat != null)
            {
                _seaWaterMat = new Material(resMat);
                _seaBackdrop.material = _seaWaterMat;
                return;
            }
            var sh = Shader.Find("UI/BuyuWaterCaustics");
            if (sh != null)
            {
                _seaWaterMat = new Material(sh);
                _seaBackdrop.material = _seaWaterMat;
            }
        }

        private void BuildAmbientSeaMotes(RectTransform parent)
        {
            var moteLayer = CreateLayer(parent, "AmbientSeaMotes");
            var pearlSpr = _catalog.LoadSprite("icons/pearl");
            for (int i = 0; i < 16; i++)
            {
                var img = CreateImage(moteLayer, $"Mote_{i}");
                img.sprite = pearlSpr;
                float size = 8f + (i % 4) * 4f;
                float bx = -880f + (i * 117f) % 1760f;
                float by = -480f + (i * 73f) % 960f;
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(size, size);
                img.rectTransform.anchoredPosition = new Vector2(bx, by);
                img.color = new Color(0.84f, 0.99f, 1f, 0.18f + (i % 3) * 0.07f);
                _ambientMotes.Add(new AmbientSeaMote
                {
                    Rect = img.rectTransform,
                    Img = img,
                    SpeedY = 18f + (i % 5) * 7f,
                    Phase = i * 0.7f,
                    BaseX = bx,
                });
            }
        }

        private void TickAmbientSeaMotes(float dt)
        {
            if (_ambientMotes.Count == 0) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < _ambientMotes.Count; i++)
            {
                var m = _ambientMotes[i];
                if (m.Rect == null) continue;
                var pos = m.Rect.anchoredPosition;
                pos.y += m.SpeedY * dt;
                if (pos.y > 540f) pos.y = -540f;
                pos.x = m.BaseX + Mathf.Sin(t * 0.85f + m.Phase) * 26f;
                m.Rect.anchoredPosition = pos;
            }
        }

        private void FireDragonLaser()
        {
            if (!_localLaserReady) return;
            _localLaserReady = false;
            if (_fireLaserBtnGo != null) _fireLaserBtnGo.SetActive(false);

            var localRig = _seatRigs[_localSeatIndex];
            float aimDeg = localRig.IsOccupied ? (_localSeatIndex >= 2 ? 270f : 90f) : 90f;
            if (localRig.MuzzleTransform != null)
            {
                Vector2 dir = localRig.GetMuzzleStagePosition(_stageRect) - localRig.GetTurretStagePosition(_stageRect);
                if (dir.sqrMagnitude > 0.01f) aimDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            }

            if (_offlineMode)
            {
                _audio?.PlayDragonLaser();
                TriggerHitstop(0.045f);
                AddScreenShake(0.78f);
                BuyuDragonLaserBeamFx.Spawn(_fxLayer, _catalog, localRig.GetTurretStagePosition(_stageRect), aimDeg);
                SpawnPopup(Vector2.zero, "【青龙蓄能激光炮·横扫海渊】", new Color(0.50f, 1f, 0.95f), 36);
                return;
            }

            if (_metaApi != null)
                StartCoroutine(_metaApi.FireDragonLaser(_activeRoomId, devPlayerId, aimDeg,
                    resp =>
                    {
                        if (resp == null || resp.code != 0)
                            SetStatus(resp?.error ?? "青龙激光释放失败");
                    },
                    err => SetStatus($"青龙激光请求失败: {err}")));
        }

        private void HandleCasualV5TableEvent(FishingEmoteBroadcast em)
        {
            try
            {
                using var obj = new TableEventJson(em.Text);
                switch (em.EmoteId)
                {
                    case "event:same_species_net":
                    {
                        string sp = obj["species"]?.ToString() ?? "灵鱼";
                        int cnt = obj["count"]?.GetInt32() ?? 0;
                        long coins = obj["coins"]?.GetInt64() ?? 0;
                        SetStatus($"★ {em.DisplayName} 触发【一网打尽】捕获 {cnt} 条{sp}，爆金 +{coins:N0}！");
                        break;
                    }
                    case "event:laser_ready":
                    {
                        ulong pid = obj["player_id"]?.GetUInt64() ?? 0;
                        if (pid == devPlayerId)
                        {
                            _localLaserReady = true;
                            if (_fireLaserBtnGo != null) _fireLaserBtnGo.SetActive(true);
                            SetStatus("★ 获得免费【青龙蓄能激光炮】！按 E 或点击上方按钮全屏扫射！");
                        }
                        break;
                    }
                    case "event:laser_beam":
                    {
                        uint sIdx = Math.Min(3u, obj["seat"]?.GetUInt32() ?? em.SeatIndex);
                        float ang = obj["angle"]?.GetSingle() ?? 90f;
                        long coins = obj["coins"]?.GetInt64() ?? 0;
                        _audio?.PlayDragonLaser();
                        TriggerHitstop(0.045f);
                        AddScreenShake(0.78f);
                        Vector2 origin = _seatRigs[sIdx].GetTurretStagePosition(_stageRect);
                        BuyuDragonLaserBeamFx.Spawn(_fxLayer, _catalog, origin, ang);
                        SpawnPopup(new Vector2(0f, 110f), $"【青龙激光横扫 +{coins:N0}】", new Color(0.50f, 1f, 0.95f), 36);
                        break;
                    }
                    case "event:vortex_burst":
                    {
                        float vx = obj["x"]?.GetSingle() ?? 0f;
                        float vy = obj["y"]?.GetSingle() ?? 0f;
                        long coins = obj["coins"]?.GetInt64() ?? 0;
                        _audio?.PlayVortexPull();
                        TriggerHitstop(0.042f);
                        AddScreenShake(0.70f);
                        BuyuVortexWhirlpoolFx.Spawn(_fxLayer, _catalog, new Vector2(vx, vy));
                        SpawnPopup(new Vector2(vx, vy + 70f), $"【玄涡聚爆 +{coins:N0}】", new Color(0.55f, 0.96f, 1f), 34);
                        break;
                    }
                    case "event:rogue_offer":
                    {
                        ulong pid = obj["player_id"]?.GetUInt64() ?? 0;
                        if (pid != devPlayerId) break;
                        var opts = BuyuMetaApiClient.ReadOptions(obj["options"]);
                        if (opts == null || opts.Count == 0) break;
                        if (_rogueDraftModal != null) Destroy(_rogueDraftModal.gameObject);
                        _rogueDraftModal = BuyuRogueDraftModal.Show(_overlayRoot, _catalog, opts, perkId =>
                        {
                            _rogueDraftModal = null;
                            if (_offlineMode)
                            {
                                var chosen = opts.Find(o => o.id == perkId) ?? opts[0];
                                AddActiveRoguePerkTitle(chosen.title);
                                return;
                            }
                            if (_metaApi != null)
                                StartCoroutine(_metaApi.PickRoguePerk(_activeRoomId, devPlayerId, perkId,
                                    r => { if (r != null && r.code == 0 && r.picked != null) SetStatus(r.message); },
                                    err => SetStatus($"词条激活失败: {err}")));
                        });
                        break;
                    }
                    case "event:rogue_applied":
                    {
                        ulong pid = obj["player_id"]?.GetUInt64() ?? 0;
                        string title = obj["title"]?.ToString() ?? "";
                        if (pid == devPlayerId && !string.IsNullOrEmpty(title))
                            AddActiveRoguePerkTitle(title);
                        break;
                    }
                    case "event:bonus_egg_start":
                    {
                        ulong pid = obj["player_id"]?.GetUInt64() ?? 0;
                        if (pid != devPlayerId) break;
                        string src = obj["source"]?.ToString() ?? "东海龙宫";
                        long baseCoins = obj["base_coins"]?.GetInt64() ?? 200;
                        if (_bonusEggModal != null) Destroy(_bonusEggModal.gameObject);
                        _audio?.PlayEggCrack();
                        _bonusEggModal = BuyuBonusEggModal.Show(_overlayRoot, _catalog, src, baseCoins, (act, eggIdx) =>
                        {
                            _audio?.PlayEggCrack();
                            if (_offlineMode)
                            {
                                _bonusEggModal?.ApplyServerResult(new BonusEggActionResultDto
                                {
                                    action = act, egg_index = eggIdx, won = true, stage = 2,
                                    accumulated_coins = baseCoins * 2, final_payout = act == "cash_out" ? baseCoins * 2 : 0,
                                    finished = act == "cash_out",
                                    message = act == "cash_out" ? $"见好就收！带走 {baseCoins * 2:N0} 灵币！" : $"鸿运翻倍至 {baseCoins * 2:N0} 灵币！可见好就收或再搏！",
                                });
                                return;
                            }
                            if (_metaApi != null)
                                StartCoroutine(_metaApi.ActBonusEggGame(_activeRoomId, devPlayerId, act, eggIdx,
                                    resp =>
                                    {
                                        if (resp != null && resp.code == 0 && resp.result != null)
                                        {
                                            if (resp.result.finished && resp.result.player_coins > 0)
                                            {
                                                _localCoins = resp.result.player_coins;
                                                RefreshCannonHud();
                                            }
                                            _bonusEggModal?.ApplyServerResult(resp.result);
                                        }
                                    },
                                    err => SetStatus($"金蛋彩蛋通信失败: {err}")));
                        });
                        break;
                    }
                    case "event:bonus_egg_result":
                    {
                        ulong pid = obj["player_id"]?.GetUInt64() ?? 0;
                        bool finished = obj["finished"]?.GetBoolean() ?? false;
                        long payout = obj["final_payout"]?.GetInt64() ?? 0;
                        if (pid != devPlayerId && finished && payout > 0)
                            SetStatus($"★ 恭喜同桌 {em.DisplayName} 在龙宫砸金蛋免费抱走 +{payout:N0} 灵币！");
                        break;
                    }
                    case "event:coop_resonance_ready":
                    {
                        _coopResonancePct = 100u;
                        _coopResonanceWidget?.SetProgress(100u, _inBlitz90s);
                        SetStatus("★ 全桌【四海龙魂合击阵】共鸣已满！点击右侧共鸣徽章即刻触发 1+1>3 满屏清场！");
                        break;
                    }
                    case "event:dragon_soul_ultimate":
                    {
                        string partners = obj["partners"]?.ToString() ?? $"{em.DisplayName} + 灵汐小玄龟";
                        long bonus = obj["coins"]?.GetInt64() ?? (_localBet * 36L);
                        PlayDragonSoulUltimateSpectacle(partners, bonus, null);
                        break;
                    }
                    case "event:slow_brain_directive":
                    {
                        string tactic = obj["tactic"]?.ToString() ?? "";
                        string line = obj["line"]?.ToString() ?? "";
                        if (!string.IsNullOrEmpty(line))
                            SetStatus($"【双脑军师·{tactic}】{em.DisplayName}：{line}");
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Buyu] Casual v5 event parse warning: {ex.Message}");
            }
        }

        private void AddActiveRoguePerkTitle(string title)
        {
            _tutorialOverlay?.NotifyPlayerPickedPerkOrAdjustedBet();
            if (!_activeRoguePerkTitles.Contains(title))
                _activeRoguePerkTitles.Add(title);
            if (_roguePerkLabel != null)
                _roguePerkLabel.text = "局内免费词条：" + string.Join(" · ", _activeRoguePerkTitles);
            if (_roguePerkPillGo != null)
                _roguePerkPillGo.SetActive(_activeRoguePerkTitles.Count > 0);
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
            foreach (var p in _popups)
            {
                if (p.TmpLabel != null) ReturnTmpPopupToPool(p.TmpLabel);
                if (p.Label != null) ReturnPopupToPool(p.Label);
            }
            _popups.Clear();
            _localLaserReady = false;
            if (_fireLaserBtnGo != null) _fireLaserBtnGo.SetActive(false);
            _activeRoguePerkTitles.Clear();
            if (_roguePerkPillGo != null) _roguePerkPillGo.SetActive(false);
            if (_rogueDraftModal != null) { Destroy(_rogueDraftModal.gameObject); _rogueDraftModal = null; }
            if (_bonusEggModal != null) { Destroy(_bonusEggModal.gameObject); _bonusEggModal = null; }
            if (_tutorialOverlay != null) { _tutorialOverlay.gameObject.SetActive(false); Destroy(_tutorialOverlay.gameObject); _tutorialOverlay = null; }
            if (_popupLayer != null)
            {
                foreach (var ultFx in _popupLayer.GetComponentsInChildren<BuyuDragonSoulUltimateFx>(true))
                {
                    ultFx.gameObject.SetActive(false);
                    Destroy(ultFx.gameObject);
                }
            }
            _hitstopTimer = 0f;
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
            if (_lobbyStatusPillGo != null) _lobbyStatusPillGo.SetActive(!_inTable && !string.IsNullOrWhiteSpace(msg));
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

        private void HandleThemeOrOrientationChanged(ThemeId theme, UiOrientation orientation)
        {
            if (_catalog == null) return;
            ApplyActiveThemeAndOrientation(theme, orientation);
        }

        private void FitHarborBackdrop(Image target)
        {
            if (target == null) return;
            var sprite = _catalog.LoadSprite(_catalog.GetHarborSceneId());
            if (sprite == null) return;
            target.sprite = sprite;
            var fitter = target.GetComponent<AspectRatioFitter>() ?? target.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }

#if BUYU_PACKAGED_WEBGL
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void BuyuFitViewport(int portrait);
#endif

        private void ApplyActiveThemeAndOrientation(ThemeId theme, UiOrientation orientation)
        {
            if (_catalog == null || _rootCanvasScaler == null) return;
            bool portrait = orientation == UiOrientation.Portrait;
            var manifest = BuyuThemeManager.Instance.GetLayoutManifest(orientation);

            _rootCanvasScaler.referenceResolution = new Vector2(manifest.referenceWidth, manifest.referenceHeight);
            _rootCanvasScaler.matchWidthOrHeight = portrait ? 0f : 1f;
#if BUYU_PACKAGED_WEBGL
            BuyuFitViewport(portrait ? 1 : 0);
#endif

            // Hot-swap full-bleed backdrops
            FitHarborBackdrop(_startHarborBg);
            FitHarborBackdrop(_lobbyHarborBg);
            if (_inTable && _seaBackdrop != null) _seaBackdrop.sprite = _catalog.LoadSprite(_catalog.GetSeaSpec(_currentSea).SceneAssetId);

            // Hot-swap Lobby chrome & apply independent Landscape (1x4) vs Portrait (2x2) Per-UI Explicit Anchors!
            if (_lobbyProfileImg != null)
            {
                _lobbyProfileImg.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3LobbyProfileScroll);
                BuyuThemeManager.ApplyExplicitNodeAnchor(_lobbyProfileImg.rectTransform, manifest, "TopLeftProfile");
            }
            for (int i = 0; i < _lobbySeaCardRoots.Count; i++)
            {
                var cardRt = _lobbySeaCardRoots[i];
                if (cardRt == null) continue;
                if (i < _lobbySeaCardShells.Count && _lobbySeaCardShells[i] != null)
                    _lobbySeaCardShells[i].sprite = _catalog.LoadSprite(BuyuArtCatalog.V3LobbySeaCardFrame);

                if (portrait)
                {
                    int col = i % 2;
                    int row = i / 2;
                    cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 1f);
                    cardRt.pivot = new Vector2(0.5f, 1f);
                    cardRt.localScale = Vector3.one * 0.84f;
                    cardRt.anchoredPosition = new Vector2(col == 0 ? -236f : 236f, row == 0 ? -352f : -940f);
                }
                else
                {
                    float[] xs = { -630f, -210f, 210f, 630f };
                    cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 1f);
                    cardRt.pivot = new Vector2(0.5f, 1f);
                    cardRt.localScale = Vector3.one;
                    cardRt.anchoredPosition = new Vector2(xs[i % 4], -182f);
                }
            }
            if (_lobbyNavDockImg != null)
            {
                _lobbyNavDockImg.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3LobbyBottomDock);
                var navRt = _lobbyNavDockImg.rectTransform;
                BuyuThemeManager.ApplyExplicitNodeAnchor(navRt, manifest, "LobbyDock");
                for (int i = 0; i < _lobbyDockButtons.Count; ++i)
                {
                    var button = _lobbyDockButtons[i];
                    var label = _lobbyDockLabels[i];
                    if (button == null || label == null) continue;
                    button.localScale = Vector3.one;
                    BuyuThemeManager.ApplyExplicitNodeAnchor(button, manifest, "LobbyDockIcon" + i);
                    BuyuThemeManager.ApplyExplicitNodeAnchor(label, manifest, "LobbyDockLabel" + i);
                }
            }

            // High-contrast ink adaptation on dark oak wood pills & dock slots in coc_cartoon
            bool darkWoodChrome = theme == ThemeId.CocCartoon;
            Color pillInk = darkWoodChrome ? BuyuUiToolkit.LightCream : BuyuUiToolkit.DarkInk;
            if (_lobbyJadeLabel != null) _lobbyJadeLabel.color = pillInk;
            if (_lobbyShardsLabel != null) _lobbyShardsLabel.color = pillInk;
            for (int i = 0; i < _lobbyDockLabels.Count; i++)
            {
                var txt = _lobbyDockLabels[i] != null ? _lobbyDockLabels[i].GetComponent<Text>() : null;
                if (txt != null)
                    txt.color = darkWoodChrome ? BuyuUiToolkit.LightCream : (i == 0 ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.DarkInk);
            }

            // Reposition Lobby Top-Right Pills & Medallions cleanly into 2 compact rows in Portrait (avoiding top-right mini-game capsule!)
            for (int i = 0; i < _lobbyTopPillsAndMedallions.Count; i++)
            {
                var img = _lobbyTopPillsAndMedallions[i];
                if (img == null) continue;
                img.sprite = _catalog.LoadSprite(i < 2 ? BuyuArtCatalog.V3LobbyCurrencyPill : BuyuArtCatalog.V3LobbyTopMedallion);
                if (portrait)
                {
                    if (i < 2)
                        img.rectTransform.anchoredPosition = new Vector2(-24f - (1 - i) * 242f, -142f);
                    else
                        img.rectTransform.anchoredPosition = new Vector2(-22f - (7 - i) * 90f, -214f);
                }
                else
                {
                    Vector2[] landPos =
                    {
                        new(-842f, -28f), new(-600f, -28f),
                        new(-492f, -14f), new(-398f, -14f), new(-304f, -14f),
                        new(-210f, -14f), new(-116f, -14f), new(-22f, -14f),
                    };
                    if (i < landPos.Length)
                        img.rectTransform.anchoredPosition = landPos[i];
                }
            }

            // Portrait art has five sockets. Keep secondary actions above the
            // rail, with the same contrast as the other floating shortcuts.
            for (int i = 0; i < _lobbyDockLabels.Count; ++i)
            {
                var text = _lobbyDockLabels[i].GetComponent<Text>();
                bool floating = portrait && i >= 5;
                var outline = text.GetComponent<Outline>();
                if (floating && outline == null) outline = BuyuUiToolkit.AddTextOutline(text);
                if (outline != null) outline.enabled = floating;
                text.color = floating || theme == ThemeId.CocCartoon ? BuyuUiToolkit.LightCream :
                    i == 0 ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.DarkInk;
            }

            // Hot-swap Table HUD chrome & apply independent Landscape vs Portrait Per-UI Explicit Anchors!
            if (_tableTopHeaderImg != null)
            {
                _tableTopHeaderImg.sprite = _catalog.LoadSprite(BuyuArtCatalog.TableTopHeaderBar);
                if (portrait)
                {
                    _tableTopHeaderImg.rectTransform.localScale = Vector3.one * 0.66f;
                    _tableTopHeaderImg.rectTransform.anchoredPosition = new Vector2(0f, -12f);
                }
                else
                {
                    _tableTopHeaderImg.rectTransform.localScale = Vector3.one;
                    _tableTopHeaderImg.rectTransform.anchoredPosition = new Vector2(0f, -2f);
                }
            }
            if (_tableBottomDockImg != null)
            {
                _tableBottomDockImg.sprite = _catalog.LoadSprite(BuyuArtCatalog.TableBottomControlDock);
                _tableBottomDockImg.rectTransform.anchoredPosition = new Vector2(0f, portrait ? 16f : 4f);
            }
            if (_tableRightDockImg != null)
            {
                _tableRightDockImg.sprite = _catalog.LoadSprite(BuyuArtCatalog.V3RightTacticalDock);
                _tableRightDockImg.rectTransform.anchoredPosition = new Vector2(portrait ? -8f : -10f, portrait ? 54f : 0f);
            }
            _coopResonanceWidget?.ApplyOrientationAnchor(null, orientation);

            Vector2[] seatAnchors = portrait
                ? new Vector2[] { new(0.24f, 0.135f), new(0.76f, 0.135f), new(0.24f, 0.80f), new(0.76f, 0.80f) }
                : new Vector2[] { new(0.195f, 0.105f), new(0.805f, 0.105f), new(0.215f, 0.728f), new(0.785f, 0.728f) };
            for (int i = 0; i < 4; i++)
            {
                if (_seatRigs[i]?.RootRect != null)
                {
                    _seatRigs[i].RootRect.anchorMin = _seatRigs[i].RootRect.anchorMax = seatAnchors[i];
                    _seatRigs[i].RootRect.localScale = Vector3.one * (portrait ? 0.82f : 1f);
                }
            }
        }

        private void AttachOrRefreshTutorialOverlay(bool forceReplay)
        {
            if (_tableSafeHudRt == null || _catalog == null) return;
            bool done = _profile != null && (_profile.tutorial_completed || _profile.tutorial_skipped);
            _tutorialOverlay = BuyuInteractiveTutorialOverlay.AttachIfNeeded(
                _tableSafeHudRt, _catalog, done, forceReplay,
                (action, step) =>
                {
                    if (_profile != null)
                    {
                        _profile.tutorial_step = step;
                        if (action == "skip") { _profile.tutorial_skipped = true; _profile.tutorial_completed = true; }
                        else if (action == "complete") { _profile.tutorial_completed = true; }
                    }
                    if (_metaApi != null)
                        StartCoroutine(_metaApi.UpdateTutorialAndPrefs(devPlayerId, action, step, "", "", _ => { }, _ => { }));
                });
        }

        private void TriggerCoopDragonSoulUltimate()
        {
            if (_coopResonancePct < 100u && !_offlineMode)
            {
                SetStatus($"【四海龙魂合击阵】当前共鸣 {_coopResonancePct}% · 与队友或免费伴宠小玄龟继续开火/施法即可蓄满！");
                return;
            }
            if (_offlineMode)
            {
                _tutorialOverlay?.NotifyPlayerTriggeredUltimateOrSword();
                string partner = "青云渔仙 + 灵汐小玄龟(伴宠协同)";
                var swept = new List<ulong>();
                long bonus = _localBet * 38L;
                foreach (var kv in _fishes)
                {
                    if (kv.Value != null && !kv.Value.IsBoss && !kv.Value.Capturing)
                    {
                        swept.Add(kv.Key);
                        bonus += _localBet * 6L;
                        if (swept.Count >= 8) break;
                    }
                }
                _localCoins += bonus;
                RefreshCannonHud();
                PlayDragonSoulUltimateSpectacle(partner, bonus, swept);
                return;
            }
            StartCoroutine(_metaApi.TriggerCoopUltimate(_activeRoomId, devPlayerId, resp =>
            {
                if (resp == null || resp.code != 0 || resp.result == null)
                {
                    SetStatus(resp?.error ?? "合体绝招尚未蓄满");
                    return;
                }
                _tutorialOverlay?.NotifyPlayerTriggeredUltimateOrSword();
                PlayDragonSoulUltimateSpectacle(resp.result.partner_summary, resp.result.total_bonus_coins, resp.result.swept_fish_ids);
            }, err => SetStatus($"合体绝招请求失败: {err}")));
        }

        private void PlayDragonSoulUltimateSpectacle(string partnerSummary, long bonusCoins, List<ulong> sweptIds)
        {
            _coopResonancePct = 0u;
            _coopResonanceWidget?.SetProgress(0u, _inBlitz90s);
            _audio?.PlayJackpot();
            _audio?.PlayShockwave();
            TriggerHitstop(0.048f);
            AddScreenShake(0.88f);
            _seatRigs[_localSeatIndex]?.PlayCompanionCheer();
            BuyuDragonSoulUltimateFx.Play(_popupLayer, _catalog, partnerSummary, bonusCoins);

            Vector2 seatPos = _seatRigs[_localSeatIndex].GetTurretStagePosition(_stageRect);
            if (sweptIds != null)
            {
                foreach (ulong fid in sweptIds)
                {
                    if (_fishes.TryGetValue(fid, out var f) && f != null)
                    {
                        _fishes.Remove(fid);
                        SpawnFlyingCoins(f.GetBodyCenterStagePosition(), seatPos, 4);
                        f.PlayCapture(() => { if (f != null) Destroy(f.gameObject); });
                    }
                }
            }
            SetStatus($"★ 【四海龙魂合击阵】1+1>3 满屏清场！({partnerSummary}) 狂揽 +{bonusCoins:N0} 灵币！");
        }

        public void OpenWorkshopAndBlitzModal()
        {
            _panels?.CloseAll();
            if (_workshopModal != null) { Destroy(_workshopModal.gameObject); _workshopModal = null; }

            var templates = PveWorkshopTemplateDto.CreateBuiltInDefaults();
            var providers = new List<FreeLlmProviderStatusDto>();

            void RenderHub()
            {
                if (_workshopModal != null) Destroy(_workshopModal.gameObject);
                _workshopModal = BuyuSignatureV6Modals.OpenWorkshopAndBlitzHub(
                    _overlayRoot, _catalog, templates, providers,
                    code =>
                    {
                        if (string.IsNullOrWhiteSpace(code)) { SetStatus("请输入 6 位码（如 WK8L2P）"); return; }
                        JoinBySixCharCode(code);
                    },
                    (seaZone, duelCode) => StartBlitz90sOnlineOrOffline(seaZone, duelCode),
                    customTpl =>
                    {
                        StartCoroutine(_metaApi.SaveWorkshopTemplate(devPlayerId, devDisplayName, customTpl, resp =>
                        {
                            if (resp == null || resp.code != 0 || resp.template_code?.Length != 6 ||
                                !resp.template_code.StartsWith("WK", StringComparison.Ordinal))
                            {
                                SetStatus(resp?.error ?? "工坊未保存，请重试");
                                return;
                            }
                            GUIUtility.systemCopyBuffer = resp.template_code;
                            SetStatus($"已复制工坊码【{resp.template_code}】");
                            JoinBySixCharCode(resp.template_code);
                        }, _ => SetStatus("工坊未保存，请联网后重试")));
                    },
                    () => { if (_workshopModal != null) { Destroy(_workshopModal.gameObject); _workshopModal = null; } });
            }

            RenderHub();
            StartCoroutine(_metaApi.ListWorkshopTemplates(r =>
            {
                if (r?.templates != null && r.templates.Count > 0) { templates = r.templates; if (_workshopModal != null) RenderHub(); }
            }, _ => { }));
            StartCoroutine(_metaApi.GetFreeLlmStatus(r =>
            {
                if (r?.providers != null && r.providers.Count > 0) { providers = r.providers; if (_workshopModal != null) RenderHub(); }
            }, _ => { }));
        }

        private void JoinBySixCharCode(string code)
        {
            if (_cityGate?.Busy == true) return;
            code = code.Trim().ToUpperInvariant();
            if (code.Length != 6) { SetStatus("请输入 6 位码"); return; }
            if (_workshopModal != null) { Destroy(_workshopModal.gameObject); _workshopModal = null; }
            // A preview never creates a room. Do not spend a ticket or start the
            // challenger's 90 seconds while waiting for a download decision.
            StartCoroutine(_metaApi.PreviewShare(devPlayerId, code, preview =>
            {
                if (preview == null || preview.code != 0 || preview.sea_zone < 1 || preview.sea_zone > 4)
                {
                    SetStatus(preview?.error ?? "分享码无效或房间已结束");
                    return;
                }
                StartCoroutine(EnsureSeaArtPreloaded((DomainSeaZone)preview.sea_zone, () =>
                {
                    StartCoroutine(_metaApi.JoinBySixCharCode(devPlayerId, devDisplayName, devPortraitIndex, code,
                        ConnectWithSixCharAssignment, _ => SetStatus("未能加入，请联网后重试")));
                }));
            }, _ => SetStatus("暂时无法验证分享码，请联网后重试")));
        }

        private void StartBlitz90sOnlineOrOffline(uint seaZone, string duelCode)
        {
            if (!string.IsNullOrWhiteSpace(duelCode)) { JoinBySixCharCode(duelCode); return; }
            if (_cityGate?.Busy == true) return;
            if (_workshopModal != null) { Destroy(_workshopModal.gameObject); _workshopModal = null; }
            var sea = seaZone >= 1 && seaZone <= 4 ? (DomainSeaZone)seaZone : DomainSeaZone.SpiritCoral;
            StartCoroutine(EnsureSeaArtPreloaded(sea, () =>
            {
                StartCoroutine(_metaApi.StartBlitz90s(devPlayerId, devDisplayName, devPortraitIndex, (uint)sea, "",
                    ConnectWithSixCharAssignment, _ =>
                    {
                        _inBlitz90s = true;
                        _blitzTimerSec = 90f;
                        _localFeverUntilMs = NowServerMs + 10000UL;
                        EnterSeaOfflineCore(sea);
                        SetStatus("90 秒离线练习，不生成挑衅码");
                    }));
            }));
        }

        private void ConnectWithSixCharAssignment(SixCharJoinResponse resp)
        {
            if (resp == null || resp.code != 0 || resp.room_id == 0)
            {
                SetStatus(resp?.error ?? "入桌失败，请重试");
                return;
            }
            var sea = (DomainSeaZone)Math.Max(1u, resp.sea_zone);
            StartCoroutine(EnsureSeaArtPreloaded(sea, () => ConnectPreparedAssignment(resp),
                () => { _inBlitz90s = false; _blitzTimerSec = 0; }));
        }

        private void ConnectPreparedAssignment(SixCharJoinResponse resp)
        {
            var sea = (DomainSeaZone)Math.Max(1u, resp.sea_zone);
            _currentSea = sea;
            _offlineMode = false;
            _activeRoomId = resp.room_id;
            _localSeatIndex = resp.seat_index;
            _inBlitz90s = resp.duration_sec > 0;
            _blitzTimerSec = resp.duration_sec;
            OpenTableBackdrop(sea);
            var kind = GetActiveTransportKind();
            int port = (int)(kind == TransportKind.WebSocket ? resp.battle_ws_port : resp.battle_tcp_port);
            var endpoint = new TransportEndpoint(kind, resp.battle_host, port, "/ws", resp.battle_ws_tls);
            byte[] payload = Convert.FromBase64String(resp.ticket_payload ?? string.Empty);
            byte[] sig = Convert.FromBase64String(resp.ticket_signature ?? string.Empty);
            var assignment = new FishingTicketAssignment(resp.room_id, resp.sea_zone, resp.seat_index, endpoint, payload, sig, resp.ticket_deadline_sec);
            var verifyReq = new FishingTokenVerifyRequest
            {
                RoomId = resp.room_id,
                PlayerId = devPlayerId,
                DisplayName = devDisplayName,
                PortraitIndex = devPortraitIndex,
                TicketPayload = ByteString.CopyFrom(payload),
                TicketSignature = ByteString.CopyFrom(sig),
            };
            SetStatus(resp.message ?? $"已通过 6 位码【{resp.room_code}】秒入房间 #{resp.room_id}！");
            _session.FishingLink.ConnectToRoom(assignment, verifyReq.ToByteArray());
        }

        private void FinishBlitz90sMatch()
        {
            if (_offlineMode || _activeRoomId == 0)
            {
                ShowLobby();
                SetStatus("离线练习结束，不生成挑衅码");
                return;
            }
            ulong roomId = _activeRoomId;
            void Failed(string error)
            {
                if (!_inTable || _activeRoomId != roomId) return;
                BuyuUiToolkit.ShowConfirmDialog(_overlayRoot, _catalog, "结算中断",
                    "未取得本局挑衅码，可重试结算。", FinishBlitz90sMatch, "重试", LeaveTableToLobby, "离桌");
            }
            StartCoroutine(_metaApi.SettleBlitz90s(roomId, devPlayerId, resp =>
            {
                if (!_inTable || _activeRoomId != roomId) return;
                if (resp == null || resp.code != 0 || resp.result == null || resp.result.room_id != roomId)
                {
                    Failed(resp?.error);
                    return;
                }
                _lastBlitzResult = resp.result;
                if (resp.profile != null) ApplyProfileDto(resp.profile);
                LeaveTableToLobby();
            }, Failed));
        }

#if UNITY_EDITOR
        /// <summary>Editor-only visual audit helper to inspect Start, Lobby, Table (populated multiplayer HUD), and Modal screens.</summary>
        public bool IsVisualAuditReady => _ready;
        public void VisualAuditShowStart()
        {
            if (_loadingRoot != null) _loadingRoot.SetActive(false);
            ShowStartScreen();
        }
        public void VisualAuditShowLoading()
        {
            VisualAuditCloseModals();
            _inTable = false;
            if (_startRoot != null) _startRoot.SetActive(false);
            if (_lobbyRoot != null) _lobbyRoot.SetActive(false);
            if (_tableRoot != null) _tableRoot.SetActive(false);
            if (_loadingRoot != null)
            {
                _loadingRoot.SetActive(true);
                SetLoadingProgress(0.68f, "正在进入渔场", "合理使用锁定，可优先捕捉目标鱼。");
            }
        }
        public void VisualAuditShowLobby()
        {
            if (_loadingRoot != null) _loadingRoot.SetActive(false);
            ShowLobby();
            if (_lobbyStatusPillGo != null) _lobbyStatusPillGo.SetActive(false);
        }
        public void VisualAuditOpenShopModal() => _panels?.OpenShopPanel("cosmetics");
        public void VisualAuditOpenEncyclopediaModal() => _panels?.OpenEncyclopediaPanel();
        public void VisualAuditOpenRotationModal() => _panels?.OpenRotationAndSealPanel();
        public void VisualAuditOpenRoomsModal() => _panels?.OpenRoomsPanel(DomainSeaZone.ShallowShores);
        public void VisualAuditOpenSettingsModal() => _panels?.OpenSettingsPanel(false);
        public void VisualAuditOpenCannonsModal() => _panels?.OpenCannonsPanel();
        public void VisualAuditOpenBagModal() => _panels?.OpenBagPanel();
        public void VisualAuditOpenSkillsModal() => _panels?.OpenSkillsPanel(0);
        public void VisualAuditOpenTasksModal() => _panels?.OpenTasksPanel(false);
        public void VisualAuditOpenSignInModal() => _panels?.OpenSignInPanel();
        public void VisualAuditOpenEventsModal() => _panels?.OpenEventsPanel(false);
        public void VisualAuditOpenMailModal() => _panels?.OpenMailPanel();
        public void VisualAuditOpenFriendsModal() => _panels?.OpenFriendsPanel();
        public void VisualAuditOpenRankingModal() => _panels?.OpenRankingPanel("coins");
        public void VisualAuditOpenProfileModal() => _panels?.OpenProfilePanel("三国");
        public void VisualAuditOpenSettlementModal()
        {
            var sample = new FishingLeaveTableResponse
            {
                TotalCaught = 36,
                ShotsFired = 64,
                CoinsSpent = 640,
                CoinsWon = 3440,
                ShardsGained = 12,
                ShellsGained = 8,
                FinalCoins = _profile != null ? _profile.coins : 23850,
            };
            sample.Catches.Add(new CaughtSpeciesCount { SpeciesIndex = 1, ActorId = "01-qingqi", Count = 12, TotalCoins = 480 });
            sample.Catches.Add(new CaughtSpeciesCount { SpeciesIndex = 2, ActorId = "02-jinwei", Count = 8, TotalCoins = 560 });
            sample.Catches.Add(new CaughtSpeciesCount { SpeciesIndex = 4, ActorId = "04-shenxian", Count = 6, TotalCoins = 600 });
            sample.Catches.Add(new CaughtSpeciesCount { SpeciesIndex = 15, ActorId = "15-haigui", Count = 4, TotalCoins = 720 });
            sample.Catches.Add(new CaughtSpeciesCount { SpeciesIndex = 22, ActorId = "22-jinli", Count = 3, TotalCoins = 640 });
            sample.Catches.Add(new CaughtSpeciesCount { SpeciesIndex = 34, ActorId = "34-jinlongli", Count = 3, TotalCoins = 440 });
            _panels?.OpenSettlementPanel(sample, ShowLobby);
        }
        public void VisualAuditOpenThemeModal() => _panels?.OpenTableThemeSwitcherModal(1001UL);
        public void VisualAuditOpenThemePackageSelectorModal() => _panels?.OpenThemePackageSelectorModal();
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
            if (_workshopModal != null)
            {
                Destroy(_workshopModal.gameObject);
                _workshopModal = null;
            }
            if (_cloneVoteModal != null)
            {
                Destroy(_cloneVoteModal.gameObject);
                _cloneVoteModal = null;
            }
            if (_rogueDraftModal != null)
            {
                Destroy(_rogueDraftModal.gameObject);
                _rogueDraftModal = null;
            }
            if (_bonusEggModal != null)
            {
                Destroy(_bonusEggModal.gameObject);
                _bonusEggModal = null;
            }
        }

        public void VisualAuditOpenRogueDraftModal()
        {
            VisualAuditCloseModals();
            var sample = new List<RoguePerkDto>
            {
                new() { id = "ricochet_plus", title = "连环折跃", tag = "清屏扩散", desc = "紫电/灵爆/漩涡清屏上限 +1 条，爆金节奏更顺畅" },
                new() { id = "fever_surge", title = "仙气狂涌", tag = "极速狂暴", desc = "捕鱼仙气蓄力 +35%，狂暴持续额外延长 2.5 秒" },
                new() { id = "boss_breaker", title = "斩龙破甲", tag = "首领特攻", desc = "对海域 Boss 伤害 +22%，破绽期连击更畅快" },
            };
            _rogueDraftModal = BuyuRogueDraftModal.Show(_overlayRoot, _catalog, sample, _ => { _rogueDraftModal = null; });
        }

        public void VisualAuditSetThemeAndOrientation(ThemeId theme, UiOrientation orientation)
        {
            BuyuThemeManager.Instance.SetTheme(theme);
            BuyuThemeManager.Instance.SetOrientation(orientation);
            ApplyActiveThemeAndOrientation(theme, orientation);
        }

        public void VisualAuditOpenWorkshopModal()
        {
            VisualAuditCloseModals();
            OpenWorkshopAndBlitzModal();
        }

        public void VisualAuditShowTutorialAndResonanceTable(bool triggerDragonSoulSpectacle)
        {
            VisualAuditShowPopulatedTable();
            _coopResonancePct = 100u;
            _coopResonanceWidget?.SetProgress(100u, true);
            AttachOrRefreshTutorialOverlay(forceReplay: true);
            if (triggerDragonSoulSpectacle)
            {
                if (_tutorialOverlay != null)
                {
                    _tutorialOverlay.gameObject.SetActive(false);
                    Destroy(_tutorialOverlay.gameObject);
                    _tutorialOverlay = null;
                }
                BuyuDragonSoulUltimateFx.Play(_popupLayer, _catalog, "青云渔仙 + 天蓬招财君 + 灵汐小玄龟", 12800);
            }
        }

        public void VisualAuditOpenBonusEggModal()
        {
            VisualAuditCloseModals();
            _bonusEggModal = BuyuBonusEggModal.Show(_overlayRoot, _catalog, "金龙锦鲤", 3200, (_, _) => { });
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
                FishId = ++_offlineNextId, SpeciesIndex = 15, ActorId = _catalog.ResolveFishActorId(15, null),
                SpawnTimeMs = NowServerMs - 5500UL, DurationMs = 15000,
                Multiplier = 20, IsBoss = false, MaxHp = 1, CurHp = 1,
                StartX = -720f, StartY = 140f, CtrlX = -180f, CtrlY = 160f, EndX = 680f, EndY = 120f,
                SpecialTag = (FishSpecialTag)5, // V5 一网打尽金玉圈环
            });
            SpawnFishFromProto(new FishEntityInfo
            {
                FishId = ++_offlineNextId, SpeciesIndex = 18, ActorId = _catalog.ResolveFishActorId(18, null),
                SpawnTimeMs = NowServerMs - 5800UL, DurationMs = 16000,
                Multiplier = 60, IsBoss = false, MaxHp = 1, CurHp = 1,
                StartX = 760f, StartY = -130f, CtrlX = 240f, CtrlY = -110f, EndX = -740f, EndY = -120f,
                SpecialTag = (FishSpecialTag)7, // V5 玄涡黑洞蟹
            });
            SpawnFishFromProto(new FishEntityInfo
            {
                FishId = ++_offlineNextId, SpeciesIndex = 34, ActorId = "34-jinlongli",
                SpawnTimeMs = NowServerMs - 6000UL, DurationMs = 16000,
                Multiplier = 100, IsBoss = true, MaxHp = 1200, CurHp = 1128,
                StartX = -400f, StartY = -30f, CtrlX = 0f, CtrlY = 10f, EndX = 400f, EndY = -20f,
            });
            AddActiveRoguePerkTitle("连环折跃");
            AddActiveRoguePerkTitle("仙气狂涌");
            RefreshCannonHud();
            SetStatus("私密桌 #1001 · 青澜浅海 · 【金潮 · 锋芒周】阴潮易势：大鱼/Boss 收益 2×");
        }
#endif
    }
}
