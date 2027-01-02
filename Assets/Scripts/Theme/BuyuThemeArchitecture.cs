using System;
using System.Collections.Generic;
using Buyu;
using BuyuClient.Art;
using UnityEngine;
using UnityEngine.UI;

namespace BuyuClient.Theme
{
    public enum ThemeId
    {
        DaoQ = 0,       // dao_q: 道家 Q 版国风 (朱砂/鎏金/青玉/宣纸 + 仙山龙宫)
        CocCartoon = 1, // coc_cartoon: 欧美明亮奇幻卡通风 (暖木/石砖/黄铜铆钉 + 翡翠海湾, 100% 原创)
        Native = 2,     // native: 深海琉璃珊瑚幻海原生风 (珍珠母贝/玫瑰珊瑚/海蓝琉璃 + 水晶珊瑚宫)
    }

    public enum UiOrientation
    {
        Landscape = 0, // 1920x1080 independent layout (PC / Steam / Console / Tablet / Landscape Mini-Game)
        Portrait = 1,  // 1080x1920 independent layout (One-hand Mobile / Portrait Mini-Game)
    }

    public enum SafeAreaScope
    {
        None = 0,
        StretchFull = 1,
        TopAndCapsule = 2,
        BottomHomeBar = 3,
        FullSafeArea = 4,
    }

    [Serializable]
    public sealed class PerUiAnchorNode
    {
        public string nodeId;
        public string anchorPreset; // StretchFull | TopCenter | TopStretch | TopLeft | TopRight | BottomCenter | BottomStretch | BottomLeft | BottomRight | MiddleCenter | MiddleRight
        public float[] anchorMin = { 0.5f, 0.5f };
        public float[] anchorMax = { 0.5f, 0.5f };
        public float[] pivot = { 0.5f, 0.5f };
        public float[] anchoredPos = { 0f, 0f };
        public float[] sizeDelta = { 100f, 100f };
        public string safeAreaScope = "FullSafeArea";
    }

    [Serializable]
    public sealed class ThemeOrientationLayoutManifest
    {
        public string themeId = "dao_q";
        public string orientation = "landscape";
        public int referenceWidth = 1920;
        public int referenceHeight = 1080;
        public float matchWidthOrHeight = 1f;
        public int[] modalShellSize = { 1680, 944 };
        public int[] modalTitleRect = { 572, 44, 536, 72 };
        public int[] modalCloseRect = { 1512, 44, 116, 116 };
        public int[] modalContentRect = { 134, 148, 1412, 712 };
        public List<PerUiAnchorNode> nodes = new();
    }

    [Serializable]
    public sealed class ThemeAssetEntry
    {
        public string logicalKey;
        public string assetId;
        public string atlasName;
        public string spriteName;
    }

    [Serializable]
    public sealed class ThemeManifest
    {
        public string themeKey = "dao_q";
        public string displayName = "道家Q版国风";
        public string primaryTintHex = "#1E6F5C";
        public string inkColorHex = "#2C1E14";
        public string accentGoldHex = "#F5C76B";
        public List<ThemeAssetEntry> entries = new();
    }

    /// <summary>
    /// Decouples all UI shells, SpriteAtlas V2 icons, 2D skeletal character/pet skins,
    /// 3D material swaps, and sea maps from concrete theme paths.
    /// </summary>
    public interface IThemeAssetResolver
    {
        ThemeId DefaultPriorityTheme { get; }
        ThemeId ActiveTheme { get; }
        UiOrientation ActiveOrientation { get; }
        string ActiveThemeKey { get; }
        bool IsSingleThemeLocked { get; }
        IReadOnlyList<ThemeId> AvailableThemes { get; }

        void SetTheme(ThemeId theme);
        void SetOrientation(UiOrientation orientation);
        string ResolveAssetId(string logicalOrCatalogId);
        Sprite ResolveSprite(BuyuArtCatalog catalog, string logicalOrCatalogId);
        ThemeOrientationLayoutManifest GetLayoutManifest(UiOrientation orientation);
    }

