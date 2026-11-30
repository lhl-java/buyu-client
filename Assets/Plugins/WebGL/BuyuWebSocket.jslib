mergeInto(LibraryManager.library, {
  $buyuWsState: {
    nextId: 1,
    sockets: {}
  },

  // Supports both WeChat Mini-Game (wx.connectSocket) and standard browser WebGL2 (WebSocket).
  // Uses Unity 6 (Emscripten 3.1.x) makeDynCall macros so WebGL & WeChat builds link cleanly.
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

    // WeChat Mini-Game native socket path
    if (typeof wx !== "undefined" && typeof wx.connectSocket === "function") {
      var task = wx.connectSocket({ url: url });
      buyuWsState.sockets[id] = { isWx: true, open: false, task: task };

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
        dispatchError(err && err.errMsg ? err.errMsg : "wx socket error");
      });

      task.onClose(function () {
        delete buyuWsState.sockets[id];
        invokeClose(id);
      });

      return id;
    }

    // Standard browser WebGL2 WebSocket path
    var ws = new WebSocket(url);
    ws.binaryType = "arraybuffer";
    buyuWsState.sockets[id] = { isWx: false, ws: ws };

    ws.onopen = function () {
      invokeOpen(id);
    };

    ws.onmessage = function (ev) {
      if (ev.data instanceof ArrayBuffer) {
        dispatchBytes(ev.data);
      }
    };

    ws.onerror = function () {
      dispatchError("WebSocket error");
    };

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
    if (entry.isWx) {
      if (!entry.open) return;
      entry.task.send({ data: slice.buffer });
    } else {
      if (entry.ws.readyState !== 1) return;
      entry.ws.send(slice);
    }
  },

  BuyuWs_Close: function (id) {
    var entry = buyuWsState.sockets[id];
    if (!entry) return;
    delete buyuWsState.sockets[id];
    try {
      if (entry.isWx) {
        entry.task.close({});
      } else {
        entry.ws.close();
      }
    } catch (e) {}
  }
});
