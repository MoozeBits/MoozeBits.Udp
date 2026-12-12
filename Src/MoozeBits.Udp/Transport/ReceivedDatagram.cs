using System.Net;

namespace MoozeBits.Udp.Transport;

public readonly record struct ReceivedDatagram(
    int BytesReceived,
    IPEndPoint RemoteEndPoint
);