    public sealed class BuyuThemeManager : IThemeAssetResolver
    {
        [Serializable]
        private sealed class LocalThemeBuildConfig
        {
            public string default_theme = "dao_q";
            public string orientation = "both";
            public bool allow_runtime_theme_switch = true;
        }

        private static BuyuThemeManager _instance;
        public static BuyuThemeManager Instance => _instance ??= new BuyuThemeManager();

        public event Action<ThemeId, UiOrientation> OnThemeOrOrientationChanged;

        public ThemeId DefaultPriorityTheme { get; private set; } = ThemeId.DaoQ;
        public string DefaultPriorityThemeKey => ToThemeKey(DefaultPriorityTheme);
        public ThemeId ActiveTheme { get; private set; }
        public UiOrientation ActiveOrientation { get; private set; }

        public string ActiveThemeKey => ToThemeKey(ActiveTheme);

        public bool IsSingleThemeLocked
        {
            get
            {
                if (CityPackageGate.Settings != null) return !CityPackageGate.Settings.allow_runtime_theme_switch;
#if (GAME_THEME_DAO_Q || GAME_THEME_COC_CARTOON || GAME_THEME_NATIVE) && !GAME_THEME_ALL
                return true;
#else
                return false;
#endif
            }
        }

        private readonly List<ThemeId> _availableThemes = new();
        public IReadOnlyList<ThemeId> AvailableThemes => _availableThemes;

        private readonly Dictionary<ThemeId, Dictionary<string, string>> _themeOverrides = new();
        private readonly Dictionary<(ThemeId, UiOrientation), ThemeOrientationLayoutManifest> _layouts = new();

        private BuyuThemeManager()
        {
#if GAME_THEME_COC_CARTOON && !GAME_THEME_ALL
            DefaultPriorityTheme = ActiveTheme = ThemeId.CocCartoon;
            _availableThemes.Add(ThemeId.CocCartoon);
#elif GAME_THEME_NATIVE && !GAME_THEME_ALL
            DefaultPriorityTheme = ActiveTheme = ThemeId.Native;
            _availableThemes.Add(ThemeId.Native);
#elif GAME_THEME_DAO_Q && !GAME_THEME_ALL
            DefaultPriorityTheme = ActiveTheme = ThemeId.DaoQ;
            _availableThemes.Add(ThemeId.DaoQ);
#else
            var localCfg = TryReadLocalBuildConfig();
            DefaultPriorityTheme = ParseThemeKey(localCfg?.default_theme ?? "dao_q");
            ActiveTheme = LoadSavedThemeForDefault(DefaultPriorityTheme);
            _availableThemes.Add(ThemeId.DaoQ);
            _availableThemes.Add(ThemeId.CocCartoon);
            _availableThemes.Add(ThemeId.Native);
#endif

#if GAME_ORIENTATION_PORTRAIT && !GAME_ORIENTATION_BOTH
            ActiveOrientation = UiOrientation.Portrait;
#elif GAME_ORIENTATION_LANDSCAPE && !GAME_ORIENTATION_BOTH
            ActiveOrientation = UiOrientation.Landscape;
#else
            ActiveOrientation = LoadSavedOrientation();
#endif
            var boot = CityPackageGate.Settings;
            if (boot != null)
            {
                _availableThemes.Clear();
                DefaultPriorityTheme = ParseThemeKey(boot.default_theme);
                ActiveTheme = DefaultPriorityTheme;
                if (boot.allow_runtime_theme_switch)
                {
                    _availableThemes.AddRange(new[] { ThemeId.DaoQ, ThemeId.CocCartoon, ThemeId.Native });
                    ActiveTheme = LoadSavedThemeForDefault(DefaultPriorityTheme);
                }
                else _availableThemes.Add(ActiveTheme);
                ActiveOrientation = boot.orientation == "both" ? LoadSavedOrientation() : ParseOrientation(boot.orientation);
            }
            BuildBuiltInThemeTables();
        }

