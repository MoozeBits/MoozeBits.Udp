using System.Buffers.Binary;
using System.Net;
using MoozeBits.Udp.Protocol;
using MoozeBits.Udp.Routing;
using MoozeBits.Udp.Serialization;
using MoozeBits.Udp.Transport;

namespace MoozeBits.Udp.Tests.Transport;

public class UdpPeerTests
{
    private readonly RecordingTransport transport = new();
    private readonly PacketRegistry registry = new();
    private readonly PacketCodecProvider provider = new();
    private readonly IDataPacketCodec packetCodec =
        new DataPacketCodec(new PacketHeaderCodec(), new DataPacketHeaderCodec());
    private readonly IPEndPoint destination = new(IPAddress.Loopback, 12345);

    [Fact]
    public async Task SendAsync_WritesHeadersAndUsesRegisteredCodec()
    {
        registry.Register<int>(0x1234, 3);
        provider.Register(new Int32Codec());
        var peer = CreatePeer();
        using var cancellation = new CancellationTokenSource();

        await peer.SendAsync(0x01020304, cancellation.Token);

        Assert.Equal(1, transport.SendCount);
        Assert.Equal(destination, transport.Destination);
        Assert.Equal(cancellation.Token, transport.CancellationToken);
        Assert.Equal(
            new byte[] { 0x4D, 0x55, 0, 7, 1, 2, 0, 0, 3, 0x12, 0x34, 1, 2, 3, 4 },
            transport.Datagram
        );
    }

    [Fact]
    public async Task SendAsync_UsesInjectedFramingCodecAndItsHeaderSize()
    {
        registry.Register<int>(42, 3);
        var payloadCodec = new Int32Codec();
        provider.Register(payloadCodec);
        var framingCodec = new RecordingFramingCodec(5);
        transport.MaxDatagramSize = 9;
        var peer = CreatePeer(framingCodec);

        await peer.SendAsync(42);

        Assert.Equal(4, payloadCodec.BufferLength);
        Assert.Equal(new PacketHeader(2, 0, 7, FrameKind.Data), framingCodec.Header);
        Assert.Equal(new DataPacketHeader(3, 42), framingCodec.DataHeader);
        Assert.Equal(9, framingCodec.BufferLength);
        Assert.Equal(new byte[] { 0xAA, 0xAA, 0xAA, 0xAA, 0xAA, 0, 0, 0, 42 }, transport.Datagram);
    }

    [Fact]
    public async Task SendAsync_DoesNotExposeExtraArrayPoolCapacity()
    {
        registry.Register<int>(42);
        var codec = new Int32Codec();
        provider.Register(codec);
        transport.MaxDatagramSize = packetCodec.HeaderSize + 4;

        await CreatePeer().SendAsync(42);

        Assert.Equal(4, codec.BufferLength);
        Assert.Equal(transport.MaxDatagramSize, transport.Datagram.Length);
    }

