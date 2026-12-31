using System;
using System.Collections.Generic;
using System.Linq;
using Buyu;
using BuyuClient.Fishing;
using UnityEngine;

namespace BuyuClient.Art
{
    public readonly struct SeaZoneArtSpec
    {
        public FishingSeaZone Zone { get; }
        public string Title { get; }
        public string Subtitle { get; }
        public string SceneAssetId { get; }
        public uint MinBet { get; }
        public uint MaxBet { get; }

        public SeaZoneArtSpec(FishingSeaZone zone, string title, string subtitle, string sceneAssetId, uint minBet, uint maxBet)
        {
            Zone = zone;
            Title = title;
            Subtitle = subtitle;
            SceneAssetId = sceneAssetId;
            MinBet = minBet;
            MaxBet = maxBet;
        }
    }

    public readonly struct SkillArtSpec
    {
        public FishingSkillId Skill { get; }
        public string Key { get; }
        public string Title { get; }
        public string IconAssetId { get; }
        public string CastFxClipId { get; }
        public uint CostCoins { get; }
        public float CooldownSec { get; }

        public SkillArtSpec(FishingSkillId skill, string key, string title, string iconAssetId, string castFxClipId, uint costCoins, float cooldownSec)
        {
            Skill = skill;
            Key = key;
            Title = title;
            IconAssetId = iconAssetId;
            CastFxClipId = castFxClipId;
            CostCoins = costCoins;
            CooldownSec = cooldownSec;
        }
    }

    public readonly struct TacticalEmoteSpec
    {
        public string EmoteId { get; }
        public string ShortLabel { get; }
        public string IconAssetId { get; }

        public TacticalEmoteSpec(string emoteId, string shortLabel, string iconAssetId)
        {
            EmoteId = emoteId;
            ShortLabel = shortLabel;
            IconAssetId = iconAssetId;
        }
    }

    public readonly struct ClassicsHeroSpec
    {
        public uint PortraitIndex { get; }
        public string Faction { get; }
        public string Name { get; }
        public string Title { get; }
        public string BlessingName { get; }
        public string BlessingDesc { get; }
        public string AssetId { get; }
        public string PortraitAssetId { get; }
        public string AbilityIconId { get; }

        public ClassicsHeroSpec(
            uint portraitIndex,
            string faction,
            string name,
            string title,
            string blessingName,
            string blessingDesc,
            string assetId,
            string portraitAssetId,
            string abilityIconId)
        {
            PortraitIndex = portraitIndex;
            Faction = faction;
            Name = name;
            Title = title;
            BlessingName = blessingName;
            BlessingDesc = blessingDesc;
            AssetId = assetId;
            PortraitAssetId = portraitAssetId;
            AbilityIconId = abilityIconId;
        }
    }

    /// <summary>
    /// High-level typed facade over BuyuArtLoader and the merged art-database.json
    /// (924 baseline + 112 v1 + 17 v2 + 19 guardian-classics-v2 = 1,072 PNGs / 97 clips).
    /// </summary>
    public sealed class BuyuArtCatalog
    {
        // Multiplayer-v1 static UI & icon asset IDs
        public const string BannerShoalArrival    = "ui/multiplayer-v1/banner-shoal-arrival";
        public const string BannerBossArrival     = "ui/multiplayer-v1/banner-boss-arrival";
        public const string BossHealthFrame       = "ui/multiplayer-v1/boss-health-frame";
        public const string BossHealthFill        = "ui/multiplayer-v1/boss-health-fill";
        public const string JackpotDialRing       = "ui/multiplayer-v1/jackpot-dial-ring";
        public const string TableBountyPlaque     = "ui/multiplayer-v1/table-bounty-plaque";
        public const string RageEnergyFrame       = "ui/multiplayer-v1/cannon-rage-energy-frame";
        public const string RageEnergyFill        = "ui/multiplayer-v1/cannon-rage-energy-fill";
        public const string RageEnergyAura        = "ui/multiplayer-v1/cannon-rage-energy-aura";
        public const string IceFrostScreen        = "ui/multiplayer-v1/ice-frost-screen";
        public const string ChatBubble            = "ui/multiplayer-v1/chat-bubble";
        public const string SeatSelfHalo          = "ui/multiplayer-v1/seat-self-halo";
        public const string SeatSelfBadge         = "ui/multiplayer-v1/seat-self-badge";
        public const string SeatEmptyPedestal     = "ui/multiplayer-v1/seat-empty-pedestal";
        public const string IconDisconnected      = "icons/multiplayer-v1/teammate-disconnected";
        public const string IconHostLeader        = "icons/multiplayer-v1/host-leader";
        public const string IconInviteFriend      = "icons/multiplayer-v1/invite-friend-to-table";

