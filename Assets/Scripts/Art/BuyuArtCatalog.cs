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

    /// <summary>
    /// High-level typed facade over BuyuArtLoader and buyu-image's accepted
    /// art-database.json. Preserves native pivots, nine-slice borders, muzzle
    /// coordinates, and per-frame clip durations without modifying source art.
    /// </summary>
    public sealed class BuyuArtCatalog
    {
        public ArtDatabase Database { get; }
        public Font PrimaryFont { get; }
        public IReadOnlyDictionary<string, ArtAsset> Assets => _assets;
        public IReadOnlyDictionary<string, ArtClip> Clips => _clips;
        public IReadOnlyDictionary<string, ArtUiFamily> UiFamilies => _uiFamilies;
        public IReadOnlyList<ArtClip> FishSwimClips => _fishSwimClips;
        public IReadOnlyList<SeaZoneArtSpec> PlayableSeas => _seas;
        public IReadOnlyList<SkillArtSpec> Skills => _skills;

        private readonly Dictionary<string, ArtAsset> _assets;
        private readonly Dictionary<string, ArtClip> _clips;
        private readonly Dictionary<string, ArtUiFamily> _uiFamilies;
        private readonly List<ArtClip> _fishSwimClips;
        private readonly Dictionary<uint, string> _speciesIndexToActorId = new();

        private static readonly SeaZoneArtSpec[] _seas =
        {
            new(FishingSeaZone.ShallowShores, "青澜浅海", "1-20 倍 · 新手仙渔", "scenes/scene-shallow", 1, 20),
            new(FishingSeaZone.SpiritCoral,   "灵珊瑚礁", "10-100 倍 · 灵锦鲤出没", "scenes/scene-coral", 10, 100),
            new(FishingSeaZone.AbyssTrench,   "玄渊深海", "50-500 倍 · 玄海巨鲸", "scenes/scene-deep", 50, 500),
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

        private static readonly string[] PortraitIds =
        {
            "characters/portraits/fisher",
            "characters/portraits/healer",
            "characters/portraits/navigator",
            "characters/portraits/merchant",
            "characters/portraits/guide",
            "characters/portraits/elder",
        };

        public BuyuArtCatalog()
        {
            Database = BuyuArtLoader.LoadDatabase();
            _assets = Database.assets.ToDictionary(a => a.id, StringComparer.Ordinal);
            _clips = Database.clips.ToDictionary(c => c.id, StringComparer.Ordinal);
            _uiFamilies = (Database.uiFamilies ?? Array.Empty<ArtUiFamily>())
                .ToDictionary(u => u.id, StringComparer.Ordinal);
            PrimaryFont = BuyuArtLoader.LoadFont(Database.fontFile);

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

        public Sprite LoadSprite(string assetId) => BuyuArtLoader.LoadSprite(GetAsset(assetId));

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

        public SeaZoneArtSpec GetSeaSpec(FishingSeaZone zone)
        {
            foreach (var s in _seas)
                if (s.Zone == zone) return s;
            return _seas[0];
        }

        public string GetHarborSceneId() => "scenes/scene-harbor";

        public string GetPortraitId(uint portraitIndex)
        {
            return PortraitIds[portraitIndex % (uint)PortraitIds.Length];
        }

        public string ResolveFishActorId(uint speciesIndex1Based, string explicitActorId)
        {
            if (!string.IsNullOrEmpty(explicitActorId) && _clips.ContainsKey(explicitActorId + "/swim"))
                return explicitActorId;
            if (_speciesIndexToActorId.TryGetValue(speciesIndex1Based, out var mapped))
                return mapped;
            int idx = (int)((Math.Max(1u, speciesIndex1Based) - 1u) % (uint)_fishSwimClips.Count);
            return _fishSwimClips[idx].actorId;
        }

        /// <summary>
        /// Guard active shield uses peak frame index 6 of fx-guard per skill-art-bindings.json.
        /// </summary>
        public ArtFrame GetGuardActiveShieldFrame()
        {
            var clip = GetClip("fx-guard");
            int idx = Mathf.Clamp(6, 0, clip.frames.Length - 1);
            return clip.frames[idx];
        }
    }
}
