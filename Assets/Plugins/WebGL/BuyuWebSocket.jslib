var BuyuWsLibrary = {
  $buyuWsState: {
    nextId: 1,
    sockets: {}
  },

  // Unified binary WebSocket bridge for ALL domestic mini-games & overseas web playables:
  // Auto-detects WeChat (wx), Douyin (tt), Kuaishou (ks), QQ (qq), Bilibili (bl),
  // Alipay (my), QuickGame (qg), and standard browser WebGL2 WebSocket
  // (Discord Activities, YouTube Playables, Poki, CrazyGames, Telegram Mini Apps).
  // Uses Unity 6 (Emscripten 3.1.x) makeDynCall macros.
  BuyuWs_Open: function (urlPtr, onOpenPtr, onMessagePtr, onErrorPtr, onClosePtr) {
    var url = UTF8ToString(urlPtr);
    var id = buyuWsState.nextId++;

    var invokeOpen = function (h) {
      {{{ makeDynCall('vi', 'onOpenPtr') }}}(h);
    };
    var invokeClose = function (h) {
      {{{ makeDynCall('vi', 'onClosePtr') }}}(h);
    };
    var dispatchBytes = function (arrayBuffer) {
      if (!arrayBuffer) return;
      var bytes = new Uint8Array(arrayBuffer);
      if (bytes.length === 0) return;
      var buf = _malloc(bytes.length);
      HEAPU8.set(bytes, buf);
      try {
        {{{ makeDynCall('viii', 'onMessagePtr') }}}(id, buf, bytes.length);
      } finally {
        _free(buf);
      }
    };
    var dispatchError = function (msg) {
      var text = msg || "WebSocket error";
      var len = lengthBytesUTF8(text) + 1;
      var buf = _malloc(len);
      stringToUTF8(text, buf, len);
      try {
        {{{ makeDynCall('vii', 'onErrorPtr') }}}(id, buf);
      } finally {
        _free(buf);
      }
    };

    var g = (typeof globalThis !== "undefined") ? globalThis : window;
    var miniHost = null;
    if (typeof wx !== "undefined" && typeof wx.connectSocket === "function") miniHost = wx;
    else if (typeof tt !== "undefined" && typeof tt.connectSocket === "function") miniHost = tt;
    else if (typeof ks !== "undefined" && typeof ks.connectSocket === "function") miniHost = ks;
    else if (typeof qq !== "undefined" && typeof qq.connectSocket === "function") miniHost = qq;
    else if (typeof bl !== "undefined" && typeof bl.connectSocket === "function") miniHost = bl;
    else if (typeof my !== "undefined" && typeof my.connectSocket === "function") miniHost = my;
    else if (typeof qg !== "undefined" && typeof qg.connectSocket === "function") miniHost = qg;
    else if (g && g.wx && typeof g.wx.connectSocket === "function") miniHost = g.wx;

    if (miniHost) {
      var task = miniHost.connectSocket({ url: url });
      buyuWsState.sockets[id] = { isMini: true, open: false, task: task };

      if (task && typeof task.onOpen === "function") {
        task.onOpen(function () {
          if (buyuWsState.sockets[id]) buyuWsState.sockets[id].open = true;
          invokeOpen(id);
        });
        task.onMessage(function (res) {
          if (res && res.data instanceof ArrayBuffer) {
            dispatchBytes(res.data);
          }
        });
        task.onError(function (err) {
          dispatchError(err && err.errMsg ? err.errMsg : "mini-game socket error");
        });
        task.onClose(function () {
          delete buyuWsState.sockets[id];
          invokeClose(id);
        });
      }
      return id;
    }

    // Standard WebGL2 browser WebSocket (Discord / YouTube Playables / Poki / CrazyGames / Telegram / Web)
    var ws = new WebSocket(url);
    ws.binaryType = "arraybuffer";
    buyuWsState.sockets[id] = { isMini: false, ws: ws };

    ws.onopen = function () { invokeOpen(id); };
    ws.onmessage = function (ev) {
      if (ev.data instanceof ArrayBuffer) dispatchBytes(ev.data);
    };
    ws.onerror = function () { dispatchError("WebSocket error"); };
    ws.onclose = function () {
      delete buyuWsState.sockets[id];
      invokeClose(id);
    };

    return id;
  },

  BuyuWs_Send: function (id, dataPtr, length) {
    var entry = buyuWsState.sockets[id];
    if (!entry) return;
    var slice = HEAPU8.slice(dataPtr, dataPtr + length);
    if (entry.isMini) {
      if (!entry.open || !entry.task) return;
      entry.task.send({ data: slice.buffer });
    } else {
      if (!entry.ws || entry.ws.readyState !== 1) return;
      entry.ws.send(slice);
    }
  },

  BuyuWs_Close: function (id) {
    var entry = buyuWsState.sockets[id];
    if (!entry) return;
    delete buyuWsState.sockets[id];
    try {
      if (entry.isMini && entry.task) entry.task.close({});
      else if (entry.ws) entry.ws.close();
    } catch (e) {}
  }
};

autoAddDeps(BuyuWsLibrary, '$buyuWsState');
mergeInto(LibraryManager.library, BuyuWsLibrary);
