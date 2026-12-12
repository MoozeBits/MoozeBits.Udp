using System.Net;

namespace MoozeBits.Udp.Transport;

public sealed class UdpEndpoint : IAsyncDisposable
{
    public IPEndPoint LocalEndPoint => throw new NotImplementedException();

    public UdpEndpoint()
    {
        throw new NotImplementedException();
    }

    public UdpPeer GetPeer(IPEndPoint remoteEndPoint)
        => throw new NotImplementedException();

    public Task RunAsync(CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public ValueTask DisposeAsync()
        => throw new NotImplementedException();
}
