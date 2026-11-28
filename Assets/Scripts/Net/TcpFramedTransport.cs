#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Threading;

namespace BuyuClient.Net
{
    /// <summary>
    /// Native TCP framed transport for PC / iOS / Android / Unity Editor.
    /// Uses MuduoWireFraming so it talks directly to xuanming-server-mmo gate
    /// and fishing battle nodes.
    /// </summary>
    public sealed class TcpFramedTransport : IFramedTransport
    {
        public const int MaxOutboxFrames = 1024;
        public const int ConnectTimeoutMs = 5000;

        private readonly object _lifecycle = new();
        private readonly BlockingCollection<byte[]> _outbox = new(new ConcurrentQueue<byte[]>(), MaxOutboxFrames);
        private readonly ConcurrentQueue<WireFrame> _inbox = new();
        private readonly ConcurrentQueue<string> _errors = new();

        private TcpClient _tcp;
        private NetworkStream _stream;
        private Thread _connectThread;
        private Thread _readerThread;
        private Thread _writerThread;

        private volatile bool _running;
        private volatile bool _disposed;
        private int _connectedPending;
        private int _disconnectPending;
        private int _disconnectFired;

        public bool Connected => _running && _tcp?.Client?.Connected == true;

        public event Action OnConnected;
        public event Action<WireFrame> OnFrame;
        public event Action<string> OnError;
        public event Action OnDisconnected;

        public void Connect(TransportEndpoint endpoint)
        {
            if (endpoint.Kind != TransportKind.Tcp)
                throw new ArgumentException($"TcpFramedTransport requires Tcp endpoint, got {endpoint.Kind}");

            lock (_lifecycle)
            {
                if (_disposed) throw new ObjectDisposedException(nameof(TcpFramedTransport));
                if (_tcp != null) throw new InvalidOperationException("connection already started");
                _tcp = new TcpClient { NoDelay = true };
            }

            _connectThread = new Thread(() => ConnectWorker(endpoint))
            {
                IsBackground = true,
                Name = "BuyuTcpConnect",
            };
            _connectThread.Start();
        }

        private void ConnectWorker(TransportEndpoint endpoint)
        {
            try
            {
                var task = _tcp.ConnectAsync(endpoint.Host, endpoint.Port);
                if (!task.Wait(ConnectTimeoutMs))
                    throw new TimeoutException($"TCP connect timeout to {endpoint}");

                lock (_lifecycle)
                {
                    if (_disposed) return;
                    _stream = _tcp.GetStream();
                    _running = true;
                    Interlocked.Exchange(ref _connectedPending, 1);

                    _readerThread = new Thread(ReaderLoop) { IsBackground = true, Name = "BuyuTcpReader" };
                    _writerThread = new Thread(WriterLoop) { IsBackground = true, Name = "BuyuTcpWriter" };
                    _readerThread.Start();
                    _writerThread.Start();
                }
            }
            catch (Exception ex)
            {
                _errors.Enqueue($"TCP connect failed ({endpoint}): {ex.Message}");
                SignalDisconnect();
            }
        }

        public void Send(string typeName, byte[] payload)
        {
            if (!_running) throw new InvalidOperationException("TCP transport is not connected");
            byte[] encoded = MuduoWireFraming.Encode(typeName, payload);
            if (!_outbox.TryAdd(encoded, millisecondsTimeout: 50))
            {
                _errors.Enqueue("TCP outbox full; closing connection");
                _running = false;
                try { _stream?.Close(); } catch { }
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

        private void ReaderLoop()
        {
            byte[] buf = new byte[64 * 1024];
            int filled = 0;
            try
            {
                while (_running)
                {
                    if (filled == buf.Length)
                    {
                        var bigger = new byte[buf.Length * 2];
                        Buffer.BlockCopy(buf, 0, bigger, 0, filled);
                        buf = bigger;
                    }

                    int n = _stream.Read(buf, filled, buf.Length - filled);
                    if (n <= 0) break;
                    filled += n;

                    int offset = 0;
                    while (MuduoWireFraming.TryDecode(buf, offset, filled - offset, out WireFrame frame, out int consumed))
                    {
                        offset += consumed;
                        _inbox.Enqueue(frame);
                    }

                    if (offset > 0)
                    {
                        int remaining = filled - offset;
                        if (remaining > 0)
                            Buffer.BlockCopy(buf, offset, buf, 0, remaining);
                        filled = remaining;
                    }
                }
            }
            catch (Exception ex)
            {
                if (_running && !_disposed)
                    _errors.Enqueue($"TCP read error: {ex.Message}");
            }
            finally
            {
                SignalDisconnect();
            }
        }

        private void WriterLoop()
        {
            try
            {
                foreach (byte[] frame in _outbox.GetConsumingEnumerable())
                {
                    if (!_running) break;
                    _stream.Write(frame, 0, frame.Length);
                }
            }
            catch (Exception ex)
            {
                if (_running && !_disposed)
                    _errors.Enqueue($"TCP write error: {ex.Message}");
            }
            finally
            {
                SignalDisconnect();
            }
        }

        private void SignalDisconnect()
        {
            _running = false;
            try { _outbox.CompleteAdding(); } catch { }
            try { _stream?.Close(); } catch { }
            try { _tcp?.Close(); } catch { }
            Interlocked.Exchange(ref _disconnectPending, 1);
        }

        public void Dispose()
        {
            lock (_lifecycle)
            {
                if (_disposed) return;
                _disposed = true;
                _running = false;
            }
            try { _outbox.CompleteAdding(); } catch { }
            try { _stream?.Close(); } catch { }
            try { _tcp?.Close(); } catch { }
        }
    }
}
#endif
