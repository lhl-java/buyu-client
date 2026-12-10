using System;

namespace BuyuClient.Net
{
    public enum FishingLinkState
    {
        Idle,
        Connecting,
        Handshaking,
        Verified,
        Closed,
    }

    public enum FishingLinkCloseReason
    {
        TableLeft,
        HostClosed,
        TableGone,
        Unreachable,
        Superseded,
    }

    public readonly struct FishingTicketAssignment
    {
        public ulong RoomId { get; }
        public uint SeaZoneId { get; }
        public uint SeatIndex { get; }
        public TransportEndpoint Endpoint { get; }
        public byte[] TicketPayload { get; }
        public byte[] TicketSignature { get; }
        public long TicketDeadlineUnixSec { get; }

        public FishingTicketAssignment(
            ulong roomId,
            uint seaZoneId,
            uint seatIndex,
            TransportEndpoint endpoint,
            byte[] ticketPayload,
            byte[] ticketSignature,
            long ticketDeadlineUnixSec)
        {
            RoomId = roomId;
            SeaZoneId = seaZoneId;
            SeatIndex = seatIndex;
            Endpoint = endpoint;
            TicketPayload = ticketPayload;
            TicketSignature = ticketSignature;
            TicketDeadlineUnixSec = ticketDeadlineUnixSec;
        }
    }

    /// <summary>
    /// Second persistent connection directly to the independent C++ fishing battle
    /// server node (TCP on native or WebSocket on WebGL2/Mini-Games).
    /// Mirrors xuanming-server-mmo's BattleDirectLink lifecycle:
    ///   1. Hall receives FishingRoomAssigned -> ConnectToRoom(assignment)
    ///   2. Transport connects -> send fishing.FishingTokenVerifyRequest
    ///   3. Server responds verified -> live 4-player table traffic runs on this link
    ///   4. Unexpected drop -> 1 same-ticket retry, then exponential ticket reissue
    /// </summary>
    public sealed class FishingDirectLink : IDisposable
    {
        public const string HandshakeRequestType = "fishing.FishingTokenVerifyRequest";
        public const string HandshakeResponseType = "fishing.FishingTokenVerifyResponse";
        public const int MaxSameTicketRetries = 1;
        public const int MaxTicketReissues = 3;

        private readonly Func<TransportKind, IFramedTransport> _transportFactory;
        private readonly Func<double> _clockSec;
        private readonly Action<FishingTicketAssignment> _requestTicketReissue;

        private IFramedTransport _transport;
        private FishingTicketAssignment _current;
        private bool _hasAssignment;
        private int _sameTicketRetries;
        private int _reissueCount;
        private double _nextRetryAtSec;
        private bool _waitingRetry;

        public FishingLinkState State { get; private set; } = FishingLinkState.Idle;
        public ulong ActiveRoomId => _hasAssignment ? _current.RoomId : 0;

        public event Action<FishingLinkState> OnStateChanged;
        public event Action<WireFrame> OnRoomFrame;
        public event Action<string> OnError;
        public event Action<FishingLinkCloseReason> OnClosed;

        public FishingDirectLink(
            Func<TransportKind, IFramedTransport> transportFactory,
            Func<double> clockSec,
            Action<FishingTicketAssignment> requestTicketReissue = null)
        {
            _transportFactory = transportFactory ?? throw new ArgumentNullException(nameof(transportFactory));
            _clockSec = clockSec ?? throw new ArgumentNullException(nameof(clockSec));
            _requestTicketReissue = requestTicketReissue;
        }

        public void ConnectToRoom(FishingTicketAssignment assignment, byte[] serializedVerifyRequest)
        {
            ConnectInternal(assignment, serializedVerifyRequest, resetReissueCount: true);
        }

        /// <summary>Reconnects with a freshly reissued ticket while preserving the reissue retry budget.</summary>
        public void ConnectReissuedRoom(FishingTicketAssignment assignment, byte[] serializedVerifyRequest)
        {
            ConnectInternal(assignment, serializedVerifyRequest, resetReissueCount: false);
        }