        private static LocalThemeBuildConfig TryReadLocalBuildConfig()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            try
            {
                string cfgPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../config/theme_build_config.json"));
                if (System.IO.File.Exists(cfgPath))
                    return JsonUtility.FromJson<LocalThemeBuildConfig>(System.IO.File.ReadAllText(cfgPath));
            }
            catch { }
#endif
            return null;
        }

        public static string ToThemeKey(ThemeId id) => id switch
        {
            ThemeId.CocCartoon => "coc_cartoon",
            ThemeId.Native     => "native",
            _                  => "dao_q",
        };

        public static string ToThemeDisplayName(ThemeId id) => id switch
        {
            ThemeId.CocCartoon => "欧美奇幻卡通 (COC)",
            ThemeId.Native     => "深海琉璃幻海 (原生)",
            _                  => "道家Q版国风 (仙渔)",
        };

        public static ThemeId ParseThemeKey(string raw) => (raw ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "coc_cartoon" or "coc" => ThemeId.CocCartoon,
            "native" or "ocean"    => ThemeId.Native,
            _                      => ThemeId.DaoQ,
        };

        public static UiOrientation ParseOrientation(string raw) => (raw ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "portrait" or "vertical" => UiOrientation.Portrait,
            _                        => UiOrientation.Landscape,
        };

        private static ThemeId LoadSavedThemeForDefault(ThemeId buildDefault)
        {
            try
            {
                string scopedKey = "buyu_selected_theme_" + ToThemeKey(buildDefault);
                if (PlayerPrefs.HasKey(scopedKey))
                    return ParseThemeKey(PlayerPrefs.GetString(scopedKey, ToThemeKey(buildDefault)));
                return buildDefault;
            }
            catch { return buildDefault; }
        }

        private static UiOrientation LoadSavedOrientation()
        {
            try
            {
                string saved = PlayerPrefs.GetString("buyu_active_orientation", "");
                if (!string.IsNullOrEmpty(saved)) return ParseOrientation(saved);
                return Screen.height > Screen.width ? UiOrientation.Portrait : UiOrientation.Landscape;
            }
            catch { return UiOrientation.Landscape; }
        }

        public void SetTheme(ThemeId theme)
        {
            if (IsSingleThemeLocked && !_availableThemes.Contains(theme))
                return;
            if (ActiveTheme == theme) return;
            ActiveTheme = theme;
            try
            {
                string key = ToThemeKey(theme);
                PlayerPrefs.SetString("buyu_active_theme", key);
                PlayerPrefs.SetString("buyu_selected_theme_" + DefaultPriorityThemeKey, key);
            }
            catch { }
            OnThemeOrOrientationChanged?.Invoke(ActiveTheme, ActiveOrientation);
        }

        public void SetOrientation(UiOrientation orientation)
        {
            if (CityPackageGate.Settings != null && CityPackageGate.Settings.orientation != "both") return;
            if (ActiveOrientation == orientation) return;
            ActiveOrientation = orientation;
            try { PlayerPrefs.SetString("buyu_active_orientation", orientation == UiOrientation.Portrait ? "portrait" : "landscape"); } catch { }
            OnThemeOrOrientationChanged?.Invoke(ActiveTheme, ActiveOrientation);
        }