        // Multiplayer-v2 combat visual & classics-v1 hero asset IDs
        public const string HaloChainLightning    = "ornaments/multiplayer-v2/halo-chain-lightning";
        public const string HaloSeaBurst          = "ornaments/multiplayer-v2/halo-sea-burst";
        public const string HaloFortuneKing       = "ornaments/multiplayer-v2/halo-fortune-king";
        public const string TableComboBadge       = "ui/multiplayer-v2/table-combo-badge";
        public const string BossCounterWarning    = "ui/multiplayer-v2/boss-counter-warning";
        public const string ChainLightningBeam    = "fx/fx-chain-lightning/beam-segment";
        public const string HeroGuanYu            = "characters/classics-v1/guan-yu";
        public const string HeroLuZhishen         = "characters/classics-v1/lu-zhishen";
        public const string HeroSunWukong         = "characters/classics-v1/sun-wukong";

        // Guardian-classics-v2 portraits, 4 guardian ability icons, and 6 second-batch heroes (19 PNGs)
        public const string HeroGuanYuPortrait      = "characters/classics-v1/guan-yu-portrait";
        public const string HeroLuZhishenPortrait   = "characters/classics-v1/lu-zhishen-portrait";
        public const string HeroSunWukongPortrait   = "characters/classics-v1/sun-wukong-portrait";
        public const string AbilityJuQiXianYuan     = "skills/guardian-v1/ju-qi-xian-yuan";
        public const string AbilityQingLongZhanWang = "skills/guardian-v1/qing-long-zhan-wang";
        public const string AbilityChanZhangPoLang  = "skills/guardian-v1/chan-zhang-po-lang";
        public const string AbilityDaShengShenTong  = "skills/guardian-v1/da-sheng-shen-tong";
        public const string HeroZhugeLiang          = "characters/classics-v2/zhuge-liang";
        public const string HeroZhugeLiangPortrait  = "characters/classics-v2/zhuge-liang-portrait";
        public const string HeroZhaoYun             = "characters/classics-v2/zhao-yun";
        public const string HeroZhaoYunPortrait     = "characters/classics-v2/zhao-yun-portrait";
        public const string HeroLinChong            = "characters/classics-v2/lin-chong";
        public const string HeroLinChongPortrait    = "characters/classics-v2/lin-chong-portrait";
        public const string HeroWuSong              = "characters/classics-v2/wu-song";
        public const string HeroWuSongPortrait      = "characters/classics-v2/wu-song-portrait";
        public const string HeroZhuBajie            = "characters/classics-v2/zhu-bajie";
        public const string HeroZhuBajiePortrait    = "characters/classics-v2/zhu-bajie-portrait";
        public const string HeroNeZha               = "characters/classics-v2/ne-zha";
        public const string HeroNeZhaPortrait       = "characters/classics-v2/ne-zha-portrait";

        // Multiplayer-v3 festive gameplay art pack (10 static PNGs + 1 burst clip / 8 frames = 18 PNGs)
        public const string BondThreeKingdoms       = "icons/multiplayer-v3/bond-three-kingdoms";
        public const string BondLiangshan           = "icons/multiplayer-v3/bond-liangshan";
        public const string BondHeavenlyMonkey      = "icons/multiplayer-v3/bond-heavenly-monkey";
        public const string ProjectileGuanhaiSword  = "cannons/projectiles/guanhai-xianjian";
        public const string WheelDisc               = "ui/multiplayer-v3/spring-fortune-wheel-disc";
        public const string WheelFrame              = "ui/multiplayer-v3/spring-fortune-wheel-frame";
        public const string WheelButton             = "ui/multiplayer-v3/spring-fortune-wheel-button";
        public const string IconTableRedPacket      = "icons/multiplayer-v3/table-red-packet";
        public const string RaceScorebar            = "ui/multiplayer-v3/fishing-race-scorebar";
        public const string RaceCrown               = "icons/multiplayer-v3/fishing-race-crown";

