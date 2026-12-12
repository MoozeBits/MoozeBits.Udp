using System.Net;

namespace MoozeBits.Udp.Transport;

public interface ITransport : IDisposable
{
    IPEndPoint LocalEndPoint { get; }
    int MaxDatagramSize { get; }

    ValueTask SendAsync(
        ReadOnlyMemory<byte> bytes,
        IPEndPoint destination,
        CancellationToken cancellationToken = default
    );

    ValueTask<ReceivedDatagram> ReceiveAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken = default
    );
}
