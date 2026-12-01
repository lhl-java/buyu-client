mergeInto(LibraryManager.library, {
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
      if (typeof navigator !== "undefined" && navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(title);
      }
    } catch (e) {}
    return 0;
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
  }
});
