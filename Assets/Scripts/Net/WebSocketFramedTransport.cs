using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using AOT;
#else
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
#endif

namespace BuyuClient.Net
{
    /// <summary>
    /// Binary WebSocket framed transport carrying MuduoWireFraming envelopes.
    /// - On WebGL2 (WeChat / Douyin Mini-Games): delegates to BuyuWebSocket.jslib.
    /// - On Native / Unity Editor: uses System.Net.WebSockets.ClientWebSocket so
    ///   WebSocket server paths can be tested directly inside the Unity Editor.
    /// </summary>
    public sealed class WebSocketFramedTransport : IFramedTransport
    {
        public event Action OnConnected;
        public event Action<WireFrame> OnFrame;
        public event Action<string> OnError;
        public event Action OnDisconnected;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int BuyuWs_Open(
            string url,
            Action<int> onOpen,
            Action<int, IntPtr, int> onMessage,
            Action<int, string> onError,
            Action<int> onClose);

        [DllImport("__Internal")]
        private static extern void BuyuWs_Send(int handle, byte[] data, int length);

        [DllImport("__Internal")]
        private static extern void BuyuWs_Close(int handle);

        private static readonly Dictionary<int, WebSocketFramedTransport> Instances = new();

        private readonly Queue<WireFrame> _inbox = new();
        private readonly Queue<string> _errors = new();
        private int _handle = -1;
        private bool _connected;
        private bool _connectedPending;
        private bool _disconnectPending;
        private bool _disconnectFired;
        private bool _disposed;

        public bool Connected => _connected && !_disposed;

        public void Connect(TransportEndpoint endpoint)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(WebSocketFramedTransport));
            if (_handle >= 0) throw new InvalidOperationException("WebSocket already started");