        // Multiplayer animation clip IDs
        // Spring-festival-v1 UI polish pack (4 PNGs via gpt-image-2.6-sunburst / max)
        public const string HarborFestiveGarland    = "ui/spring-festival-v1/harbor-festive-garland";
        public const string SwordLaunchBtnNormal    = "ui/spring-festival-v1/sword-launch-btn-normal";
        public const string SwordLaunchBtnPressed   = "ui/spring-festival-v1/sword-launch-btn-pressed";
        public const string CelebrationBanner       = "ui/spring-festival-v1/celebration-banner";

        // Monetization-v1 ethical fair-play UI icons & pure cosmetic frame (3 PNGs via gpt-image-2.6-sunburst / max)
        public const string IconAdFreeCard          = "icons/monetization-v1/ad-free-card";
        public const string IconTravelPassEmblem    = "icons/monetization-v1/travel-pass-emblem";
        public const string FrameFortuneGold        = "ui/monetization-v1/fortune-portrait-frame";

        // Tournament-v1 fair multi-round championship UI emblems (3 PNGs via gpt-image-2.6-sunburst / max)
        public const string IconTournamentCup       = "icons/tournament-v1/tournament-cup-emblem";
        public const string BadgeTournamentAdvance  = "ui/tournament-v1/advance-seal-badge";
        public const string CrestChampionPodium     = "ui/tournament-v1/champion-podium-crest";

        // Table-hud-v2 1:1 commercial Daoist Q-style flagship shells (4 PNGs via gpt-image-2.6-sunburst / max)
        public const string TableTopHeaderBar       = "ui/table-hud-v2/top-header-bar";
        public const string TableBottomControlDock  = "ui/table-hud-v2/bottom-control-dock";
        public const string ModalWindowShell1680    = "ui/table-hud-v2/modal-window-shell-1680x944";
        public const string LobbySeaCardShell       = "ui/table-hud-v2/lobby-sea-card-shell";

        // UI-fidelity-v3 Xuanming V2 1:1 homologous Lobby, Modal & Table HUD kit (28 PNGs via local Codex gpt-image-2.6-sunburst / max)
        public const string V3LobbyProfileScroll       = "ui/ui-fidelity-v3/lobby-profile-scroll";
        public const string V3LobbyCurrencyPill        = "ui/ui-fidelity-v3/lobby-currency-pill";
        public const string V3LobbyTopMedallion        = "ui/ui-fidelity-v3/lobby-top-medallion";
        public const string V3LobbyDockPedestalNormal  = "ui/ui-fidelity-v3/lobby-dock-pedestal-normal";
        public const string V3LobbyDockPedestalFeatured= "ui/ui-fidelity-v3/lobby-dock-pedestal-featured";
        public const string V3LobbyBottomDock          = "ui/ui-fidelity-v3/lobby-bottom-dock";
        public const string V3LobbySeaCardFrame        = "ui/ui-fidelity-v3/lobby-sea-card-frame";
        public const string V3SeaCardShallow           = "ui/ui-fidelity-v3/sea-card-shallow";
        public const string V3SeaCardCoral             = "ui/ui-fidelity-v3/sea-card-coral";
        public const string V3SeaCardDeep              = "ui/ui-fidelity-v3/sea-card-deep";
        public const string V3SeaCardPalace            = "ui/ui-fidelity-v3/sea-card-palace";
        public const string V3ModalWindowShell1680     = "ui/ui-fidelity-v3/modal-window-shell-v3-1680x944";
        public const string V3CompactDialogShell       = "ui/ui-fidelity-v3/compact-dialog-shell-v3";
        public const string V3CardIvoryNormal          = "ui/ui-fidelity-v3/card-ivory-normal";
        public const string V3CardIvorySelected        = "ui/ui-fidelity-v3/card-ivory-selected";
        public const string V3ItemMedallionGold        = "ui/ui-fidelity-v3/item-medallion-gold";
        public const string V3SidebarTabNormal         = "ui/ui-fidelity-v3/sidebar-tab-normal";
        public const string V3SidebarTabSelected       = "ui/ui-fidelity-v3/sidebar-tab-selected";
        public const string V3DetailPanelIvory         = "ui/ui-fidelity-v3/detail-panel-ivory";
        public const string V3RowCleanIvory            = "ui/ui-fidelity-v3/row-clean-ivory";
        public const string V3RowCleanSelected         = "ui/ui-fidelity-v3/row-clean-selected";
        public const string V3HudCircleNormal          = "ui/ui-fidelity-v3/hud-circle-medallion-normal";
        public const string V3HudCircleActive          = "ui/ui-fidelity-v3/hud-circle-medallion-active";
        public const string V3HudCircleIvory           = "ui/ui-fidelity-v3/hud-circle-medallion-ivory";
        public const string V3TablePillJade            = "ui/ui-fidelity-v3/table-pill-jade";
        public const string V3SeatPlateIvory           = "ui/ui-fidelity-v3/seat-plate-ivory";
        public const string V3SeatPlateLocal           = "ui/ui-fidelity-v3/seat-plate-local";
        public const string V3RightTacticalDock        = "ui/ui-fidelity-v3/right-tactical-dock";

