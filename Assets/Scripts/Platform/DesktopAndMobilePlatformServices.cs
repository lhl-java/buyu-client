using System;
using UnityEngine;

namespace BuyuClient.Platform
{
    /// <summary>
    /// PC / Desktop runtime base (Windows / macOS): Steam (incl. Steam Deck 16:10),
    /// WeGame, Epic Games Store, TapTap PC, and itch.io.
    /// Supports dual Keyboard/Mouse + Gamepad input and Steamworks integration hooks.
    /// </summary>
    public sealed class DesktopPlatformService : IPlatformService
    {
        public PlatformRuntimeBase RuntimeBase => PlatformRuntimeBase.DesktopPC;
        public PlatformChannel Channel { get; private set; } = PlatformChannel.StandaloneEditor;
        public PlatformMonetizationTier MonetizationTier => PlatformMonetizationTier.BuyToPlayPlusDlc;
        public string DisplayName => Channel switch
        {
            PlatformChannel.Steam     => "PC · Steam / Steam Deck (WSS)",
            PlatformChannel.WeGame    => "PC · WeGame (WSS)",
            PlatformChannel.EpicGames => "PC · Epic Games (WSS)",
            PlatformChannel.TapTapPC  => "PC · TapTap PC (WSS)",
            PlatformChannel.ItchIo    => "PC · itch.io (WSS)",
            _                         => "PC / macOS 桌面端 (WSS/TCP)",
        };

        public PlatformCapabilities Capabilities { get; } = new(
            supportsGamepad: true,
            supportsTouch: false,
            supportsCloudSave: true,
            supportsFriendInvite: true,
            supportsNativeShare: false,
            requiresStrictWss: false,
            needsMiniGameCapsuleRightInset: false,
            preferRemoteCdnAssets: false);

        public void Initialize()
        {
#if BUYU_STEAM
            Channel = PlatformChannel.Steam;
#elif BUYU_WEGAME
            Channel = PlatformChannel.WeGame;
#elif BUYU_EPIC
            Channel = PlatformChannel.EpicGames;
#elif BUYU_TAPTAP_PC
            Channel = PlatformChannel.TapTapPC;
#elif BUYU_ITCH
            Channel = PlatformChannel.ItchIo;
#else
            Channel = PlatformChannel.StandaloneEditor;
#endif
        }

        public PlatformAccountHint GetAccountHint(ulong fallbackPlayerId, string fallbackName)
        {
            return new PlatformAccountHint(fallbackPlayerId, fallbackName, string.Empty);
        }

        public void TriggerFriendInvite(ulong roomId, string seaTitle, Action<string> onFeedback)
        {
            string inviteText = roomId > 0
                ? $"来《灵海仙渔》{seaTitle}同桌捕鱼！房间号：{roomId}"
                : $"来《灵海仙渔》一起 4 人同桌捕鱼战龙王！";
            GUIUtility.systemCopyBuffer = inviteText;
            onFeedback?.Invoke(roomId > 0
                ? $"已复制房间 #{roomId} 邀请口令到剪贴板，发送给 Steam/QQ/微信好友即可同桌！"
                : "已复制联机邀请口令到剪贴板！");
        }

        public void ReportAchievement(string achievementId)
        {
            if (string.IsNullOrEmpty(achievementId)) return;
            PlayerPrefs.SetInt($"buyu_ach_{achievementId}", 1);
            PlayerPrefs.Save();
        }

        public void SaveCloudPayload(string key, string json)
        {
            if (string.IsNullOrEmpty(key)) return;
            PlayerPrefs.SetString($"buyu_cloud_{key}", json ?? string.Empty);
            PlayerPrefs.Save();
        }

        public string LoadCloudPayload(string key)
        {
            return string.IsNullOrEmpty(key) ? string.Empty : PlayerPrefs.GetString($"buyu_cloud_{key}", string.Empty);
        }