        public string ResolveAssetId(string logicalOrCatalogId)
        {
            if (string.IsNullOrEmpty(logicalOrCatalogId))
                return logicalOrCatalogId;

            string tKey = ActiveThemeKey;
            bool isPortrait = ActiveOrientation == UiOrientation.Portrait;

            // 1. Portrait orientation-specific shell overrides (strictly separate Portrait assets, NEVER squashed Landscape!)
            if (isPortrait)
            {
                string portraitCandidate = logicalOrCatalogId switch
                {
                    BuyuArtCatalog.V3ModalWindowShell1680 or BuyuArtCatalog.ModalWindowShell1680 or "ui/modal_shell"
                        => $"themes/{tKey}/ui/portrait/modal-shell",
                    BuyuArtCatalog.TableTopHeaderBar or "ui/top_header"
                        => $"themes/{tKey}/ui/portrait/top-header",
                    BuyuArtCatalog.TableBottomControlDock or BuyuArtCatalog.V3LobbyBottomDock or "ui/bottom_dock"
                        => $"themes/{tKey}/ui/portrait/bottom-dock",
                    _ => null,
                };
                if (!string.IsNullOrEmpty(portraitCandidate))
                    return portraitCandidate;
            }

            // 2. Logical key syntax: ui/<panel>, icon/<key>, character/<id>, map/<stage>
            if (logicalOrCatalogId.StartsWith("map/", StringComparison.Ordinal))
            {
                if (ActiveTheme != ThemeId.DaoQ)
                    return $"themes/{tKey}/maps/sea-stage";
                string stage = logicalOrCatalogId.Substring(4);
                return $"scenes/scene-{stage}";
            }
            if (logicalOrCatalogId.StartsWith("character/", StringComparison.Ordinal))
            {
                string cid = logicalOrCatalogId.Substring("character/".Length);
                return $"themes/{tKey}/characters/{cid}";
            }
            if (logicalOrCatalogId.StartsWith("ui/", StringComparison.Ordinal) && _themeOverrides.TryGetValue(ActiveTheme, out var map) && map.TryGetValue(logicalOrCatalogId, out var mappedUi))
            {
                return mappedUi;
            }

            // 3. Automatic canonical catalog remap for COC Cartoon & Native Pearlescent Coral themes
            if (ActiveTheme != ThemeId.DaoQ && _themeOverrides.TryGetValue(ActiveTheme, out var overrides) &&
                overrides.TryGetValue(logicalOrCatalogId, out var themedId))
            {
                return themedId;
            }

            return logicalOrCatalogId;
        }

        public Sprite ResolveSprite(BuyuArtCatalog catalog, string logicalOrCatalogId)
        {
            if (catalog == null || string.IsNullOrEmpty(logicalOrCatalogId))
                return null;

            string targetId = ResolveAssetId(logicalOrCatalogId);

            // Priority 1: Unity SpriteAtlas V2 Icon & UI Common Atlas batching (`SpriteAtlas.GetSprite(key)`)
            var atlasSprite = BuyuSpriteAtlasRegistry.TryGetSprite(ActiveThemeKey, targetId);
            if (atlasSprite != null)
                return atlasSprite;
            if (!string.Equals(targetId, logicalOrCatalogId, StringComparison.Ordinal))
            {
                atlasSprite = BuyuSpriteAtlasRegistry.TryGetSprite(ActiveThemeKey, logicalOrCatalogId);
                if (atlasSprite != null)
                    return atlasSprite;
            }

            // Priority 2: Theme-resolved catalog asset (e.g. large 1680x944 / 960x1060 shells & 1920x1080 sea maps)
            if (catalog.HasAsset(targetId))
                return catalog.LoadSprite(targetId);

            // Priority 3: Safe fallback to canonical baseline asset so missing optional overrides never crash
            if (catalog.HasAsset(logicalOrCatalogId))
                return catalog.LoadSprite(logicalOrCatalogId);

            return null;
        }

        public ThemeOrientationLayoutManifest GetLayoutManifest(UiOrientation orientation)
        {
            var key = (ActiveTheme, orientation);
            if (_layouts.TryGetValue(key, out var cached) && cached != null)
                return cached;

            string orientStr = orientation == UiOrientation.Portrait ? "portrait" : "landscape";
            string resPath = $"Buyu/Themes/{ActiveThemeKey}/layout.{orientStr}";
            var ta = Resources.Load<TextAsset>(resPath);
            ThemeOrientationLayoutManifest parsed = null;
            if (ta != null && !string.IsNullOrWhiteSpace(ta.text))
            {
                try { parsed = JsonUtility.FromJson<ThemeOrientationLayoutManifest>(ta.text); }
                catch { parsed = null; }
            }
            parsed ??= CreateDefaultAnchorContract(ActiveThemeKey, orientation);
            _layouts[key] = parsed;
            return parsed;
        }