        // UI-fidelity-v4 Xuanming V2 1:1 Loading Screen & Remaining 10-Modal Hero/Ornament Kit (7 PNGs via local Codex gpt-image-2.6-sunburst / max)
        public const string V4LoadingShellEmpty        = "ui/ui-fidelity-v4/loading-shell-empty";
        public const string V4SigninFishingHero        = "ui/ui-fidelity-v4/signin-fishing-hero";
        public const string V4RankingChampionPodium    = "ui/ui-fidelity-v4/ranking-champion-podium";
        public const string V4SettlementMascotBoy      = "ui/ui-fidelity-v4/settlement-mascot-boy";
        public const string V4SettlementMascotBunny    = "ui/ui-fidelity-v4/settlement-mascot-bunny";
        public const string V4RibbonSectionHeader      = "ui/ui-fidelity-v4/ribbon-section-header";
        public const string V4CardGrandGold            = "ui/ui-fidelity-v4/card-grand-gold";

        // Gameplay-v5 casual zero-grind mechanics art kit (6 transparent PNGs via local Codex gpt-image-2.6-sunburst / max)
        public const string V5HaloSameSpeciesNet       = "v5/halo-same-species-net";
        public const string V5VfxDragonLaserBeam       = "v5/vfx-dragon-laser-beam";
        public const string V5VfxVortexWhirlpool       = "v5/vfx-vortex-whirlpool";
        public const string V5CardRogueJadeTablet      = "v5/card-rogue-jade-tablet";
        public const string V5PropGoldenEggIntact      = "v5/prop-golden-egg-intact";
        public const string V5PropGoldenEggCracked     = "v5/prop-golden-egg-cracked";

        // UI-fidelity-v6 1:1 3/4-angle hero cannons, Start koi plaque, glow dais, and unique shop chests (12 PNGs via local Codex max)
        public const string V6CannonHero1              = "v6/cannon-hero-1";
        public const string V6CannonHero2              = "v6/cannon-hero-2";
        public const string V6CannonHero3              = "v6/cannon-hero-3";
        public const string V6CannonHero4              = "v6/cannon-hero-4";
        public const string V6CannonHero5              = "v6/cannon-hero-5";
        public const string V6CannonHero6              = "v6/cannon-hero-6";
        public const string V6StartPlayPlaque          = "v6/start-play-plaque";
        public const string V6HeroItemGlowHalo         = "v6/hero-item-glow-halo";
        public const string V6ShopChoiceBox            = "v6/shop-choice-box";
        public const string V6ShopBundleGift           = "v6/shop-bundle-gift";
        public const string V6ShopWeaponSkinBox        = "v6/shop-weapon-skin-box";
        public const string V6ShopThemeScroll          = "v6/shop-theme-scroll";

        public string GetCannonHeroAssetId(uint cannonId)
        {
            string id = cannonId switch
            {
                2 => V6CannonHero2,
                3 => V6CannonHero3,
                4 => V6CannonHero4,
                5 => V6CannonHero5,
                6 => V6CannonHero6,
                _ => V6CannonHero1,
            };
            return HasAsset(id) ? id : GetCannonByIndex(cannonId).barrelAssetId;
        }

        public const string ClipMuzzleFlash         = "fx-muzzle-flash";
        public const string ClipCoinFlight          = "fx-coin-flight";
        public const string ClipNetLow              = "fx-net";
        public const string ClipNetMid              = "fx-net-mid";
        public const string ClipNetHigh             = "fx-net-high";
        public const string ClipGuardRebound        = "fx-guard-rebound";
        public const string ClipGuanhaiSwordBurst   = "fx-guanhai-xianjian-burst";