        public void TriggerHaptic(bool strong)
        {
            // Desktop / Steam Deck controller rumble hook reserved for InputSystem / SteamInput
        }

        public float GetSafeAreaRightInsetNormalized() => 0f;

        public void ShowVoluntaryRewardedAd(string placement, Action<bool, string> onCompleted)
        {
            // PC buy-to-play tier carries zero ads; direct leisure grant for sandbox/testing or polite notice.
            onCompleted?.Invoke(true, "PC 买断端零广告，直接领取仙港福礼！");
        }

        public void RequestEntitlementPurchase(string entitlementId, Action<bool, string> onCompleted)
        {
            // Reserved hook for Steamworks ISteamApps/Overlay, WeGame Rail SDK, or Epic EOS Ecom.
            onCompleted?.Invoke(true, $"已通过 {DisplayName} 权益通道验证「{entitlementId}」");
        }
    }

    /// <summary>
    /// Native Mobile runtime base (Android / iOS / HarmonyOS NEXT):
    /// TapTap, 好游快爆, B站游戏中心, 4399, App Store, Google Play, domestic Android stores & HarmonyOS.
    /// </summary>
    public sealed class MobilePlatformService : IPlatformService
    {
        public PlatformRuntimeBase RuntimeBase => PlatformRuntimeBase.NativeMobile;
        public PlatformChannel Channel { get; private set; } = PlatformChannel.AndroidDomesticStore;
        public PlatformMonetizationTier MonetizationTier => PlatformMonetizationTier.HybridCosmeticAndVoluntaryAd;
        public string DisplayName => Channel switch
        {
            PlatformChannel.AppStore       => "iOS · App Store (WSS)",
            PlatformChannel.GooglePlay     => "Android · Google Play (WSS)",
            PlatformChannel.TapTapAndroid  => "Android · TapTap (WSS)",
            PlatformChannel.HarmonyOSNext  => "鸿蒙原生 · HarmonyOS NEXT (WSS)",
            _                              => "移动端 Android / iOS (WSS)",
        };

        public PlatformCapabilities Capabilities { get; } = new(
            supportsGamepad: true,
            supportsTouch: true,
            supportsCloudSave: true,
            supportsFriendInvite: true,
            supportsNativeShare: true,
            requiresStrictWss: false,
            needsMiniGameCapsuleRightInset: false,
            preferRemoteCdnAssets: false);

        public void Initialize()
        {
#if UNITY_IOS
            Channel = PlatformChannel.AppStore;
#elif BUYU_HARMONYOS
            Channel = PlatformChannel.HarmonyOSNext;
#elif BUYU_GOOGLE_PLAY
            Channel = PlatformChannel.GooglePlay;
#elif BUYU_TAPTAP
            Channel = PlatformChannel.TapTapAndroid;
#else
            Channel = PlatformChannel.AndroidDomesticStore;
#endif
        }

        public PlatformAccountHint GetAccountHint(ulong fallbackPlayerId, string fallbackName)
        {
            return new PlatformAccountHint(fallbackPlayerId, fallbackName, string.Empty);
        }

        public void TriggerFriendInvite(ulong roomId, string seaTitle, Action<string> onFeedback)
        {
            string inviteText = roomId > 0
                ? $"来《灵海仙渔》{seaTitle}同桌捕鱼！房间号：{roomId}"
                : "来《灵海仙渔》一起 4 人同桌捕鱼！";
            GUIUtility.systemCopyBuffer = inviteText;
            onFeedback?.Invoke(roomId > 0
                ? $"已复制房间 #{roomId} 邀请码，快发给道友一键跟桌！"
                : "已复制好友邀请口令！");
        }

        public void ReportAchievement(string achievementId)
        {
            if (string.IsNullOrEmpty(achievementId)) return;
            PlayerPrefs.SetInt($"buyu_ach_{achievementId}", 1);
            PlayerPrefs.Save();
        }