        private void BuildBuiltInThemeTables()
        {
            foreach (var theme in new[] { ThemeId.CocCartoon, ThemeId.Native })
            {
                string tk = ToThemeKey(theme);
                var d = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    // Full-bleed maps
                    ["scenes/scene-harbor"]  = $"themes/{tk}/maps/sea-stage",
                    ["scenes/scene-shallow"] = $"themes/{tk}/maps/sea-stage",
                    ["scenes/scene-coral"]   = $"themes/{tk}/maps/sea-stage",
                    ["scenes/scene-deep"]    = $"themes/{tk}/maps/sea-stage",
                    ["scenes/scene-palace"]  = $"themes/{tk}/maps/sea-stage",

                    // Landscape 1:1 UI shells & controls
                    [BuyuArtCatalog.V3ModalWindowShell1680]      = $"themes/{tk}/ui/landscape/modal-shell-1680x944",
                    [BuyuArtCatalog.ModalWindowShell1680]        = $"themes/{tk}/ui/landscape/modal-shell-1680x944",
                    [BuyuArtCatalog.TableTopHeaderBar]           = $"themes/{tk}/ui/landscape/top-header",
                    [BuyuArtCatalog.TableBottomControlDock]      = $"themes/{tk}/ui/landscape/bottom-dock",
                    [BuyuArtCatalog.V3LobbyBottomDock]           = $"themes/{tk}/ui/landscape/bottom-dock",
                    [BuyuArtCatalog.V3LobbySeaCardFrame]         = $"themes/{tk}/ui/landscape/sea-card-frame",
                    [BuyuArtCatalog.LobbySeaCardShell]           = $"themes/{tk}/ui/landscape/sea-card-frame",
                    [BuyuArtCatalog.V3LobbyProfileScroll]        = $"themes/{tk}/ui/landscape/card-normal",
                    [BuyuArtCatalog.V3LobbyCurrencyPill]         = $"themes/{tk}/ui/landscape/currency-pill",
                    [BuyuArtCatalog.V3CardIvoryNormal]           = $"themes/{tk}/ui/landscape/card-normal",
                    [BuyuArtCatalog.V3CardIvorySelected]         = $"themes/{tk}/ui/landscape/card-normal",
                    [BuyuArtCatalog.V4CardGrandGold]             = $"themes/{tk}/ui/landscape/card-normal",
                    [BuyuArtCatalog.V3DetailPanelIvory]          = $"themes/{tk}/ui/landscape/card-normal",
                    [BuyuArtCatalog.V3RowCleanIvory]             = $"themes/{tk}/ui/landscape/tab-normal",
                    [BuyuArtCatalog.V3RowCleanSelected]          = $"themes/{tk}/ui/landscape/tab-selected",
                    [BuyuArtCatalog.V3SidebarTabNormal]          = $"themes/{tk}/ui/landscape/tab-normal",
                    [BuyuArtCatalog.V3SidebarTabSelected]        = $"themes/{tk}/ui/landscape/tab-selected",
                    [BuyuArtCatalog.V3TablePillJade]             = $"themes/{tk}/ui/landscape/btn-primary",
                    [BuyuArtCatalog.V4RibbonSectionHeader]       = $"themes/{tk}/ui/landscape/btn-primary",
                    [BuyuArtCatalog.V3RightTacticalDock]         = $"themes/{tk}/ui/landscape/right-tactical-dock",
                    [BuyuArtCatalog.V3HudCircleNormal]           = $"themes/{tk}/ui/landscape/medallion-normal",
                    [BuyuArtCatalog.V3HudCircleActive]           = $"themes/{tk}/ui/landscape/medallion-normal",
                    [BuyuArtCatalog.V3HudCircleIvory]            = $"themes/{tk}/ui/landscape/medallion-normal",
                    [BuyuArtCatalog.V3LobbyTopMedallion]         = $"themes/{tk}/ui/landscape/medallion-normal",
                    [BuyuArtCatalog.V3LobbyDockPedestalNormal]   = $"themes/{tk}/ui/landscape/medallion-normal",
                    [BuyuArtCatalog.V3LobbyDockPedestalFeatured] = $"themes/{tk}/ui/landscape/medallion-normal",
                    [BuyuArtCatalog.V3ItemMedallionGold]         = $"themes/{tk}/ui/landscape/medallion-normal",
                    ["ui/buttons/primary-normal"]                = $"themes/{tk}/ui/landscape/btn-primary",
                    ["ui/buttons/primary-pressed"]               = $"themes/{tk}/ui/landscape/btn-primary",
                    ["ui/buttons/primary-selected"]              = $"themes/{tk}/ui/landscape/btn-primary",
                    ["ui/buttons/primary-disabled"]              = $"themes/{tk}/ui/landscape/btn-primary",
                    ["ui/buttons/secondary-normal"]              = $"themes/{tk}/ui/landscape/btn-secondary",
                    ["ui/buttons/secondary-pressed"]             = $"themes/{tk}/ui/landscape/btn-secondary",
                    ["ui/buttons/secondary-selected"]            = $"themes/{tk}/ui/landscape/btn-secondary",
                    ["ui/buttons/secondary-disabled"]            = $"themes/{tk}/ui/landscape/btn-secondary",
                    ["ui/buttons/tab-normal"]                    = $"themes/{tk}/ui/landscape/tab-normal",
                    ["ui/buttons/tab-pressed"]                   = $"themes/{tk}/ui/landscape/tab-selected",
                    ["ui/buttons/tab-selected"]                  = $"themes/{tk}/ui/landscape/tab-selected",

                    // Characters & turrets (100% same pivot & canonical turret hitbox!)
                    ["characters/dao-child/dao-child"]      = $"themes/{tk}/characters/guardian-hero",
                    ["cannons/bases/cannon-1-base"]         = $"themes/{tk}/characters/turret-base",
                    ["cannons/barrels/cannon-1-barrel"]     = $"themes/{tk}/characters/turret-barrel",
                    [BuyuArtCatalog.V6CannonHero1]          = $"themes/{tk}/characters/turret-barrel",
                };
                _themeOverrides[theme] = d;
            }
            _themeOverrides[ThemeId.DaoQ] = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        public static ThemeOrientationLayoutManifest CreateDefaultAnchorContract(string themeKey, UiOrientation orientation)
        {
            if (orientation == UiOrientation.Portrait)
            {
                int[] pTitle = themeKey == "coc_cartoon" ? new[] { 256, 38, 448, 84 }
                             : themeKey == "native"      ? new[] { 256, 96, 448, 68 }
                                                         : new[] { 268, 84, 424, 72 };
                int[] pClose = themeKey == "coc_cartoon" ? new[] { 796, 36, 118, 118 }
                             : themeKey == "native"      ? new[] { 816, 86, 96, 96 }
                                                         : new[] { 800, 78, 108, 108 };
                int[] pBody  = themeKey == "coc_cartoon" ? new[] { 96, 176, 768, 792 }
                             : themeKey == "native"      ? new[] { 76, 188, 808, 772 }
                                                         : new[] { 96, 184, 768, 784 };
                return new ThemeOrientationLayoutManifest
                {
                    themeId = themeKey,
                    orientation = "portrait",
                    referenceWidth = 1080,
                    referenceHeight = 1920,
                    matchWidthOrHeight = 0f,
                    modalShellSize = new[] { 960, 1056 },
                    modalTitleRect = pTitle,
                    modalCloseRect = pClose,
                    modalContentRect = pBody,
                    nodes = new List<PerUiAnchorNode>
                    {
                        new() { nodeId = "Backdrop",        anchorPreset = "StretchFull",  anchorMin = new[]{0f,0f},   anchorMax = new[]{1f,1f},   pivot = new[]{0.5f,0.5f}, anchoredPos = new[]{0f,0f},     sizeDelta = new[]{0f,0f},      safeAreaScope = "StretchFull" },
                        new() { nodeId = "TopHeaderBar",    anchorPreset = "TopCenter",    anchorMin = new[]{0.5f,1f}, anchorMax = new[]{0.5f,1f}, pivot = new[]{0.5f,1f},   anchoredPos = new[]{0f,-18f},   sizeDelta = new[]{980f,132f},  safeAreaScope = "TopAndCapsule" },
                        new() { nodeId = "TopLeftProfile",  anchorPreset = "TopLeft",      anchorMin = new[]{0f,1f},   anchorMax = new[]{0f,1f},   pivot = new[]{0f,1f},     anchoredPos = new[]{24f,-16f},  sizeDelta = new[]{440f,112f},  safeAreaScope = "TopAndCapsule" },
                        new() { nodeId = "TopRightPills",   anchorPreset = "TopRight",     anchorMin = new[]{1f,1f},   anchorMax = new[]{1f,1f},   pivot = new[]{1f,1f},     anchoredPos = new[]{-24f,-142f},sizeDelta = new[]{460f,64f},   safeAreaScope = "TopAndCapsule" },
                        new() { nodeId = "RightTactical",   anchorPreset = "MiddleRight",  anchorMin = new[]{1f,0.5f}, anchorMax = new[]{1f,0.5f}, pivot = new[]{1f,0.5f},   anchoredPos = new[]{-16f,40f},  sizeDelta = new[]{108f,420f},  safeAreaScope = "FullSafeArea" },
                        new() { nodeId = "BottomControlDock",anchorPreset= "BottomCenter", anchorMin = new[]{0.5f,0f}, anchorMax = new[]{0.5f,0f}, pivot = new[]{0.5f,0f},   anchoredPos = new[]{0f,18f},    sizeDelta = new[]{996f,196f},  safeAreaScope = "BottomHomeBar" },
                        new() { nodeId = "ModalShell",      anchorPreset = "MiddleCenter", anchorMin = new[]{0.5f,0.5f},anchorMax= new[]{0.5f,0.5f},pivot = new[]{0.5f,0.5f}, anchoredPos = new[]{0f,16f},    sizeDelta = new[]{960f,1056f}, safeAreaScope = "FullSafeArea" },
                    },
                };
            }

            int[] lTitle = themeKey == "coc_cartoon" ? new[] { 560, 74, 560, 82 }
                         : themeKey == "native"      ? new[] { 576, 190, 528, 76 }
                                                     : new[] { 572, 44, 536, 72 };
            int[] lClose = themeKey == "coc_cartoon" ? new[] { 1428, 86, 132, 132 }
                         : themeKey == "native"      ? new[] { 1424, 176, 136, 136 }
                                                     : new[] { 1512, 44, 116, 116 };
            int[] lBody  = themeKey == "coc_cartoon" ? new[] { 188, 232, 1304, 580 }
                         : themeKey == "native"      ? new[] { 164, 304, 1352, 504 }
                                                     : new[] { 134, 148, 1412, 712 };
            return new ThemeOrientationLayoutManifest
            {
                themeId = themeKey,
                orientation = "landscape",
                referenceWidth = 1920,
                referenceHeight = 1080,
                matchWidthOrHeight = 1f,
                modalShellSize = new[] { 1680, 944 },
                modalTitleRect = lTitle,
                modalCloseRect = lClose,
                modalContentRect = lBody,
                nodes = new List<PerUiAnchorNode>
                {
                    new() { nodeId = "Backdrop",        anchorPreset = "StretchFull",  anchorMin = new[]{0f,0f},   anchorMax = new[]{1f,1f},   pivot = new[]{0.5f,0.5f}, anchoredPos = new[]{0f,0f},    sizeDelta = new[]{0f,0f},     safeAreaScope = "StretchFull" },
                    new() { nodeId = "TopHeaderBar",    anchorPreset = "TopCenter",    anchorMin = new[]{0.5f,1f}, anchorMax = new[]{0.5f,1f}, pivot = new[]{0.5f,1f},   anchoredPos = new[]{0f,-8f},   sizeDelta = new[]{1548f,178f},safeAreaScope = "TopAndCapsule" },
                    new() { nodeId = "TopLeftProfile",  anchorPreset = "TopLeft",      anchorMin = new[]{0f,1f},   anchorMax = new[]{0f,1f},   pivot = new[]{0f,1f},     anchoredPos = new[]{28f,-14f}, sizeDelta = new[]{486f,120f}, safeAreaScope = "TopAndCapsule" },
                    new() { nodeId = "TopRightPills",   anchorPreset = "TopRight",     anchorMin = new[]{1f,1f},   anchorMax = new[]{1f,1f},   pivot = new[]{1f,1f},     anchoredPos = new[]{-22f,-14f},sizeDelta = new[]{760f,96f},  safeAreaScope = "TopAndCapsule" },
                    new() { nodeId = "RightTactical",   anchorPreset = "MiddleRight",  anchorMin = new[]{1f,0.5f}, anchorMax = new[]{1f,0.5f}, pivot = new[]{1f,0.5f},   anchoredPos = new[]{-18f,12f}, sizeDelta = new[]{116f,460f}, safeAreaScope = "FullSafeArea" },
                    new() { nodeId = "BottomControlDock",anchorPreset= "BottomCenter", anchorMin = new[]{0.5f,0f}, anchorMax = new[]{0.5f,0f}, pivot = new[]{0.5f,0f},   anchoredPos = new[]{0f,6f},    sizeDelta = new[]{980f,170f}, safeAreaScope = "BottomHomeBar" },
                    new() { nodeId = "ModalShell",      anchorPreset = "MiddleCenter", anchorMin = new[]{0.5f,0.5f},anchorMax= new[]{0.5f,0.5f},pivot = new[]{0.5f,0.5f}, anchoredPos = new[]{0f,0f},    sizeDelta = new[]{1680f,944f},safeAreaScope = "FullSafeArea" },
                },
            };
        }