    [Fact]
    public async Task SendAsync_RejectsUnregisteredMessageBeforeSending()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => CreatePeer().SendAsync(42).AsTask());

        Assert.Equal(0, transport.SendCount);
    }

    [Fact]
    public async Task SendAsync_RejectsMissingCodecBeforeSending()
    {
        registry.Register<int>(42);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreatePeer().SendAsync(42).AsTask());

        Assert.Equal(0, transport.SendCount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1200)]
    public async Task SendAsync_RejectsInvalidPayloadLength(int length)
    {
        registry.Register<int>(42);
        provider.Register(new InvalidLengthCodec(length));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreatePeer().SendAsync(42).AsTask());

        Assert.Equal(0, transport.SendCount);
    }

    [Fact]
    public async Task SendAsync_PropagatesCodecFailure()
    {
        registry.Register<int>(42);
        provider.Register(new Int32Codec());
        transport.MaxDatagramSize = packetCodec.HeaderSize + 3;

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => CreatePeer().SendAsync(42).AsTask());

        Assert.Equal(0, transport.SendCount);
    }

    [Fact]
    public async Task SendAsync_PropagatesTransportFailureAndCanBeRetried()
    {
        registry.Register<int>(42);
        provider.Register(new Int32Codec());
        var expected = new IOException("send failed");
        transport.SendException = expected;
        var peer = CreatePeer();

        var actual = await Assert.ThrowsAsync<IOException>(() => peer.SendAsync(42).AsTask());
        Assert.Same(expected, actual);

        transport.SendException = null;
        await peer.SendAsync(43);

        Assert.Equal(2, transport.SendCount);
        Assert.Equal(43, BinaryPrimitives.ReadInt32BigEndian(transport.Datagram.AsSpan(packetCodec.HeaderSize)));
    }

    [Fact]
    public async Task SendAsync_AlreadyCancelledTokenStopsBeforeCodecLookup()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            CreatePeer().SendAsync(42, cancellation.Token).AsTask());

        Assert.Equal(0, transport.SendCount);
    }

    [Fact]
    public void Constructor_CopiesProvidedRemoteEndPoint()
    {
        var peer = CreatePeer();
        destination.Port = 54321;

        Assert.Equal(12345, peer.RemoteEndPoint.Port);
        Assert.NotSame(destination, peer.RemoteEndPoint);
    }

    [Fact]
    public void Constructor_RejectsTransportTooSmallForHeaders()
    {
        transport.MaxDatagramSize = packetCodec.HeaderSize - 1;

        Assert.Throws<ArgumentException>(() => CreatePeer());
    }

    [Fact]
    public void Constructor_RejectsNegativeHeaderSize()
    {
        Assert.Throws<ArgumentException>(() => CreatePeer(new RecordingFramingCodec(-1)));
    }

    [Fact]
    public void Constructor_RejectsNullDependencies()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new UdpPeer(null!, registry, destination, provider, packetCodec));
        Assert.Throws<ArgumentNullException>(() =>
            new UdpPeer(transport, null!, destination, provider, packetCodec));
        Assert.Throws<ArgumentNullException>(() =>
            new UdpPeer(transport, registry, null!, provider, packetCodec));
        Assert.Throws<ArgumentNullException>(() =>
            new UdpPeer(transport, registry, destination, null!, packetCodec));
        Assert.Throws<ArgumentNullException>(() =>
            new UdpPeer(transport, registry, destination, provider, null!));
    }

    private UdpPeer CreatePeer(IDataPacketCodec? framingCodec = null) => new(
        transport,
        registry,
        destination,
        provider,
        framingCodec ?? packetCodec,
        protocolVersion: 7,
        channelId: 2
    );

    private sealed class RecordingTransport : ITransport
    {
        public IPEndPoint LocalEndPoint { get; } = new(IPAddress.Loopback, 12346);
        public int MaxDatagramSize { get; set; } = 1200;
        public int SendCount { get; private set; }
        public byte[] Datagram { get; private set; } = [];
        public IPEndPoint? Destination { get; private set; }
        public CancellationToken CancellationToken { get; private set; }
        public Exception? SendException { get; set; }

        public ValueTask SendAsync(
            ReadOnlyMemory<byte> bytes,
            IPEndPoint destination,
            CancellationToken cancellationToken = default
        )
        {
            SendCount++;
            if (SendException is not null)
                return ValueTask.FromException(SendException);

            Datagram = bytes.ToArray();
            Destination = destination;
            CancellationToken = cancellationToken;
            return ValueTask.CompletedTask;
        }

        public ValueTask<ReceivedDatagram> ReceiveAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public void Dispose() { }
    }

    private sealed class Int32Codec : IPacketCodec<int>
    {
        public int BufferLength { get; private set; }

        public int Encode(int packet, Span<byte> buffer)
        {
            BufferLength = buffer.Length;
            BinaryPrimitives.WriteInt32BigEndian(buffer, packet);
            return sizeof(int);
        }

        public int Decode(ReadOnlySpan<byte> buffer) => BinaryPrimitives.ReadInt32BigEndian(buffer);
    }

    private sealed class InvalidLengthCodec(int length) : IPacketCodec<int>
    {
        public int Encode(int packet, Span<byte> buffer) => length;
        public int Decode(ReadOnlySpan<byte> buffer) => throw new NotSupportedException();
    }

    private sealed class RecordingFramingCodec(int headerSize) : IDataPacketCodec
    {
        public int HeaderSize => headerSize;
        public PacketHeader Header { get; private set; }
        public DataPacketHeader DataHeader { get; private set; }
        public int BufferLength { get; private set; }

        public int Encode(
            PacketHeader header,
            DataPacketHeader dataHeader,
            ReadOnlySpan<byte> payload,
            Span<byte> destination
        )
        {
            Header = header;
            DataHeader = dataHeader;
            BufferLength = destination.Length;
            payload.CopyTo(destination[HeaderSize..]);
            destination[..HeaderSize].Fill(0xAA);
            return HeaderSize + payload.Length;
        }

        public ReadOnlySpan<byte> Decode(
            ReadOnlySpan<byte> datagram,
            out PacketHeader header,
            out DataPacketHeader dataHeader
        ) => throw new NotSupportedException();
    }
}