        private void ConnectInternal(FishingTicketAssignment assignment, byte[] serializedVerifyRequest, bool resetReissueCount)
        {
            if (_hasAssignment && State != FishingLinkState.Closed && _current.RoomId != assignment.RoomId)
                OnClosed?.Invoke(FishingLinkCloseReason.Superseded);

            TearDownTransport();
            _current = assignment;
            _hasAssignment = true;
            _sameTicketRetries = 0;
            if (resetReissueCount) _reissueCount = 0;
            _waitingRetry = false;
            _pendingVerifyPayload = serializedVerifyRequest ?? Array.Empty<byte>();
            OpenTransport();
        }

        private byte[] _pendingVerifyPayload = Array.Empty<byte>();

        public void SendRoomMessage(string typeName, byte[] payload)
        {
            if (State != FishingLinkState.Verified || _transport == null || !_transport.Connected)
                throw new InvalidOperationException("fishing direct link is not verified");
            _transport.Send(typeName, payload);
        }

        public void MarkVerified()
        {
            if (State == FishingLinkState.Handshaking)
            {
                _sameTicketRetries = 0;
                _reissueCount = 0;
                Transition(FishingLinkState.Verified);
            }
        }

        public void LeaveTable(FishingLinkCloseReason reason = FishingLinkCloseReason.TableLeft)
        {
            TearDownTransport();
            _waitingRetry = false;
            Transition(FishingLinkState.Closed);
            OnClosed?.Invoke(reason);
        }

        public void Tick()
        {
            _transport?.Poll();

            if (_waitingRetry && _clockSec() >= _nextRetryAtSec)
            {
                _waitingRetry = false;
                OpenTransport();
            }
        }

        private void OpenTransport()
        {
            _transport = _transportFactory(_current.Endpoint.Kind);
            _transport.OnConnected += HandleTransportConnected;
            _transport.OnFrame += HandleTransportFrame;
            _transport.OnError += msg => OnError?.Invoke(msg);
            _transport.OnDisconnected += HandleTransportDisconnected;

            Transition(FishingLinkState.Connecting);
            _transport.Connect(_current.Endpoint);
        }

        private void HandleTransportConnected()
        {
            Transition(FishingLinkState.Handshaking);
            _transport.Send(HandshakeRequestType, _pendingVerifyPayload);
        }

        private void HandleTransportFrame(WireFrame frame)
        {
            if (State == FishingLinkState.Handshaking && frame.TypeName == HandshakeResponseType)
            {
                OnRoomFrame?.Invoke(frame);
                return;
            }
            OnRoomFrame?.Invoke(frame);
        }

        private void HandleTransportDisconnected()
        {
            if (State == FishingLinkState.Closed || !_hasAssignment) return;
            TearDownTransport();

            long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool ticketAlive = _current.TicketDeadlineUnixSec == 0 || nowSec < _current.TicketDeadlineUnixSec;

            if (ticketAlive && _sameTicketRetries < MaxSameTicketRetries)
            {
                _nextRetryAtSec = _clockSec() + (1.0 * (1 << _sameTicketRetries));
                _sameTicketRetries++;
                _waitingRetry = true;
                Transition(FishingLinkState.Idle);
                return;
            }

            if (_requestTicketReissue != null && _reissueCount < MaxTicketReissues)
            {
                _reissueCount++;
                Transition(FishingLinkState.Idle);
                _requestTicketReissue(_current);
                return;
            }

            Transition(FishingLinkState.Closed);
            OnClosed?.Invoke(FishingLinkCloseReason.Unreachable);
        }

        private void Transition(FishingLinkState next)
        {
            if (State == next) return;
            State = next;
            OnStateChanged?.Invoke(next);
        }

        private void TearDownTransport()
        {
            if (_transport == null) return;
            try { _transport.Dispose(); } catch { }
            _transport = null;
        }

        public void Dispose()
        {
            TearDownTransport();
            _hasAssignment = false;
            _waitingRetry = false;
        }
    }
}