        public static void ApplyExplicitNodeAnchor(RectTransform rt, ThemeOrientationLayoutManifest manifest, string nodeId)
        {
            if (rt == null || manifest?.nodes == null) return;
            foreach (var n in manifest.nodes)
            {
                if (!string.Equals(n.nodeId, nodeId, StringComparison.Ordinal)) continue;
                if (n.anchorMin != null && n.anchorMin.Length == 2)
                    rt.anchorMin = new Vector2(n.anchorMin[0], n.anchorMin[1]);
                if (n.anchorMax != null && n.anchorMax.Length == 2)
                    rt.anchorMax = new Vector2(n.anchorMax[0], n.anchorMax[1]);
                if (n.pivot != null && n.pivot.Length == 2)
                    rt.pivot = new Vector2(n.pivot[0], n.pivot[1]);
                if (n.anchoredPos != null && n.anchoredPos.Length == 2)
                    rt.anchoredPosition = new Vector2(n.anchoredPos[0], n.anchoredPos[1]);
                if (n.sizeDelta != null && n.sizeDelta.Length == 2 && !(n.anchorMin[0] == 0f && n.anchorMax[0] == 1f && n.anchorMin[1] == 0f && n.anchorMax[1] == 1f))
                    rt.sizeDelta = new Vector2(n.sizeDelta[0], n.sizeDelta[1]);
                break;
            }
        }
    }
}