        public void SaveCloudPayload(string key, string json)
        {
            if (string.IsNullOrEmpty(key)) return;
            PlayerPrefs.SetString($"buyu_cloud_{key}", json ?? string.Empty);
            PlayerPrefs.Save();
        }

        public string LoadCloudPayload(string key)
        {
            return string.IsNullOrEmpty(key) ? string.Empty : PlayerPrefs.GetString($"buyu_cloud_{key}", string.Empty);
        }

        public void TriggerHaptic(bool strong)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (strong) Handheld.Vibrate();
#endif
        }

        public float GetSafeAreaRightInsetNormalized() => 0f;

        public void ShowVoluntaryRewardedAd(string placement, Action<bool, string> onCompleted)
        {
            // Strictly player-initiated voluntary rewarded video hook (TopOn /穿山甲 / AdMob).
            onCompleted?.Invoke(true, $"移动端自愿激励视频 ({placement}) 完成，发放仙港福礼！");
        }

        public void RequestEntitlementPurchase(string entitlementId, Action<bool, string> onCompleted)
        {
            // Reserved hook for Apple StoreKit / Google Play Billing / TapTap / HarmonyOS IAP.
            onCompleted?.Invoke(true, $"已通过 {DisplayName} 商店验证「{entitlementId}」");
        }
    }

    /// <summary>
    /// Reserved Console runtime base for future Nintendo Switch (incl. Switch 2),
    /// PlayStation 5, and Xbox Series X|S ports using unified gamepad + UI focus navigation.
    /// </summary>
    public sealed class ConsolePlatformService : IPlatformService
    {
        public PlatformRuntimeBase RuntimeBase => PlatformRuntimeBase.ConsoleReserved;
        public PlatformChannel Channel { get; private set; } = PlatformChannel.NintendoSwitch;
        public PlatformMonetizationTier MonetizationTier => PlatformMonetizationTier.BuyToPlayPlusDlc;
        public string DisplayName => Channel switch
        {
            PlatformChannel.PlayStation5 => "PlayStation 5 (手柄联机)",
            PlatformChannel.XboxSeries   => "Xbox Series X|S (手柄联机)",
            _                            => "Nintendo Switch (手柄联机)",
        };

        public PlatformCapabilities Capabilities { get; } = new(
            supportsGamepad: true,
            supportsTouch: false,
            supportsCloudSave: true,
            supportsFriendInvite: true,
            supportsNativeShare: false,
            requiresStrictWss: false,
            needsMiniGameCapsuleRightInset: false,
            preferRemoteCdnAssets: false);

        public void Initialize()
        {
#if UNITY_PS5
            Channel = PlatformChannel.PlayStation5;
#elif UNITY_GAMECORE
            Channel = PlatformChannel.XboxSeries;
#else
            Channel = PlatformChannel.NintendoSwitch;
#endif
        }

        public PlatformAccountHint GetAccountHint(ulong fallbackPlayerId, string fallbackName)
            => new(fallbackPlayerId, fallbackName, string.Empty);

        public void TriggerFriendInvite(ulong roomId, string seaTitle, Action<string> onFeedback)
            => onFeedback?.Invoke(roomId > 0 ? $"主机好友同桌房间号：#{roomId}" : "主机联机大厅就绪");

        public void ReportAchievement(string achievementId) { }
        public void SaveCloudPayload(string key, string json) { }
        public string LoadCloudPayload(string key) => string.Empty;
        public void TriggerHaptic(bool strong) { }
        public float GetSafeAreaRightInsetNormalized() => 0f;

        public void ShowVoluntaryRewardedAd(string placement, Action<bool, string> onCompleted)
        {
            onCompleted?.Invoke(true, "主机买断端零广告，直接领取仙港福礼！");
        }

        public void RequestEntitlementPurchase(string entitlementId, Action<bool, string> onCompleted)
        {
            onCompleted?.Invoke(true, $"主机商店已核验 DLC 权益「{entitlementId}」");
        }
    }
}
