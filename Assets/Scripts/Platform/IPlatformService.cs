using System;

namespace BuyuClient.Platform
{
    public enum PlatformRuntimeBase
    {
        DesktopPC = 0,       // Windows / macOS (Steam, Steam Deck, WeGame, Epic, TapTap PC, itch.io)
        NativeMobile = 1,    // Android / iOS / HarmonyOS NEXT (TapTap, App Store, Google Play, domestic stores)
        WebMiniGame = 2,     // WebGL / WASM (WeChat, Douyin, Kuaishou, QQ, Bilibili, Alipay, QuickGame, Discord, YouTube, Poki, CrazyGames, Telegram)
        ConsoleReserved = 3, // Nintendo Switch / Switch 2, PS5, Xbox Series X|S
    }

    public enum PlatformChannel
    {
        StandaloneEditor,
        // Desktop PC
        Steam,
        WeGame,
        EpicGames,
        TapTapPC,
        ItchIo,
        // Native Mobile
        TapTapAndroid,
        HaoyouKuaibao,
        BilibiliMobile,
        Store4399,
        AppStore,
        GooglePlay,
        AndroidDomesticStore,
        HarmonyOSNext,
        // Domestic Mini-Games
        WeChatMiniGame,
        DouyinMiniGame,
        KuaishouMiniGame,
        QQMiniGame,
        BilibiliMiniGame,
        AlipayMiniGame,
        ManufacturerQuickGame,
        // Overseas Web & Social Playables
        DiscordActivities,
        YouTubePlayables,
        Poki,
        CrazyGames,
        TelegramMiniApps,
        WebGLBrowser,
        // Consoles (reserved)
        NintendoSwitch,
        PlayStation5,
        XboxSeries,
    }

    public readonly struct PlatformCapabilities
    {
        public bool SupportsGamepad { get; }
        public bool SupportsTouch { get; }
        public bool SupportsCloudSave { get; }
        public bool SupportsFriendInvite { get; }
        public bool SupportsNativeShare { get; }
        public bool RequiresStrictWss { get; }
        public bool NeedsMiniGameCapsuleRightInset { get; }
        public bool PreferRemoteCdnAssets { get; }

        public PlatformCapabilities(
            bool supportsGamepad,
            bool supportsTouch,
            bool supportsCloudSave,
            bool supportsFriendInvite,
            bool supportsNativeShare,
            bool requiresStrictWss,
            bool needsMiniGameCapsuleRightInset,
            bool preferRemoteCdnAssets)
        {
            SupportsGamepad = supportsGamepad;
            SupportsTouch = supportsTouch;
            SupportsCloudSave = supportsCloudSave;
            SupportsFriendInvite = supportsFriendInvite;
            SupportsNativeShare = supportsNativeShare;
            RequiresStrictWss = requiresStrictWss;
            NeedsMiniGameCapsuleRightInset = needsMiniGameCapsuleRightInset;
            PreferRemoteCdnAssets = preferRemoteCdnAssets;
        }
    }

    public readonly struct PlatformAccountHint
    {
        public ulong SuggestedPlayerId { get; }
        public string SuggestedDisplayName { get; }
        public string AuthTicket { get; }

        public PlatformAccountHint(ulong suggestedPlayerId, string suggestedDisplayName, string authTicket)
        {
            SuggestedPlayerId = suggestedPlayerId;
            SuggestedDisplayName = suggestedDisplayName;
            AuthTicket = authTicket;
        }
    }

    /// <summary>
    /// Unified cross-platform adapter contract decoupling gameplay and multiplayer
    /// sync from PC stores, Mobile stores, Mini-Games, Web Playables, and Consoles.
    /// </summary>
    public interface IPlatformService
    {
        PlatformRuntimeBase RuntimeBase { get; }
        PlatformChannel Channel { get; }
        string DisplayName { get; }
        PlatformCapabilities Capabilities { get; }

        void Initialize();
        PlatformAccountHint GetAccountHint(ulong fallbackPlayerId, string fallbackName);
        void TriggerFriendInvite(ulong roomId, string seaTitle, Action<string> onFeedback);
        void ReportAchievement(string achievementId);
        void SaveCloudPayload(string key, string json);
        string LoadCloudPayload(string key);
        void TriggerHaptic(bool strong);
        float GetSafeAreaRightInsetNormalized();
    }
}
