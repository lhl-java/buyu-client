using System;

namespace BuyuClient.Net
{
    public enum TransportKind
    {
        Tcp,
        WebSocket,
    }

    public readonly struct TransportEndpoint
    {
        public TransportKind Kind { get; }
        public string Host { get; }
        public int Port { get; }
        public string Path { get; }
        public bool UseTls { get; }

        public TransportEndpoint(
            TransportKind kind,
            string host,
            int port,
            string path = "/ws",
            bool useTls = false)
        {
            Kind = kind;
            Host = host;
            Port = port;
            Path = string.IsNullOrEmpty(path) ? "/ws" : path;
            UseTls = useTls;
        }

        public Uri ToWebSocketUri()
        {
            string scheme = UseTls ? "wss" : "ws";
            string normalizedPath = Path.StartsWith("/") ? Path : "/" + Path;
            return new Uri($"{scheme}://{Host}:{Port}{normalizedPath}");
        }

        public override string ToString() =>
            Kind == TransportKind.WebSocket
                ? ToWebSocketUri().ToString()
                : $"tcp://{Host}:{Port}";
    }

    /// <summary>
    /// Dual-stack framed connection abstraction shared by both native TCP and
    /// WebSocket (WebGL2 / WeChat / Douyin Mini-Games) transports.
    /// All events fire strictly on the Unity main thread inside <see cref="Poll"/>.
    /// </summary>
    public interface IFramedTransport : IDisposable
    {
        bool Connected { get; }

        event Action OnConnected;
        event Action<WireFrame> OnFrame;
        event Action<string> OnError;
        event Action OnDisconnected;

        void Connect(TransportEndpoint endpoint);
        void Send(string typeName, byte[] payload);
        void Poll();
    }
}