        public static readonly string[] SpringWheelSliceLabels =
        {
            "灵币×15",
            "碎片+15",
            "灵币×30",
            "狂暴15秒",
            "灵币×50",
            "碎片+25",
            "灵币×80",
            "鸿运×100",
        };

        public static readonly string[] SpringWheelSliceIcons =
        {
            "icons/coin",
            "icons/jade-shard",
            "icons/coin-pouch",
            "icons/thunder",
            "icons/coin-pouch",
            "icons/jade-shard",
            "icons/chest",
            "icons/gift",
        };

        public ArtDatabase Database { get; }
        public Font PrimaryFont { get; }
        public Font DisplayFont { get; }
        public IReadOnlyDictionary<string, ArtAsset> Assets => _assets;
        public IReadOnlyDictionary<string, ArtClip> Clips => _clips;
        public IReadOnlyDictionary<string, ArtUiFamily> UiFamilies => _uiFamilies;
        public IReadOnlyList<ArtClip> FishSwimClips => _fishSwimClips;
        public IReadOnlyList<SeaZoneArtSpec> PlayableSeas => _seas;
        public IReadOnlyList<SkillArtSpec> Skills => _skills;
        public IReadOnlyList<TacticalEmoteSpec> TacticalEmotes => _tacticalEmotes;
        public IReadOnlyList<ClassicsHeroSpec> ClassicsHeroes => _classicsHeroes;
        public int TotalPortraitCount => PortraitIds.Length;

        private readonly Dictionary<string, ArtAsset> _assets;
        private readonly Dictionary<string, ArtClip> _clips;
        private readonly Dictionary<string, ArtUiFamily> _uiFamilies;
        private readonly List<ArtClip> _fishSwimClips;
        private readonly Dictionary<uint, string> _speciesIndexToActorId = new();

        private static readonly SeaZoneArtSpec[] _seas =
        {
            new(FishingSeaZone.ShallowShores,    "青澜浅海", "1-20 倍 · 新手仙渔", "scenes/scene-shallow", 1, 20),
            new(FishingSeaZone.SpiritCoral,      "灵珊瑚礁", "10-100 倍 · 灵锦鲤出没", "scenes/scene-coral", 10, 100),
            new(FishingSeaZone.AbyssTrench,      "玄渊深海", "50-500 倍 · 玄海巨鲸", "scenes/scene-deep", 50, 500),
            new(FishingSeaZone.DragonKingPalace, "东海龙宫", "100-1000 倍 · 龙王共斗", "scenes/scene-palace", 100, 1000),
        };

        private static readonly SkillArtSpec[] _skills =
        {
            new(FishingSkillId.Freeze,     "ice",     "冰封", "skills/skill-ice",     "fx-ice",     20, 12f),
            new(FishingSkillId.Thunder,    "thunder", "雷网", "skills/skill-thunder", "fx-thunder", 50, 15f),
            new(FishingSkillId.Gather,     "gather",  "聚鱼", "skills/skill-gather",  "fx-gather",  30, 18f),
            new(FishingSkillId.LockTarget, "track",   "追踪", "skills/skill-track",   null,         10, 10f),
            new(FishingSkillId.Guard,      "guard",   "护持", "skills/skill-guard",   "fx-guard",   25, 20f),
            new(FishingSkillId.Surge,      "surge",   "激流", "skills/skill-surge",   "fx-surge",   40, 14f),
        };

        private static readonly TacticalEmoteSpec[] _tacticalEmotes =
        {
            new("focus-boss", "集火", "icons/multiplayer-v1/tactic-focus-boss"),
            new("ice-now",    "冰封", "icons/multiplayer-v1/tactic-freeze"),
            new("nice",       "漂亮", "icons/multiplayer-v1/tactic-thumbs-up"),
            new("haha",       "大丰收", "icons/multiplayer-v1/tactic-big-haul"),
            new("thanks",     "多谢", "icons/multiplayer-v1/tactic-thanks"),
            new("hold-on",    "稳住", "icons/multiplayer-v1/tactic-hold"),
        };

        private static readonly string[] CannonProjectileIds =
        {
            "cannons/projectiles/hulu",
            "cannons/projectiles/yunwen",
            "cannons/projectiles/lianhua",
            "cannons/projectiles/leizhen",
            "cannons/projectiles/hanjing",
            "cannons/projectiles/longyu",
        };