            string url = endpoint.ToWebSocketUri().ToString();
            _handle = BuyuWs_Open(url, OnJsOpen, OnJsMessage, OnJsError, OnJsClose);
            Instances[_handle] = this;
        }

        public void Send(string typeName, byte[] payload)
        {
            if (!Connected) throw new InvalidOperationException("WebSocket is not connected");
            byte[] encoded = MuduoWireFraming.Encode(typeName, payload);
            BuyuWs_Send(_handle, encoded, encoded.Length);
        }

        public void Poll()
        {
            if (_disposed) return;

            if (_connectedPending)
            {
                _connectedPending = false;
                OnConnected?.Invoke();
            }

            while (!_disposed && _errors.Count > 0)
                OnError?.Invoke(_errors.Dequeue());

            while (!_disposed && _inbox.Count > 0)
                OnFrame?.Invoke(_inbox.Dequeue());

            if (!_disposed && _disconnectPending)
            {
                _disconnectPending = false;
                if (!_disconnectFired)
                {
                    _disconnectFired = true;
                    OnDisconnected?.Invoke();
                }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _connected = false;
            if (_handle >= 0)
            {
                int h = _handle;
                _handle = -1;
                Instances.Remove(h);
                BuyuWs_Close(h);
            }
        }

        [MonoPInvokeCallback(typeof(Action<int>))]
        private static void OnJsOpen(int handle)
        {
            if (!Instances.TryGetValue(handle, out var self)) return;
            self._connected = true;
            self._connectedPending = true;
        }

        [MonoPInvokeCallback(typeof(Action<int, IntPtr, int>))]
        private static void OnJsMessage(int handle, IntPtr ptr, int length)
        {
            if (!Instances.TryGetValue(handle, out var self) || length <= 0) return;
            byte[] bytes = new byte[length];
            Marshal.Copy(ptr, bytes, 0, length);
            try
            {
                int offset = 0;
                while (MuduoWireFraming.TryDecode(bytes, offset, bytes.Length - offset, out WireFrame frame, out int consumed))
                {
                    offset += consumed;
                    self._inbox.Enqueue(frame);
                }
            }
            catch (Exception ex)
            {
                self._errors.Enqueue($"WS decode error: {ex.Message}");
            }
        }

        [MonoPInvokeCallback(typeof(Action<int, string>))]
        private static void OnJsError(int handle, string error)
        {
            if (!Instances.TryGetValue(handle, out var self)) return;
            self._errors.Enqueue($"WS error: {error}");
        }

        [MonoPInvokeCallback(typeof(Action<int>))]
        private static void OnJsClose(int handle)
        {
            if (!Instances.TryGetValue(handle, out var self)) return;
            self._connected = false;
            self._disconnectPending = true;
            Instances.Remove(handle);
        }
#else
        private readonly ConcurrentQueue<WireFrame> _inbox = new();
        private readonly ConcurrentQueue<string> _errors = new();
        private readonly SemaphoreSlim _sendGate = new(1, 1);

        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private volatile bool _running;
        private volatile bool _disposed;
        private int _connectedPending;
        private int _disconnectPending;
        private int _disconnectFired;

        public bool Connected => _running && _ws?.State == WebSocketState.Open;

        public void Connect(TransportEndpoint endpoint)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(WebSocketFramedTransport));
            if (_ws != null) throw new InvalidOperationException("WebSocket already started");

            _ws = new ClientWebSocket();
            _cts = new CancellationTokenSource();
            Uri uri = endpoint.ToWebSocketUri();
            _ = Task.Run(() => RunLoopAsync(uri, _cts.Token));
        }

        public void Send(string typeName, byte[] payload)
        {
            if (!Connected) throw new InvalidOperationException("WebSocket is not connected");
            byte[] encoded = MuduoWireFraming.Encode(typeName, payload);
            _ = SendAsync(encoded, _cts.Token);
        }

        private async Task SendAsync(byte[] data, CancellationToken ct)
        {
            try
            {
                await _sendGate.WaitAsync(ct).ConfigureAwait(false);
                try
                {
                    if (_ws?.State == WebSocketState.Open)
                    {
                        await _ws.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Binary, true, ct)
                            .ConfigureAwait(false);
                    }
                }
                finally
                {
                    _sendGate.Release();
                }
            }
            catch (Exception ex)
            {
                if (_running && !_disposed)
                    _errors.Enqueue($"WS send error: {ex.Message}");
            }
        }

        private async Task RunLoopAsync(Uri uri, CancellationToken ct)
        {
            try
            {
                await _ws.ConnectAsync(uri, ct).ConfigureAwait(false);
                _running = true;
                Interlocked.Exchange(ref _connectedPending, 1);

                byte[] chunk = new byte[16 * 1024];
                using var ms = new MemoryStream();
                while (_running && _ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
                {
                    ms.SetLength(0);
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await _ws.ReceiveAsync(new ArraySegment<byte>(chunk), ct).ConfigureAwait(false);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            _running = false;
                            break;
                        }
                        if (result.Count > 0)
                            ms.Write(chunk, 0, result.Count);
                    }
                    while (!result.EndOfMessage);

                    if (!_running || ms.Length == 0) continue;
                    byte[] raw = ms.ToArray();
                    int offset = 0;
                    while (MuduoWireFraming.TryDecode(raw, offset, raw.Length - offset, out WireFrame frame, out int consumed))
                    {
                        offset += consumed;
                        _inbox.Enqueue(frame);
                    }
                }
            }
            catch (Exception ex)
            {
                if (!_disposed)
                    _errors.Enqueue($"WS error ({uri}): {ex.Message}");
            }
            finally
            {
                _running = false;
                Interlocked.Exchange(ref _disconnectPending, 1);
            }
        }

        public void Poll()
        {
            if (_disposed) return;

            if (Interlocked.Exchange(ref _connectedPending, 0) == 1)
                OnConnected?.Invoke();

            while (!_disposed && _errors.TryDequeue(out string err))
                OnError?.Invoke(err);

            while (!_disposed && _inbox.TryDequeue(out WireFrame frame))
                OnFrame?.Invoke(frame);

            if (!_disposed && Interlocked.Exchange(ref _disconnectPending, 0) == 1)
            {
                if (Interlocked.Exchange(ref _disconnectFired, 1) == 0)
                    OnDisconnected?.Invoke();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _running = false;
            try { _cts?.Cancel(); } catch { }
            try { _ws?.Dispose(); } catch { }
            try { _cts?.Dispose(); } catch { }
            try { _sendGate.Dispose(); } catch { }
        }
#endif
    }
}
