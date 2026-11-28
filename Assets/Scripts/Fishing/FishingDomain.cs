using System;

namespace BuyuClient.Fishing
{
    /// <summary>
    /// Four playable sea zones plus harbor hub aligned with buyu-image assets.
    /// </summary>
    public enum FishingSeaZone : uint
    {
        Harbor = 0,
        ShallowShores = 1,
        SpiritCoral = 2,
        AbyssTrench = 3,
        DragonKingPalace = 4,
    }

    public enum FishingSkillId : uint
    {
        Freeze = 1,
        LockTarget = 2,
        Guard = 3,
        Thunder = 4,
        Surge = 5,
        Gather = 6,
    }

    [Serializable]
    public struct FishingSeatState
    {
        public uint SeatIndex; // 0..3 (4-player real-time table)
        public ulong PlayerId;
        public string DisplayName;
        public uint CannonId;  // 1..6 aligned with buyu-image cannons
        public uint CannonBet;
        public long TableCoins;
        public float AimAngleDeg;
        public bool IsOnline;
    }

    /// <summary>
    /// Deterministic server-authoritative fish spawn event. Clients evaluate
    /// fish position from (PathId, SpawnServerTimeMs, Speed) to save bandwidth.
    /// </summary>
    [Serializable]
    public struct FishSpawnRecord
    {
        public ulong FishInstanceId;
        public uint FishSpeciesId; // 1..36 aligned with buyu-image fish catalog
        public uint PathId;
        public ulong SpawnServerTimeMs;
        public float SpeedScale;
        public uint Multiplier;
    }
}
