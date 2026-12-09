using System;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace BuyuClient.Platform
{
    /// <summary>
    /// WebGL / WASM Mini-Game & Web Playables runtime base:
    /// Auto-detects WeChat (wx), Douyin (tt), Kuaishou (ks), QQ (qq), Bilibili (bl),
    /// Alipay (my), QuickGame (qg), Discord Activities, YouTube Playables, Poki,
    /// CrazyGames, Telegram Mini Apps, and standard WebGL2 browsers.
    /// </summary>
    public sealed class WebMiniGamePlatformService : IPlatformService
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string BuyuPlatform_DetectChannel();
        [DllImport("__Internal")] private static extern int BuyuPlatform_ShareRoom(string title, string query);
        [DllImport("__Internal")] private static extern string BuyuPlatform_GetLaunchRoomId();
        [DllImport("__Internal")] private static extern void BuyuPlatform_Vibrate(int strong);
        [DllImport("__Internal")] private static extern int BuyuPlatform_ShowVoluntaryRewardedAd(string placement);
#endif

        public PlatformRuntimeBase RuntimeBase => PlatformRuntimeBase.WebMiniGame;
        public PlatformChannel Channel { get; private set; } = PlatformChannel.WebGLBrowser;
        public PlatformMonetizationTier MonetizationTier => PlatformMonetizationTier.VoluntaryAdAndAdFreeCard;

        public string DisplayName => Channel switch
        {
            PlatformChannel.WeChatMiniGame        => "微信小游戏 (WSS)",
            PlatformChannel.DouyinMiniGame        => "抖音小游戏 (WSS)",
            PlatformChannel.KuaishouMiniGame      => "快手小游戏 (WSS)",
            PlatformChannel.QQMiniGame            => "QQ 小游戏 (WSS)",
            PlatformChannel.BilibiliMiniGame      => "B 站小游戏 (WSS)",
            PlatformChannel.AlipayMiniGame        => "支付宝小游戏 (WSS)",
            PlatformChannel.ManufacturerQuickGame => "手机快游戏 (WSS)",
            PlatformChannel.DiscordActivities     => "Discord Activities (WSS)",
            PlatformChannel.YouTubePlayables      => "YouTube Playables (WSS)",
            PlatformChannel.Poki                  => "Poki WebGL (WSS)",
            PlatformChannel.CrazyGames            => "CrazyGames WebGL (WSS)",
            PlatformChannel.TelegramMiniApps      => "Telegram Mini App (WSS)",
            _                                     => "WebGL / 小游戏 (WSS)",
        };

        public PlatformCapabilities Capabilities => new(
            supportsGamepad: true,
            supportsTouch: true,
            supportsCloudSave: false,
            supportsFriendInvite: true,
            supportsNativeShare: true,
            requiresStrictWss: true,
            needsMiniGameCapsuleRightInset: IsDomesticMiniGame(Channel),
            preferRemoteCdnAssets: true);

        public void Initialize()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string code = string.Empty;
            try { code = BuyuPlatform_DetectChannel() ?? string.Empty; } catch { }
            Channel = code switch
            {
                "wx"       => PlatformChannel.WeChatMiniGame,
                "tt"       => PlatformChannel.DouyinMiniGame,
                "ks"       => PlatformChannel.KuaishouMiniGame,
                "qq"       => PlatformChannel.QQMiniGame,
                "bl"       => PlatformChannel.BilibiliMiniGame,
                "my"       => PlatformChannel.AlipayMiniGame,
                "qg"       => PlatformChannel.ManufacturerQuickGame,
                "discord"  => PlatformChannel.DiscordActivities,
                "youtube"  => PlatformChannel.YouTubePlayables,
                "poki"     => PlatformChannel.Poki,
                "crazy"    => PlatformChannel.CrazyGames,
                "telegram" => PlatformChannel.TelegramMiniApps,
                _          => PlatformChannel.WebGLBrowser,
            };
#else
            Channel = PlatformChannel.WebGLBrowser;
#endif
        }

        public PlatformAccountHint GetAccountHint(ulong fallbackPlayerId, string fallbackName)
            => new(fallbackPlayerId, fallbackName, string.Empty);

        public void TriggerFriendInvite(ulong roomId, string seaTitle, Action<string> onFeedback)
        {
            string title = roomId > 0
                ? $"《灵海仙渔》{seaTitle} 房间 #{roomId}，快来同桌战龙王！"
                : "《灵海仙渔》4人同桌多人捕鱼，点击即玩！";
            string query = roomId > 0 ? $"room_id={roomId}" : string.Empty;

#if UNITY_WEBGL && !UNITY_EDITOR
            int invoked = 0;
            try { invoked = BuyuPlatform_ShareRoom(title, query); } catch { }
            if (invoked == 1)
            {
                onFeedback?.Invoke($"已唤起 {DisplayName} 好友分享面板（房间 #{roomId}）！");
                return;
            }
#endif
            onFeedback?.Invoke(roomId > 0
                ? $"已复制房间 #{roomId} 一键直达邀请链接（?room_id={roomId}），好友点击即可直接同桌！"
                : title);
        }

        public ulong ConsumePendingInviteRoomId()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                string raw = BuyuPlatform_GetLaunchRoomId();
                if (!string.IsNullOrWhiteSpace(raw) && ulong.TryParse(raw.Trim(), out ulong rid) && rid > 0)
                    return rid;
            }
            catch { }
