mergeInto(LibraryManager.library, {
  // The interactive web entry already downloaded and verified these PNGs.
  // Keep the original bytes outside IL2CPP until the loading UI requests them.
  BuyuWeb_ReadBootPng: function (index, destination, capacity) {
    var files = globalThis["buyuBootPng"];
    var png = files && files[index];
    if (!png) return 0;
    if (!destination) return png.length;
    if (capacity !== png.length) return 0;
    HEAPU8.set(png, destination);
    files[index] = null;
    return capacity;
  },

  BuyuPlatform_DetectChannel: function () {
    var ch = "web";
    try {
      var g = (typeof globalThis !== "undefined") ? globalThis : window;
      if (typeof tt !== "undefined" && tt.connectSocket) ch = "tt";
      else if (typeof ks !== "undefined" && ks.connectSocket) ch = "ks";
      else if (typeof qq !== "undefined" && qq.connectSocket) ch = "qq";
      else if (typeof bl !== "undefined" && bl.connectSocket) ch = "bl";
      else if (typeof my !== "undefined" && my.connectSocket) ch = "my";
      else if (typeof qg !== "undefined" && qg.connectSocket) ch = "qg";
      else if (typeof wx !== "undefined" && wx.connectSocket) ch = "wx";
      else if (g && g.Telegram && g.Telegram.WebApp) ch = "telegram";
      else if (g && g.ytgame) ch = "youtube";
      else if (g && g.PokiSDK) ch = "poki";
      else if (g && g.CrazyGames) ch = "crazy";
      else if (typeof location !== "undefined" && location.hostname && location.hostname.indexOf("discordsays.com") >= 0) ch = "discord";
    } catch (e) {}

    var len = lengthBytesUTF8(ch) + 1;
    var buf = _malloc(len);
    stringToUTF8(ch, buf, len);
    return buf;
  },

  BuyuPlatform_ShareRoom: function (titlePtr, queryPtr) {
    var title = UTF8ToString(titlePtr);
    var query = UTF8ToString(queryPtr);
    try {
      var host = (typeof wx !== "undefined" && wx.shareAppMessage) ? wx :
                 (typeof tt !== "undefined" && tt.shareAppMessage) ? tt :
                 (typeof ks !== "undefined" && ks.shareAppMessage) ? ks :
                 (typeof qq !== "undefined" && qq.shareAppMessage) ? qq : null;
      if (host) {
        host.shareAppMessage({ title: title, query: query });
        return 1;
      }
      var shareText = title;
      if (query && typeof location !== "undefined" && location.origin && location.pathname) {
        shareText = title + " " + location.origin + location.pathname + "?" + query;
      }
      if (typeof navigator !== "undefined" && navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(shareText);
      }
    } catch (e) {}
    return 0;
  },

  BuyuPlatform_GetLaunchRoomId: function () {
    var rid = "";
    try {
      var g = (typeof globalThis !== "undefined") ? globalThis : window;
      if (g && g.__BUYU_PENDING_ROOM_ID) {
        rid = String(g.__BUYU_PENDING_ROOM_ID);
        g.__BUYU_PENDING_ROOM_ID = "";
      }
      if (!rid) {
        var mini = (typeof wx !== "undefined" && wx.getLaunchOptionsSync) ? wx :
                   (typeof tt !== "undefined" && tt.getLaunchOptionsSync) ? tt :
                   (typeof ks !== "undefined" && ks.getLaunchOptionsSync) ? ks :
                   (typeof qq !== "undefined" && qq.getLaunchOptionsSync) ? qq : null;
        if (mini) {
          var opt = mini.getLaunchOptionsSync();
          if (opt && opt.query) {
            rid = String(opt.query.room_id || opt.query.room || "");
          }
          if (mini.onShow && g && !g.__BUYU_ONSHOW_BOUND) {
            g.__BUYU_ONSHOW_BOUND = true;
            mini.onShow(function (res) {
              if (res && res.query && (res.query.room_id || res.query.room)) {
                g.__BUYU_PENDING_ROOM_ID = String(res.query.room_id || res.query.room);
              }
            });
          }
        }
      }
      if (!rid && typeof location !== "undefined" && location.search) {
        var params = new URLSearchParams(location.search);
        rid = params.get("room_id") || params.get("room") || "";
      }
    } catch (e) {}
    var len = lengthBytesUTF8(rid) + 1;
    var buf = _malloc(len);
    stringToUTF8(rid, buf, len);
    return buf;
  },

  BuyuPlatform_Vibrate: function (strong) {
    try {
      var host = (typeof wx !== "undefined") ? wx :
                 (typeof tt !== "undefined") ? tt :
                 (typeof ks !== "undefined") ? ks :
                 (typeof qq !== "undefined") ? qq : null;
      if (host) {
        if (strong && host.vibrateLong) { host.vibrateLong({}); return; }
        if (host.vibrateShort) { host.vibrateShort({ type: strong ? "heavy" : "light" }); return; }
      }
      if (typeof navigator !== "undefined" && navigator.vibrate) {
        navigator.vibrate(strong ? 60 : 20);
      }
    } catch (e) {}
  },

  // Strictly player-initiated voluntary rewarded video ad (NEVER forced interstitial)
  BuyuPlatform_ShowVoluntaryRewardedAd: function (placementPtr) {
    var placement = UTF8ToString(placementPtr);
    try {
      var g = (typeof globalThis !== "undefined") ? globalThis : window;
      var mini = (typeof wx !== "undefined" && wx.createRewardedVideoAd) ? wx :
                 (typeof tt !== "undefined" && tt.createRewardedVideoAd) ? tt :
                 (typeof ks !== "undefined" && ks.createRewardedVideoAd) ? ks :
                 (typeof qq !== "undefined" && qq.createRewardedVideoAd) ? qq : null;
      if (mini && g && g.__BUYU_REWARDED_AD_UNIT_ID) {
        var ad = mini.createRewardedVideoAd({ adUnitId: g.__BUYU_REWARDED_AD_UNIT_ID });
        if (ad && ad.show) { ad.show().catch(function () { if (ad.load) ad.load().then(function () { return ad.show(); }); }); }
        return 1;
      }
      if (g && g.PokiSDK && typeof g.PokiSDK.rewardedBreak === "function") {
        g.PokiSDK.rewardedBreak();
        return 1;
      }
      if (g && g.CrazyGames && g.CrazyGames.SDK && g.CrazyGames.SDK.ad && typeof g.CrazyGames.SDK.ad.requestAd === "function") {
        g.CrazyGames.SDK.ad.requestAd("rewarded");
        return 1;
      }
    } catch (e) {}
    return 0;
  }
});
