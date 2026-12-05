using System;
using UnityEngine;

namespace BuyuClient.Net
{
    /// <summary>
    /// Coordinates the dual-connection online session:
    ///   1. Hall transport -> xuanming gate node (login, friend, team, guild,
    ///      chat, mail, rank, payment, buyu_match matchmaking).
    ///   2. Direct link -> independent fishing battle node (4-player real-time room).
    /// Automatically chooses WebSocket on WebGL2/Mini-Games and supports TCP or
    /// WebSocket on native PC/mobile.
    /// </summary>
    public sealed class BuyuSessionCoordinator : MonoBehaviour
    {
        [Header("Server Endpoints")]
        [SerializeField] private string gatewayHttpBaseUrl = "http://127.0.0.1:8081";
#pragma warning disable 0414
        [SerializeField] private bool preferWebSocketOnNative = true;
#pragma warning restore 0414

        public IFramedTransport HallTransport { get; private set; }
        public FishingDirectLink FishingLink { get; private set; }
        public GatewayHttpClient Gateway { get; private set; }
        private Action<FishingTicketAssignment> _ticketReissueHandler;

        public TransportKind PreferredTransport =>
#if UNITY_WEBGL && !UNITY_EDITOR
            TransportKind.WebSocket;
#else
            preferWebSocketOnNative ? TransportKind.WebSocket : TransportKind.Tcp;
#endif

        private void Awake()
        {
            Gateway = new GatewayHttpClient(gatewayHttpBaseUrl);
            FishingLink = new FishingDirectLink(
                CreateTransport,
                () => Time.realtimeSinceStartupAsDouble,
                assignment => _ticketReissueHandler?.Invoke(assignment));
        }

        public void SetGatewayBaseUrl(string baseUrl)
        {
            if (string.IsNullOrWhiteSpace(baseUrl)) return;
            gatewayHttpBaseUrl = baseUrl.TrimEnd('/');
            Gateway = new GatewayHttpClient(gatewayHttpBaseUrl);
        }

        public void SetTicketReissueHandler(Action<FishingTicketAssignment> handler)
        {
            _ticketReissueHandler = handler;
        }

        public void ConnectHall(string host, int tcpPort, int wsPort, bool useTls = false)
        {
            HallTransport?.Dispose();
            var kind = PreferredTransport;
            int port = kind == TransportKind.WebSocket ? wsPort : tcpPort;
            var endpoint = new TransportEndpoint(kind, host, port, "/ws", useTls);

            HallTransport = CreateTransport(kind);
            HallTransport.Connect(endpoint);
        }

        private void Update()
        {
            HallTransport?.Poll();
            FishingLink?.Tick();
        }

        private void OnDestroy()
        {
            FishingLink?.Dispose();
            HallTransport?.Dispose();
        }

        public static IFramedTransport CreateTransport(TransportKind kind)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebSocketFramedTransport();
#else
            return kind == TransportKind.WebSocket
                ? new WebSocketFramedTransport()
                : new TcpFramedTransport();
#endif
        }
    }
}