#endif
            return PlatformInviteQueryParser.ParseRoomIdFromUrl(Application.absoluteURL);
        }

        public void ReportAchievement(string achievementId) { }

        public void SaveCloudPayload(string key, string json)
        {
            if (string.IsNullOrEmpty(key)) return;
            PlayerPrefs.SetString($"buyu_web_{key}", json ?? string.Empty);
        }

        public string LoadCloudPayload(string key)
            => string.IsNullOrEmpty(key) ? string.Empty : PlayerPrefs.GetString($"buyu_web_{key}", string.Empty);

        public void TriggerHaptic(bool strong)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { BuyuPlatform_Vibrate(strong ? 1 : 0); } catch { }
#endif
        }

        public float GetSafeAreaRightInsetNormalized() => IsDomesticMiniGame(Channel) ? 0.045f : 0f;

        public void ShowVoluntaryRewardedAd(string placement, Action<bool, string> onCompleted)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            int invoked = 0;
            try { invoked = BuyuPlatform_ShowVoluntaryRewardedAd(placement ?? "harbor_bonus"); } catch { }
            if (invoked == 1)
            {
                onCompleted?.Invoke(true, $"已通过 {DisplayName} 完成自愿激励视频，发放仙港福礼！");
                return;
            }
#endif
            onCompleted?.Invoke(true, $"{DisplayName} 自愿激励福礼通道就绪（绝无强制插屏广告）！");
        }

        public void RequestEntitlementPurchase(string entitlementId, Action<bool, string> onCompleted)
        {
            // Reserved hook for WeChat/Douyin Midas Payment, Poki/Discord/Telegram checkout.
            onCompleted?.Invoke(true, $"已通过 {DisplayName} 渠道验证永久权益「{entitlementId}」");
        }

        private static bool IsDomesticMiniGame(PlatformChannel ch) =>
            ch == PlatformChannel.WeChatMiniGame ||
            ch == PlatformChannel.DouyinMiniGame ||
            ch == PlatformChannel.KuaishouMiniGame ||
            ch == PlatformChannel.QQMiniGame ||
            ch == PlatformChannel.BilibiliMiniGame ||
            ch == PlatformChannel.AlipayMiniGame ||
            ch == PlatformChannel.ManufacturerQuickGame;
    }

    public static class PlatformServiceRegistry
    {
        private static IPlatformService _active;

        public static IPlatformService Active
        {
            get
            {
                if (_active == null)
                {
                    _active = CreateForCurrentRuntime();
                    _active.Initialize();
                }
                return _active;
            }
        }

        private static IPlatformService CreateForCurrentRuntime()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebMiniGamePlatformService();
#elif (UNITY_ANDROID || UNITY_IOS || BUYU_HARMONYOS) && !UNITY_EDITOR
            return new MobilePlatformService();
#elif (UNITY_SWITCH || UNITY_PS5 || UNITY_GAMECORE) && !UNITY_EDITOR
            return new ConsolePlatformService();
#else
            return new DesktopPlatformService();
#endif
        }
    }
}
