using System;
using System.IO;
using Buyu;
using BuyuClient.Art;
using BuyuClient.Audio;
using BuyuClient.Fishing;
using BuyuClient.Net;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.U2D;

namespace BuyuClient.Editor
{
    public static class BuyuOnlineSceneBuilder
    {
        public const string MainScenePath = "Assets/Scenes/BuyuOnlineMain.unity";
        public const string UrpAssetPath = "Assets/Settings/BuyuURPAsset.asset";
        public const string UrpRendererPath = "Assets/Settings/BuyuURPAsset_Renderer.asset";

        [MenuItem("Buyu/Ensure URP Render Pipeline (Unity 7000)")]
        public static UniversalRenderPipelineAsset EnsureUrpPipelineAsset()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Settings"));

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urpAsset == null)
            {
                var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(UrpRendererPath);
                if (rendererData == null)
                {
                    rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rendererData, UrpRendererPath);
                    ResourceReloader.ReloadAllNullIn(rendererData, "Packages/com.unity.render-pipelines.universal");
                    EditorUtility.SetDirty(rendererData);
                }

                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                urpAsset.supportsHDR = false;
                urpAsset.msaaSampleCount = 1;
                urpAsset.shadowDistance = 0f;
                AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
                EditorUtility.SetDirty(urpAsset);
                AssetDatabase.SaveAssets();
            }

            if (GraphicsSettings.defaultRenderPipeline != urpAsset)
            {
                GraphicsSettings.defaultRenderPipeline = urpAsset;
            }

            // Ensure every quality level uses the URP asset so Unity 7000 cameras always render
            int originalQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            QualitySettings.SetQualityLevel(originalQuality, false);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Buyu] Ensured URP Render Pipeline Asset for Unity 7000: {UrpAssetPath}");
            return urpAsset;
        }

        [MenuItem("Buyu/Create or Open Online Game Scene")]
        public static void CreateOrOpenMainScene()
        {
            EnsureUrpPipelineAsset();
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.09f, 0.11f, 1f);
            cam.orthographic = true;

            new GameObject("BuyuOnlineApp", typeof(BuyuAudioEngine), typeof(BuyuSessionCoordinator), typeof(BuyuOnlineGameController));
            // Always mount UGUI EventSystem + StandaloneInputModule in the baked scene for mouse/touch/gamepad focus navigation
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[Buyu] Created online multiplayer scene: {MainScenePath}");
        }

        /// <summary>
        /// Validates compilation, URP Render Pipeline assignment, every baseline sprite,
        /// and all multiplayer / monetization / tournament PNGs in Unity 7000.0.0a22.
        /// </summary>
        public static void ValidateOnlineProject()
        {
            try
            {
                // Ensure dev Editor keeps all 3 themes & both orientations unlocked after single-theme CLI builds
                foreach (var named in new[] { UnityEditor.Build.NamedBuildTarget.Standalone, UnityEditor.Build.NamedBuildTarget.WebGL })
                {
                    try { PlayerSettings.SetScriptingDefineSymbols(named, "GAME_THEME_ALL;GAME_ORIENTATION_BOTH"); }
                    catch { }
                }
                CreateOrOpenMainScene();
                if (GraphicsSettings.defaultRenderPipeline == null)
                    throw new InvalidOperationException("GraphicsSettings.defaultRenderPipeline is null; Unity 7000 requires URP.");
                var catalog = new BuyuArtCatalog();

                int checkedSprites = 0;
                string[] requiredIds =
                {
                    // Baseline UI & scenes
                    "scenes/scene-harbor", "scenes/scene-shallow", "scenes/scene-coral", "scenes/scene-deep", "scenes/scene-palace",
                    "branding/brand-title", "characters/dao-child/dao-child",
                    "illustrations/event-banner", "illustrations/event-route",
                    "ui/panels/panel-large", "ui/panels/panel-compact", "ui/panels/title-plaque",
                    "ui/panels/list-row", "ui/panels/tooltip-panel", "ui/panels/portrait-frame",
                    "ui/hud/bottom-rail", "ui/hud/resource-capsule", "ui/hud/progress-track", "ui/hud/progress-fill",
                    "ui/hud/slot-normal", "ui/hud/slot-selected", "ui/additions/backpack",
                    "ornaments/aim-gold", "ornaments/aim-jade", "ornaments/medal-gold",
                    "ornaments/medal-silver", "ornaments/medal-bronze", "ornaments/stage-marker",
                    "icons/cannon", "icons/skill", "icons/book", "icons/task", "icons/achievement",
                    "icons/gift", "icons/shell", "icons/shop", "icons/mail", "icons/friend", "icons/rank",
                    "icons/settings", "icons/coin", "icons/jade", "icons/jade-shard", "icons/coin-pouch",
                    "icons/chest", "icons/pearl", "icons/cannon-skin", "icons/ice", "icons/thunder",
                    "icons/net", "icons/key", "icons/check", "icons/lock", "icons/bubble",
                    "icons/music", "icons/sound", "icons/vibration", "icons/auto", "icons/back", "icons/plus", "icons/minus",

                    // All 16 multiplayer-v1 deliverables (42 static PNGs!)
                    BuyuArtCatalog.BannerShoalArrival,
                    BuyuArtCatalog.BannerBossArrival,
                    BuyuArtCatalog.BossHealthFrame,
                    BuyuArtCatalog.BossHealthFill,
                    BuyuArtCatalog.JackpotDialRing,
                    BuyuArtCatalog.TableBountyPlaque,
                    BuyuArtCatalog.RageEnergyFrame,
                    BuyuArtCatalog.RageEnergyFill,
                    BuyuArtCatalog.RageEnergyAura,
                    BuyuArtCatalog.IceFrostScreen,
                    BuyuArtCatalog.ChatBubble,
                    BuyuArtCatalog.SeatSelfHalo,
                    BuyuArtCatalog.SeatSelfBadge,
                    BuyuArtCatalog.SeatEmptyPedestal,
                    BuyuArtCatalog.IconDisconnected,
                    BuyuArtCatalog.IconHostLeader,
                    BuyuArtCatalog.IconInviteFriend,

                    // All 9 multiplayer-v2 static PNGs (5 combat deliverables statics + 3 classics heroes)
                    BuyuArtCatalog.HaloChainLightning,
                    BuyuArtCatalog.HaloSeaBurst,
                    BuyuArtCatalog.HaloFortuneKing,
                    BuyuArtCatalog.TableComboBadge,
                    BuyuArtCatalog.BossCounterWarning,
                    BuyuArtCatalog.ChainLightningBeam,
                    BuyuArtCatalog.HeroGuanYu,
                    BuyuArtCatalog.HeroLuZhishen,
                    BuyuArtCatalog.HeroSunWukong,

                    // All 19 guardian-classics-v2 PNGs (3 v1 portraits + 4 ability icons + 6 v2 heroes full+portrait)
                    BuyuArtCatalog.HeroGuanYuPortrait,
                    BuyuArtCatalog.HeroLuZhishenPortrait,
                    BuyuArtCatalog.HeroSunWukongPortrait,
                    BuyuArtCatalog.AbilityJuQiXianYuan,
                    BuyuArtCatalog.AbilityQingLongZhanWang,
                    BuyuArtCatalog.AbilityChanZhangPoLang,
                    BuyuArtCatalog.AbilityDaShengShenTong,
                    BuyuArtCatalog.HeroZhugeLiang,
                    BuyuArtCatalog.HeroZhugeLiangPortrait,
                    BuyuArtCatalog.HeroZhaoYun,
                    BuyuArtCatalog.HeroZhaoYunPortrait,
                    BuyuArtCatalog.HeroLinChong,
                    BuyuArtCatalog.HeroLinChongPortrait,
                    BuyuArtCatalog.HeroWuSong,
                    BuyuArtCatalog.HeroWuSongPortrait,
                    BuyuArtCatalog.HeroZhuBajie,
                    BuyuArtCatalog.HeroZhuBajiePortrait,
                    BuyuArtCatalog.HeroNeZha,
                    BuyuArtCatalog.HeroNeZhaPortrait,

                    // All 10 multiplayer-v3 static PNGs (3 faction bonds + sword projectile + 3 wheel layers + red packet + race scorebar + race crown)
                    BuyuArtCatalog.BondThreeKingdoms,
                    BuyuArtCatalog.BondLiangshan,
                    BuyuArtCatalog.BondHeavenlyMonkey,
                    BuyuArtCatalog.ProjectileGuanhaiSword,
                    BuyuArtCatalog.WheelDisc,
                    BuyuArtCatalog.WheelFrame,
                    BuyuArtCatalog.WheelButton,
                    BuyuArtCatalog.IconTableRedPacket,
                    BuyuArtCatalog.RaceScorebar,
                    BuyuArtCatalog.RaceCrown,

                    // All 4 spring-festival-v1 UI polish PNGs (gpt-image-2.6-sunburst / max)
                    BuyuArtCatalog.HarborFestiveGarland,
                    BuyuArtCatalog.SwordLaunchBtnNormal,
                    BuyuArtCatalog.SwordLaunchBtnPressed,
                    BuyuArtCatalog.CelebrationBanner,

                    // All 3 monetization-v1 ethical fair-play UI icons & frame (gpt-image-2.6-sunburst / max)
                    BuyuArtCatalog.IconAdFreeCard,
                    BuyuArtCatalog.IconTravelPassEmblem,
                    BuyuArtCatalog.FrameFortuneGold,

                    // All 3 tournament-v1 fair championship UI emblems (gpt-image-2.6-sunburst / max)
                    BuyuArtCatalog.IconTournamentCup,
                    BuyuArtCatalog.BadgeTournamentAdvance,
                    BuyuArtCatalog.CrestChampionPodium,

                    // All 4 table-hud-v2 1:1 commercial Daoist Q-style flagship shells (gpt-image-2.6-sunburst / max)
                    BuyuArtCatalog.TableTopHeaderBar,
                    BuyuArtCatalog.TableBottomControlDock,
                    BuyuArtCatalog.ModalWindowShell1680,
                    BuyuArtCatalog.LobbySeaCardShell,

                    // All 28 ui-fidelity-v3 Xuanming V2 1:1 homologous Lobby, Modal & Table HUD slices
                    BuyuArtCatalog.V3LobbyProfileScroll,
                    BuyuArtCatalog.V3LobbyCurrencyPill,
                    BuyuArtCatalog.V3LobbyTopMedallion,
                    BuyuArtCatalog.V3LobbyDockPedestalNormal,
                    BuyuArtCatalog.V3LobbyDockPedestalFeatured,
                    BuyuArtCatalog.V3LobbyBottomDock,
                    BuyuArtCatalog.V3LobbySeaCardFrame,
                    BuyuArtCatalog.V3SeaCardShallow,
                    BuyuArtCatalog.V3SeaCardCoral,
                    BuyuArtCatalog.V3SeaCardDeep,
                    BuyuArtCatalog.V3SeaCardPalace,
                    BuyuArtCatalog.V3ModalWindowShell1680,
                    BuyuArtCatalog.V3CompactDialogShell,
                    BuyuArtCatalog.V3CardIvoryNormal,
                    BuyuArtCatalog.V3CardIvorySelected,
                    BuyuArtCatalog.V3ItemMedallionGold,
                    BuyuArtCatalog.V3SidebarTabNormal,
                    BuyuArtCatalog.V3SidebarTabSelected,
                    BuyuArtCatalog.V3DetailPanelIvory,
                    BuyuArtCatalog.V3RowCleanIvory,
                    BuyuArtCatalog.V3RowCleanSelected,
                    BuyuArtCatalog.V3HudCircleNormal,
                    BuyuArtCatalog.V3HudCircleActive,
                    BuyuArtCatalog.V3HudCircleIvory,
                    BuyuArtCatalog.V3TablePillJade,
                    BuyuArtCatalog.V3SeatPlateIvory,
                    BuyuArtCatalog.V3SeatPlateLocal,
                    BuyuArtCatalog.V3RightTacticalDock,

                    // All 7 ui-fidelity-v4 Xuanming V2 1:1 Loading Screen & 10-Modal Hero/Ornament slices
                    BuyuArtCatalog.V4LoadingShellEmpty,
                    BuyuArtCatalog.V4SigninFishingHero,
                    BuyuArtCatalog.V4RankingChampionPodium,
                    BuyuArtCatalog.V4SettlementMascotBoy,
                    BuyuArtCatalog.V4SettlementMascotBunny,
                    BuyuArtCatalog.V4RibbonSectionHeader,
                    BuyuArtCatalog.V4CardGrandGold,

                    // All 6 gameplay-v5 zero-grind casual mechanics slices
                    BuyuArtCatalog.V5HaloSameSpeciesNet,
                    BuyuArtCatalog.V5VfxDragonLaserBeam,
                    BuyuArtCatalog.V5VfxVortexWhirlpool,
                    BuyuArtCatalog.V5CardRogueJadeTablet,
                    BuyuArtCatalog.V5PropGoldenEggIntact,
                    BuyuArtCatalog.V5PropGoldenEggCracked,

                    // All 12 ui-fidelity-v6 1:1 3/4 hero cannons, Start koi plaque, glow halo, and unique shop chests
                    BuyuArtCatalog.V6CannonHero1,
                    BuyuArtCatalog.V6CannonHero2,
                    BuyuArtCatalog.V6CannonHero3,
                    BuyuArtCatalog.V6CannonHero4,
                    BuyuArtCatalog.V6CannonHero5,
                    BuyuArtCatalog.V6CannonHero6,
                    BuyuArtCatalog.V6StartPlayPlaque,
                    BuyuArtCatalog.V6HeroItemGlowHalo,
                    BuyuArtCatalog.V6ShopChoiceBox,
                    BuyuArtCatalog.V6ShopBundleGift,
                    BuyuArtCatalog.V6ShopWeaponSkinBox,
                    BuyuArtCatalog.V6ShopThemeScroll,
                };
                foreach (var id in requiredIds)
                {
                    if (catalog.LoadSprite(id) == null)
                        throw new InvalidDataException($"Missing required sprite: {id}");
                    checkedSprites++;
                }

                // Validate all 13 jackpot art glyphs
                foreach (char ch in "0123456789+×,")
                {
                    string gid = BuyuArtCatalog.GetJackpotGlyphAssetId(ch);
                    if (catalog.LoadSprite(gid) == null)
                        throw new InvalidDataException($"Missing jackpot glyph sprite: {gid}");
                    checkedSprites++;
                }

                // Validate all 6 tactical emote icons
                foreach (var em in catalog.TacticalEmotes)
                {
                    if (catalog.LoadSprite(em.IconAssetId) == null)
                        throw new InvalidDataException($"Missing tactical emote icon: {em.IconAssetId}");
                    checkedSprites++;
                }

                // Validate all 6 exclusive cannon projectiles
                for (uint cid = 1; cid <= 6; cid++)
                {
                    string pid = catalog.GetCannonProjectileId(cid);
                    if (catalog.LoadSprite(pid) == null)
                        throw new InvalidDataException($"Missing cannon projectile: {pid}");
                    checkedSprites++;
                }

                // Validate all 7 new multiplayer-v1 animation clips (all 70 frames!)
                int checkedMpFrames = 0;
                string[] mpClips =
                {
                    BuyuArtCatalog.ClipMuzzleFlash,
                    BuyuArtCatalog.ClipCoinFlight,
                    BuyuArtCatalog.ClipNetMid,
                    BuyuArtCatalog.ClipNetHigh,
                    "34-jinlongli/enrage-coop",
                    "35-longwang/enrage-coop",
                    "36-xuanjing/enrage-coop",
                };
                foreach (var clipId in mpClips)
                {
                    var clip = catalog.GetClip(clipId);
                    foreach (var frame in clip.frames)
                    {
                        if (BuyuArtLoader.LoadSprite(frame) == null)
                            throw new InvalidDataException($"Failed to load clip frame {clipId} -> {frame.file}");
                        checkedMpFrames++;
                    }
                }
                if (checkedMpFrames != 70)
                    throw new InvalidDataException($"Expected 70 multiplayer-v1 clip frames, got {checkedMpFrames}");

                // Validate all 8 frames of multiplayer-v2 fx-guard-rebound clip
                int checkedV2Frames = 0;
                var reboundClip = catalog.GetClip(BuyuArtCatalog.ClipGuardRebound);
                foreach (var frame in reboundClip.frames)
                {
                    if (BuyuArtLoader.LoadSprite(frame) == null)
                        throw new InvalidDataException($"Failed to load fx-guard-rebound frame: {frame.file}");
                    checkedV2Frames++;
                }
                if (checkedV2Frames != 8)
                    throw new InvalidDataException($"Expected 8 fx-guard-rebound frames, got {checkedV2Frames}");

                // Validate all 8 frames of multiplayer-v3 fx-guanhai-xianjian-burst clip
                int checkedV3Frames = 0;
                var swordBurstClip = catalog.GetClip(BuyuArtCatalog.ClipGuanhaiSwordBurst);
                foreach (var frame in swordBurstClip.frames)
                {
                    if (BuyuArtLoader.LoadSprite(frame) == null)
                        throw new InvalidDataException($"Failed to load fx-guanhai-xianjian-burst frame: {frame.file}");
                    checkedV3Frames++;
                }
                if (checkedV3Frames != 8)
                    throw new InvalidDataException($"Expected 8 fx-guanhai-xianjian-burst frames, got {checkedV3Frames}");

                // Validate Boss attack clips & animated Dao Child clips
                string[] extraClips =
                {
                    "34-jinlongli/attack", "35-longwang/attack", "36-xuanjing/attack",
                    "dao-child/idle", "dao-child/point", "dao-child/celebrate",
                };
                foreach (var cid in extraClips)
                    if (catalog.GetClip(cid)?.frames == null || catalog.GetClip(cid).frames.Length == 0)
                        throw new InvalidDataException($"Missing or empty extra clip: {cid}");

                for (uint i = 0; i < (uint)catalog.TotalPortraitCount; i++)
                {
                    if (catalog.LoadSprite(catalog.GetPortraitId(i)) == null)
                        throw new InvalidDataException($"Missing portrait index {i}");
                    checkedSprites++;
                }

                foreach (var cannon in catalog.Database.cannons)
                {
                    if (catalog.LoadSprite(cannon.baseAssetId) == null || catalog.LoadSprite(cannon.barrelAssetId) == null)
                        throw new InvalidDataException($"Missing cannon sprites for {cannon.id}");
                    checkedSprites += 2;
                }

                foreach (var sk in catalog.Skills)
                {
                    if (catalog.LoadSprite(sk.IconAssetId) == null)
                        throw new InvalidDataException($"Missing skill icon: {sk.IconAssetId}");
                    checkedSprites++;
                    if (!string.IsNullOrEmpty(sk.CastFxClipId) && catalog.GetClip(sk.CastFxClipId) == null)
                        throw new InvalidDataException($"Missing skill FX clip: {sk.CastFxClipId}");
                }

                string[] uiFamilies = { "primary", "secondary", "tab", "close", "slot", "toggle", "checkbox", "slider-thumb" };
                foreach (var fam in uiFamilies)
                    if (catalog.GetUiFamily(fam) == null)
                        throw new InvalidDataException($"Missing UI family: {fam}");

                if (catalog.FishSwimClips.Count != 36)
                    throw new InvalidDataException($"Expected 36 fish swim clips, got {catalog.FishSwimClips.Count}");
                if (catalog.PrimaryFont == null)
                    throw new InvalidDataException("Missing bundled Noto CJK font");
                if (catalog.DisplayFont == null || catalog.DisplayFont == catalog.PrimaryFont)
                    throw new InvalidDataException("Missing bundled Daoist display font (LXGWWenKaiLite-Medium.ttf)");
                if (Resources.Load<TextAsset>("Buyu/table-hud-v2-layout") == null)
                    throw new InvalidDataException("Missing Resources/Buyu/table-hud-v2-layout.json");
                if (Resources.Load<TextAsset>("Buyu/ui-fidelity-v3-layout") == null)
                    throw new InvalidDataException("Missing Resources/Buyu/ui-fidelity-v3-layout.json");
                if (Resources.Load<TextAsset>("Buyu/ui-fidelity-v4-layout") == null)
                    throw new InvalidDataException("Missing Resources/Buyu/ui-fidelity-v4-layout.json");

                // Validate all 3 themes (dao_q / coc_cartoon / native) Landscape & Portrait explicit anchor manifests + homologous slices
                foreach (string tk in new[] { "dao_q", "coc_cartoon", "native" })
                {
                    if (Resources.Load<TextAsset>($"Buyu/Themes/{tk}/layout.landscape") == null)
                        throw new InvalidDataException($"Missing Resources/Buyu/Themes/{tk}/layout.landscape.json");
                    if (Resources.Load<TextAsset>($"Buyu/Themes/{tk}/layout.portrait") == null)
                        throw new InvalidDataException($"Missing Resources/Buyu/Themes/{tk}/layout.portrait.json");
                    foreach (string pk in new[] { "top-header", "modal-shell", "bottom-dock" })
                    {
                        if (catalog.LoadSprite($"themes/{tk}/ui/portrait/{pk}") == null)
                            throw new InvalidDataException($"Missing portrait slice: themes/{tk}/ui/portrait/{pk}");
                        checkedSprites++;
                    }
                    foreach (string bk in new[] { "rig-pet-head", "rig-pet-body", "rig-pet-left-arm", "rig-pet-right-arm", "rig-pet-tail" })
                    {
                        if (catalog.LoadSprite($"themes/{tk}/characters/{bk}") == null)
                            throw new InvalidDataException($"Missing 2D skeletal bone sprite: themes/{tk}/characters/{bk}");
                        checkedSprites++;
                    }
                }
                foreach (string petSlug in new[] { "pet-xuangui", "pet-fortune-koi", "pet-jade-qilin", "pet-crystal-kun" })
                {
                    if (catalog.LoadSprite($"themes/shared/{petSlug}") == null)
                        throw new InvalidDataException($"Missing companion pet sprite: themes/shared/{petSlug}");
                    checkedSprites++;
                }

                // Generate, pack & strictly verify Unity SpriteAtlas V2 per manage-sprite-atlas Final Step!
                BuyuSpriteAtlasPrebuildGenerator.GenerateThemeAtlasesForBuild("all", packPreview: true);
                var readBackPackerMode = EditorSettings.spritePackerMode;
                if (readBackPackerMode != SpritePackerMode.SpriteAtlasV2)
                    throw new InvalidOperationException($"Expected SpritePackerMode.SpriteAtlasV2, read back {readBackPackerMode}");

                var atlasReadbacks = new System.Collections.Generic.List<string>();
                foreach (string tk in new[] { "dao_q", "coc_cartoon", "native" })
                {
                    foreach (string bucket in new[] { "Icons", "UI_Common" })
                    {
                        string atlasPath = $"{BuyuSpriteAtlasPrebuildGenerator.AtlasResourcesRoot}/Atlas_{bucket}_{tk}.spriteatlasv2";
                        var runtimeAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
                        if (runtimeAtlas == null)
                            throw new InvalidDataException($"Missing generated SpriteAtlas V2: {atlasPath}");
                        SpriteAtlasUtility.PackAtlases(new[] { runtimeAtlas }, EditorUserBuildSettings.activeBuildTarget, false);
                        int sc = runtimeAtlas.spriteCount;
                        if (sc <= 0)
                            throw new InvalidDataException($"SpriteAtlas V2 packed 0 sprites: {atlasPath} (mode={readBackPackerMode})");

                        string stageFolder = $"{BuyuSpriteAtlasPrebuildGenerator.StagingRoot}/{tk}/{bucket}";
                        string[] sampleGuids = AssetDatabase.FindAssets("t:Sprite", new[] { stageFolder });
                        if (sampleGuids.Length == 0)
                            throw new InvalidDataException($"No staged sprites found in {stageFolder}");
                        var sampleSpr = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(sampleGuids[0]));
                        bool canBind = sampleSpr != null && runtimeAtlas.CanBindTo(sampleSpr);
                        if (!canBind)
                            throw new InvalidDataException($"SpriteAtlas.CanBindTo returned false for {atlasPath} -> {sampleSpr?.name}");
                        atlasReadbacks.Add($"Atlas_{bucket}_{tk}:spriteCount={sc},canBind={canBind}");
                    }
                }

                // Ensure lightweight UI/BuyuWaterCaustics material exists in Resources so it ships in all 5 builds
                var waterShader = Shader.Find("UI/BuyuWaterCaustics");
                if (waterShader == null)
                    throw new InvalidDataException("Missing shader: UI/BuyuWaterCaustics");
                const string waterMatPath = "Assets/Resources/Buyu/BuyuWaterCaustics.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(waterMatPath) == null)
                {
                    var mat = new Material(waterShader);
                    AssetDatabase.CreateAsset(mat, waterMatPath);
                    AssetDatabase.SaveAssets();
                }

                string reportPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "BuyuOnlineValidation.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                File.WriteAllText(reportPath,
                    $"OK\nScene={MainScenePath}\nRenderPipeline={GraphicsSettings.defaultRenderPipeline.name}\nSpritePackerMode={readBackPackerMode}\nSpriteAtlases={string.Join("; ", atlasReadbacks)}\nCheckedStaticSprites={checkedSprites}\nCheckedMultiplayerClipFrames={checkedMpFrames}\nCheckedMultiplayerV2Frames={checkedV2Frames}\nCheckedMultiplayerV3Frames={checkedV3Frames}\nTotalAssetsInDb={catalog.Database.assets.Length}\nTotalClipsInDb={catalog.Database.clips.Length}\nFishSpecies={catalog.FishSwimClips.Count}\nCannons={catalog.Database.cannons.Length}\nSkills={catalog.Skills.Count}\nPortraitsAndHeroes={catalog.TotalPortraitCount}\nUiFamilies={uiFamilies.Length}\n");
                Debug.Log($"[Buyu] Full multiplayer-v3 integration validation PASSED (staticSprites={checkedSprites}, v1Frames={checkedMpFrames}/70, v2Frames={checkedV2Frames}/8, v3Frames={checkedV3Frames}/8, totalAssets={catalog.Database.assets.Length}, totalClips={catalog.Database.clips.Length}).");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }
    }
}
