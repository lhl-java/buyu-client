mergeInto(LibraryManager.library, {
  $buyuWsState: {
    nextId: 1,
    sockets: {}
  },

  BuyuWs_Open: function (urlPtr, onOpenPtr, onMessagePtr, onErrorPtr, onClosePtr) {
    var url = UTF8ToString(urlPtr);
    var id = buyuWsState.nextId++;
    var ws = new WebSocket(url);
    ws.binaryType = "arraybuffer";
    buyuWsState.sockets[id] = ws;

    ws.onopen = function () {
      dynCall("vi", onOpenPtr, [id]);
    };

    ws.onmessage = function (ev) {
      if (ev.data instanceof ArrayBuffer) {
        var bytes = new Uint8Array(ev.data);
        var buf = _malloc(bytes.length);
        HEAPU8.set(bytes, buf);
        try {
          dynCall("viii", onMessagePtr, [id, buf, bytes.length]);
        } finally {
          _free(buf);
        }
      }
    };

    ws.onerror = function () {
      var msg = "WebSocket error";
      var len = lengthBytesUTF8(msg) + 1;
      var buf = _malloc(len);
      stringToUTF8(msg, buf, len);
      try {
        dynCall("vii", onErrorPtr, [id, buf]);
      } finally {
        _free(buf);
      }
    };

    ws.onclose = function () {
      delete buyuWsState.sockets[id];
      dynCall("vi", onClosePtr, [id]);
    };

    return id;
  },

  BuyuWs_Send: function (id, dataPtr, length) {
    var ws = buyuWsState.sockets[id];
    if (!ws || ws.readyState !== 1) return;
    ws.send(HEAPU8.slice(dataPtr, dataPtr + length));
  },

  BuyuWs_Close: function (id) {
    var ws = buyuWsState.sockets[id];
    if (!ws) return;
    delete buyuWsState.sockets[id];
    try { ws.close(); } catch (e) {}
  }
});
