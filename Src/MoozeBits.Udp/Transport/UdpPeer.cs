using System.Buffers;
using System.Net;
using MoozeBits.Udp.Protocol;
using MoozeBits.Udp.Routing;
using MoozeBits.Udp.Serialization;

namespace MoozeBits.Udp.Transport;

public sealed class UdpPeer : IPacketSender
{
    private readonly byte channelId;
    private readonly ushort protocolVersion;

    public IPEndPoint RemoteEndPoint { get; init; }

    private readonly ITransport transport;
    private readonly IPacketRegistry registry;
    private readonly IPacketCodecProvider codecProvider;
    private readonly IDataPacketCodec packetCodec;

    public UdpPeer(
        ITransport transport,
        IPacketRegistry registry,
        IPEndPoint remoteEndPoint,
        IPacketCodecProvider codecProvider,
        IDataPacketCodec packetCodec,
        ushort protocolVersion = 1,
        byte channelId = 0
    )
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(remoteEndPoint);
        ArgumentNullException.ThrowIfNull(codecProvider);
        ArgumentNullException.ThrowIfNull(packetCodec);
        if (packetCodec.HeaderSize < 0 || transport.MaxDatagramSize < packetCodec.HeaderSize)
            throw new ArgumentException("Transport datagram limit cannot fit the headers.", nameof(transport));

        RemoteEndPoint = new IPEndPoint(remoteEndPoint.Address, remoteEndPoint.Port);

        this.transport = transport;
        this.registry = registry;
        this.codecProvider = codecProvider;
        this.packetCodec = packetCodec;
        this.protocolVersion = protocolVersion;
        this.channelId = channelId;
    }

    public async ValueTask SendAsync<T>(
        T message,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!registry.TryGetPacketInfo<T>(out var packetId, out var schemaVersion))
            throw new InvalidOperationException($"Packet type '{typeof(T)}' is not registered.");

        var codec = codecProvider.GetCodec<T>();
        var buffer = ArrayPool<byte>.Shared.Rent(transport.MaxDatagramSize);
        try
        {
            var payloadCapacity = transport.MaxDatagramSize - packetCodec.HeaderSize;
            var payloadLength = codec.Encode(
                message,
                buffer.AsSpan(packetCodec.HeaderSize, payloadCapacity)
            );

            if (payloadLength < 0 || payloadLength > payloadCapacity)
                throw new InvalidOperationException("Codec returned an invalid payload length.");

            // Sequence numbers remain unused until channel delivery modes are implemented.
            var header = new PacketHeader(channelId, 0, protocolVersion, FrameKind.Data);
            var dataHeader = new DataPacketHeader(schemaVersion, packetId);
            var written = packetCodec.Encode(
                header,
                dataHeader,
                buffer.AsSpan(packetCodec.HeaderSize, payloadLength),
                buffer.AsSpan(0, transport.MaxDatagramSize)
            );

            await transport.SendAsync(
                buffer.AsMemory(0, written),
                RemoteEndPoint,
                cancellationToken
            )
            .ConfigureAwait(false);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