        private static readonly ClassicsHeroSpec[] _classicsHeroes =
        {
            // 三国演义
            new(6,  "三国", "关羽",   "三国 · 武圣青龙",   "青龙斩王", "Boss/高倍鱼伤害+12%，同桌合击额外+10%", HeroGuanYu,     HeroGuanYuPortrait,     AbilityQingLongZhanWang),
            new(9,  "三国", "诸葛亮", "三国 · 卧龙军师",   "卧龙奇门", "仙法技能灵币消耗-25%，冰封延长至6.5秒", HeroZhugeLiang, HeroZhugeLiangPortrait, AbilityJuQiXianYuan),
            new(10, "三国", "赵云",   "三国 · 常山银枪",   "常山银枪", "狂暴持续延长至10秒，狂暴Boss伤害+12%",  HeroZhaoYun,    HeroZhaoYunPortrait,    AbilityQingLongZhanWang),
            // 水浒传
            new(7,  "水浒", "鲁智深", "水浒 · 禅杖花和尚", "禅杖破浪", "护持13秒且反震双倍彩金，灵爆清场+1",   HeroLuZhishen,  HeroLuZhishenPortrait,  AbilityChanZhangPoLang),
            new(11, "水浒", "林冲",   "水浒 · 豹子头",     "风雪枪魂", "中大型灵鱼捕获率+10%，仙气蓄力+15%",   HeroLinChong,   HeroLinChongPortrait,   AbilityQingLongZhanWang),
            new(12, "水浒", "武松",   "水浒 · 打虎英雄",   "伏虎劲力", "Boss/高倍鱼收益+12%，护持反震+15仙气", HeroWuSong,     HeroWuSongPortrait,     AbilityChanZhangPoLang),
            // 西游记
            new(8,  "西游", "孙悟空", "西游 · 齐天大圣",   "大圣神通", "紫电连锁+1目标，金鱼王/悬赏+2碎片+15%", HeroSunWukong,  HeroSunWukongPortrait,  AbilityDaShengShenTong),
            new(13, "西游", "猪八戒", "西游 · 天蓬元帅",   "天蓬招财", "常规灵鱼收益+10%，额外掉落+1灵贝",     HeroZhuBajie,   HeroZhuBajiePortrait,   AbilityDaShengShenTong),
            new(14, "西游", "哪吒",   "西游 · 三坛海会",   "风火乾坤", "连锁/灵爆收益+15%，灵爆Boss破甲+35%",  HeroNeZha,      HeroNeZhaPortrait,      AbilityChanZhangPoLang),
        };

        private static readonly string[] PortraitIds =
        {
            "characters/portraits/fisher",
            "characters/portraits/healer",
            "characters/portraits/navigator",
            "characters/portraits/merchant",
            "characters/portraits/guide",
            "characters/portraits/elder",
            HeroGuanYuPortrait,
            HeroLuZhishenPortrait,
            HeroSunWukongPortrait,
            HeroZhugeLiangPortrait,
            HeroZhaoYunPortrait,
            HeroLinChongPortrait,
            HeroWuSongPortrait,
            HeroZhuBajiePortrait,
            HeroNeZhaPortrait,
        };

        public BuyuArtCatalog()
        {
            Database = BuyuArtLoader.LoadDatabase();
            _assets = Database.assets.ToDictionary(a => a.id, StringComparer.Ordinal);
            _clips = Database.clips.ToDictionary(c => c.id, StringComparer.Ordinal);
            _uiFamilies = (Database.uiFamilies ?? Array.Empty<ArtUiFamily>())
                .ToDictionary(u => u.id, StringComparer.Ordinal);
            PrimaryFont = BuyuArtLoader.LoadFont(Database.fontFile);
            try
            {
                DisplayFont = BuyuArtLoader.LoadFont(BuyuArtLoader.DefaultDisplayFontFile) ?? PrimaryFont;
            }
            catch
            {
                DisplayFont = PrimaryFont;
            }

            _fishSwimClips = Database.clips
                .Where(c => string.Equals(c.action, "swim", StringComparison.Ordinal))
                .OrderBy(c => c.actorId, StringComparer.Ordinal)
                .ToList();

            for (int i = 0; i < _fishSwimClips.Count; i++)
                _speciesIndexToActorId[(uint)(i + 1)] = _fishSwimClips[i].actorId;
        }

