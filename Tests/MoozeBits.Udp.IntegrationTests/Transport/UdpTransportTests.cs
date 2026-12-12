using System.Net;
using System.Net.Sockets;
using MoozeBits.Udp.Transport;

namespace MoozeBits.Udp.IntegrationTests.Transport;

public class UdpTransportTests
{
    private const int MaxDatagramSize = 64;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(MaxDatagramSize)]
    public async Task SendAndReceive_PreserveDatagramAndRemoteEndPoint(int length)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var server = CreateServer();
        using var transport = CreateTransport();
        var payload = Enumerable.Range(0, length).Select(value => (byte)value).ToArray();
        var serverBuffer = new byte[MaxDatagramSize + 1];
        var clientBuffer = Enumerable.Repeat((byte)0xCC, MaxDatagramSize + 1).ToArray();

        await transport.SendAsync(payload, (IPEndPoint)server.LocalEndPoint!, timeout.Token);
        var received = await server.ReceiveFromAsync(
            serverBuffer,
            SocketFlags.None,
            new IPEndPoint(IPAddress.Any, 0),
            timeout.Token
        );

        Assert.Equal(payload.Length, received.ReceivedBytes);
        Assert.Equal(payload, serverBuffer[..received.ReceivedBytes]);

        await server.SendToAsync(payload, SocketFlags.None, received.RemoteEndPoint, timeout.Token);
        var reply = await transport.ReceiveAsync(clientBuffer, timeout.Token);

        Assert.Equal(payload.Length, reply.BytesReceived);
        Assert.Equal(server.LocalEndPoint, reply.RemoteEndPoint);
        Assert.Equal(payload, clientBuffer[..reply.BytesReceived]);
        Assert.All(clientBuffer[reply.BytesReceived..], value => Assert.Equal(0xCC, value));
    }

    [Fact]
    public async Task ReceiveAsync_RejectsTruncationAndAcceptsNextDatagram()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var server = CreateServer();
        using var transport = CreateTransport();
        var remoteEndPoint = await DiscoverClient(transport, server, timeout.Token);
        var buffer = new byte[MaxDatagramSize * 2];

        await server.SendToAsync(
            new byte[MaxDatagramSize + 1],
            SocketFlags.None,
            remoteEndPoint,
            timeout.Token
        );
        var exception = await Assert.ThrowsAsync<SocketException>(() =>
            transport.ReceiveAsync(buffer, timeout.Token).AsTask());

        Assert.Equal(SocketError.MessageSize, exception.SocketErrorCode);

        await server.SendToAsync(new byte[] { 42 }, SocketFlags.None, remoteEndPoint, timeout.Token);
        var received = await transport.ReceiveAsync(buffer, timeout.Token);

        Assert.Equal(1, received.BytesReceived);
        Assert.Equal(42, buffer[0]);
    }

    [Fact]
    public async Task ReceiveAsync_RejectsConcurrentReceivesAndRecoversAfterCancellation()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token);
        using var server = CreateServer();
        using var transport = CreateTransport();
        var pending = transport.ReceiveAsync(new byte[MaxDatagramSize], cancellation.Token).AsTask();

        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                transport.ReceiveAsync(new byte[MaxDatagramSize], timeout.Token).AsTask());
        }
        finally
        {
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        }

        var remoteEndPoint = await DiscoverClient(transport, server, timeout.Token);
        await server.SendToAsync(new byte[] { 42 }, SocketFlags.None, remoteEndPoint, timeout.Token);
        var result = await transport.ReceiveAsync(new byte[MaxDatagramSize], timeout.Token);

        Assert.Equal(1, result.BytesReceived);
    }

    [Fact]
    public async Task ReceiveAsync_RejectsShortBuffer()
    {
        using var transport = CreateTransport();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            transport.ReceiveAsync(new byte[MaxDatagramSize - 1]).AsTask());
    }

    [Fact]
    public async Task ReceiveAsync_HonorsAlreadyCancelledToken()
    {
        using var transport = CreateTransport();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            transport.ReceiveAsync(new byte[MaxDatagramSize], cancellation.Token).AsTask());
    }

    [Fact]
    public async Task SendAsync_RejectsOversizedDatagram()
    {
        using var transport = CreateTransport();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            transport.SendAsync(new byte[MaxDatagramSize + 1], new IPEndPoint(IPAddress.Loopback, 12345)).AsTask());
    }

    [Fact]
    public async Task SendAsync_RejectsNullDestination()
    {
        using var transport = CreateTransport();

        await Assert.ThrowsAsync<ArgumentNullException>(() => transport.SendAsync(new byte[] { 1 }, null!).AsTask());
    }

    [Fact]
    public void LocalEndPoint_ReportsActualEphemeralPort()
    {
        using var transport = CreateTransport();

        Assert.Equal(IPAddress.Loopback, transport.LocalEndPoint.Address);
        Assert.InRange(transport.LocalEndPoint.Port, 1, 65535);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(65508)]
    public void Constructor_RejectsInvalidDatagramSize(int size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new UdpTransport(new IPEndPoint(IPAddress.Loopback, 0), size));
    }

    [Fact]
    public void Constructor_RejectsNullEndPoint()
    {
        Assert.Throws<ArgumentNullException>(() => new UdpTransport(null!));
    }

    private static UdpTransport CreateTransport() => new(
        new IPEndPoint(IPAddress.Loopback, 0),
        MaxDatagramSize
    );

    private static Socket CreateServer()
    {
        var server = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            server.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            return server;
        }
        catch
        {
            server.Dispose();
            throw;
        }
    }

    // Discover the bound address through a real datagram, independently of LocalEndPoint.
    private static async Task<EndPoint> DiscoverClient(
        UdpTransport transport,
        Socket server,
        CancellationToken cancellationToken
    )
    {
        await transport.SendAsync(new byte[] { 0 }, (IPEndPoint)server.LocalEndPoint!, cancellationToken);
        var result = await server.ReceiveFromAsync(
            new byte[MaxDatagramSize],
            SocketFlags.None,
            new IPEndPoint(IPAddress.Any, 0),
            cancellationToken
        );
        return result.RemoteEndPoint;
    }
}
