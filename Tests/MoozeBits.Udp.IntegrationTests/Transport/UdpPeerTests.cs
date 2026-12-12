using System.Net;
using System.Net.Sockets;
using MoozeBits.Udp.Protocol;
using MoozeBits.Udp.Routing;
using MoozeBits.Udp.Serialization;
using MoozeBits.Udp.Transport;

namespace MoozeBits.Udp.IntegrationTests.Transport;

public class UdpPeerTests
{
    [Fact]
    public async Task SendAsync_DeliversTypedCborPacketOverLoopback()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var server = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        server.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        using var transport = new UdpTransport(new IPEndPoint(IPAddress.Loopback, 0));
        var registry = new PacketRegistry();
        registry.Register<string>(42, 3);
        var provider = new PacketCodecProvider();
        var payloadCodec = new CborPacketCodec<string>();
        provider.Register(payloadCodec);
        var packetCodec = new DataPacketCodec(new PacketHeaderCodec(), new DataPacketHeaderCodec());
        var peer = new UdpPeer(
            transport,
            registry,
            (IPEndPoint)server.LocalEndPoint!,
            provider,
            packetCodec,
            protocolVersion: 7,
            channelId: 2
        );

        await peer.SendAsync("Игрок переместился", timeout.Token);
        var buffer = new byte[transport.MaxDatagramSize];
        var received = await server.ReceiveFromAsync(
            buffer,
            SocketFlags.None,
            new IPEndPoint(IPAddress.Any, 0),
            timeout.Token
        );
        var payload = packetCodec.Decode(
            buffer.AsSpan(0, received.ReceivedBytes),
            out var header,
            out var dataHeader
        );

        Assert.Equal(new PacketHeader(2, 0, 7, FrameKind.Data), header);
        Assert.Equal(new DataPacketHeader(3, 42), dataHeader);
        Assert.Equal("Игрок переместился", payloadCodec.Decode(payload));
    }
}