        public ArtAsset GetAsset(string id)
        {
            if (!_assets.TryGetValue(id, out var asset))
                throw new KeyNotFoundException($"BuyuArtCatalog: missing asset '{id}'");
            return asset;
        }

        public bool HasAsset(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (_assets.ContainsKey(id)) return true;
            string resolved = BuyuClient.Theme.BuyuThemeManager.Instance.ResolveAssetId(id);
            return !string.IsNullOrEmpty(resolved) && _assets.ContainsKey(resolved);
        }

        public Sprite LoadSprite(string assetId)
        {
            string resolvedId = BuyuClient.Theme.BuyuThemeManager.Instance.ResolveAssetId(assetId);
            string themeKey = BuyuClient.Theme.BuyuThemeManager.Instance.ActiveThemeKey;

            // Priority 1: Unity SpriteAtlas V2 Icon & UI Common Atlas (`SpriteAtlas.GetSprite(key)`)
            var atlasSpr = BuyuSpriteAtlasRegistry.TryGetSprite(themeKey, resolvedId);
            if (atlasSpr != null) return atlasSpr;
            if (!string.Equals(resolvedId, assetId, StringComparison.Ordinal))
            {
                atlasSpr = BuyuSpriteAtlasRegistry.TryGetSprite(themeKey, assetId);
                if (atlasSpr != null) return atlasSpr;
            }

            // Priority 2: Theme-resolved catalog asset (e.g. 1680x944 / 960x1056 shells & 1920x1080 sea maps)
            if (!string.IsNullOrEmpty(resolvedId) && _assets.TryGetValue(resolvedId, out var themedAsset))
            {
                if (BuyuClient.Theme.CityPackageGate.Settings == null || BuyuArtLoader.Available(themedAsset.file)
                    || !_assets.TryGetValue(assetId, out var baseline))
                    return BuyuArtLoader.LoadSprite(themedAsset);
                return BuyuArtLoader.LoadSprite(baseline);
            }

            return BuyuArtLoader.LoadSprite(GetAsset(assetId));
        }

        public ArtClip GetClip(string clipId)
        {
            if (!_clips.TryGetValue(clipId, out var clip))
                throw new KeyNotFoundException($"BuyuArtCatalog: missing clip '{clipId}'");
            return clip;
        }

        public bool TryGetClip(string clipId, out ArtClip clip) => _clips.TryGetValue(clipId, out clip);

        public ArtUiFamily GetUiFamily(string familyId)
        {
            if (!_uiFamilies.TryGetValue(familyId, out var family))
                throw new KeyNotFoundException($"BuyuArtCatalog: missing UI family '{familyId}'");
            return family;
        }

        public ArtCannon GetCannonByIndex(uint cannonId1Based)
        {
            int idx = Mathf.Clamp((int)cannonId1Based - 1, 0, Database.cannons.Length - 1);
            return Database.cannons[idx];
        }

        public string GetCannonProjectileId(uint cannonId1Based)
        {
            int idx = Mathf.Clamp((int)cannonId1Based - 1, 0, CannonProjectileIds.Length - 1);
            return CannonProjectileIds[idx];
        }

        public string GetTacticalEmoteIconId(string emoteId)
        {
            foreach (var e in _tacticalEmotes)
                if (string.Equals(e.EmoteId, emoteId, StringComparison.Ordinal))
                    return e.IconAssetId;
            return _tacticalEmotes[2].IconAssetId;
        }

        public string GetNetFxClipForShot(uint cannonBet, uint cannonId)
        {
            if (cannonBet >= 50 || cannonId >= 5) return ClipNetHigh;
            if (cannonBet >= 10 || cannonId >= 3) return ClipNetMid;
            return ClipNetLow;
        }

        public string GetBossDisplayName(string bossActorId) => bossActorId switch
        {
            "34-jinlongli" => "金龙锦鲤",
            "35-longwang"  => "龙王海龙",
            "36-xuanjing"  => "玄海巨鲸",
            _              => string.IsNullOrEmpty(bossActorId) ? "灵海妖王" : bossActorId,
        };

        public string GetFishDisplayName(uint speciesIndex1Based, string actorId)
        {
            string resolved = ResolveFishActorId(speciesIndex1Based, actorId);
            if (_clips.TryGetValue(resolved + "/swim", out var clip) && !string.IsNullOrEmpty(clip.name))
                return clip.name.Replace("·游动", "");
            return GetBossDisplayName(resolved);
        }

        public static string GetJackpotGlyphAssetId(char ch)
        {
            if (ch >= '0' && ch <= '9') return $"ui/multiplayer-v1/jackpot-glyphs/glyph-{ch}";
            if (ch == '+') return "ui/multiplayer-v1/jackpot-glyphs/glyph-plus";
            if (ch == '×' || ch == 'x' || ch == 'X') return "ui/multiplayer-v1/jackpot-glyphs/glyph-multiply";
            if (ch == ',') return "ui/multiplayer-v1/jackpot-glyphs/glyph-comma";
            return null;
        }

        public SeaZoneArtSpec GetSeaSpec(FishingSeaZone zone)
        {
            foreach (var s in _seas)
                if (s.Zone == zone) return s;
            return _seas[0];
        }

        public string GetHarborSceneId() => "scenes/scene-harbor";

        public string GetSeaCardPortraitId(FishingSeaZone zone) => zone switch
        {
            FishingSeaZone.ShallowShores    => HasAsset(V3SeaCardShallow) ? V3SeaCardShallow : "scenes/scene-shallow",
            FishingSeaZone.SpiritCoral      => HasAsset(V3SeaCardCoral)   ? V3SeaCardCoral   : "scenes/scene-coral",
            FishingSeaZone.AbyssTrench      => HasAsset(V3SeaCardDeep)    ? V3SeaCardDeep    : "scenes/scene-deep",
            FishingSeaZone.DragonKingPalace => HasAsset(V3SeaCardPalace)  ? V3SeaCardPalace  : "scenes/scene-palace",
            _                               => HasAsset(V3SeaCardShallow) ? V3SeaCardShallow : "scenes/scene-shallow",
        };

        public string GetPortraitId(uint portraitIndex) => PortraitIds[portraitIndex % (uint)PortraitIds.Length];

        public string GetPortraitFrameId(string cosmeticFrameId)
            => string.Equals(cosmeticFrameId, "cos_frame_fortune_gold", StringComparison.Ordinal)
                ? FrameFortuneGold
                : "ui/panels/portrait-frame";

        public bool TryGetClassicsHero(uint portraitIndex, out ClassicsHeroSpec hero)
        {
            uint idx = portraitIndex % (uint)PortraitIds.Length;
            foreach (var h in _classicsHeroes)
            {
                if (h.PortraitIndex == idx)
                {
                    hero = h;
                    return true;
                }
            }
            hero = default;
            return false;
        }

        public string GetAbilityIconId(uint portraitIndex)
        {
            if (TryGetClassicsHero(portraitIndex, out var h))
                return h.AbilityIconId;
            return AbilityJuQiXianYuan;
        }

        public string GetActiveHeroBlessingSummary(uint portraitIndex)
        {
            if (TryGetClassicsHero(portraitIndex, out var h))
                return $"【{h.Name} · {h.BlessingName}】{h.BlessingDesc}";
            return "【青云渔仙 · 聚气仙缘】捕鱼仙气蓄力速度 +20%，更快点燃狂暴";
        }

        public static string GetFactionBondIconId(BuyuClient.Proto.Fishing.FactionBondType bondType) => bondType switch
        {
            BuyuClient.Proto.Fishing.FactionBondType.FactionBondThreeKingdoms => BondThreeKingdoms,
            BuyuClient.Proto.Fishing.FactionBondType.FactionBondLiangshan     => BondLiangshan,
            BuyuClient.Proto.Fishing.FactionBondType.FactionBondJourneyWest   => BondHeavenlyMonkey,
            _                                                                 => null,
        };

        public string ResolveFishActorId(uint speciesIndex1Based, string explicitActorId)
        {
            if (!string.IsNullOrEmpty(explicitActorId) && _clips.ContainsKey(explicitActorId + "/swim"))
                return explicitActorId;
            if (_speciesIndexToActorId.TryGetValue(speciesIndex1Based, out var mapped))
                return mapped;
            int idx = (int)((Math.Max(1u, speciesIndex1Based) - 1u) % (uint)_fishSwimClips.Count);
            return _fishSwimClips[idx].actorId;
        }

        public ArtFrame GetGuardActiveShieldFrame()
        {
            var clip = GetClip("fx-guard");
            int idx = Mathf.Clamp(6, 0, clip.frames.Length - 1);
            return clip.frames[idx];
        }
    }
}
