using MoozeBits.Udp.Protocol;
using MoozeBits.Udp.Serialization;

namespace MoozeBits.Udp.Tests.Serialization;

public class DataPacketCodecTests
{
    private readonly IDataPacketCodec codec =
        new DataPacketCodec(new PacketHeaderCodec(), new DataPacketHeaderCodec());

    private readonly PacketHeader header = new(0x12, 0x3456, 0x0102, FrameKind.Data);
    private readonly DataPacketHeader dataHeader = new(3, 0x789A);

    [Fact]
    public void Encode_WritesCompleteDatagramAndPreservesTail()
    {
        var buffer = Enumerable.Repeat((byte)0xCC, 20).ToArray();

        var written = codec.Encode(header, dataHeader, new byte[] { 0xAA, 0xBB }, buffer);

        Assert.Equal(11, codec.HeaderSize);
        Assert.Equal(13, written);
        Assert.Equal(
            new byte[] { 0x4D, 0x55, 1, 2, 1, 0x12, 0x34, 0x56, 3, 0x78, 0x9A, 0xAA, 0xBB },
            buffer[..written]
        );
        Assert.All(buffer[written..], value => Assert.Equal(0xCC, value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(1000)]
    public void RoundTrip_PreservesHeadersAndPayload(int payloadLength)
    {
        var payload = Enumerable.Range(0, payloadLength).Select(value => (byte)value).ToArray();
        var buffer = new byte[codec.HeaderSize + payload.Length];

        var written = codec.Encode(header, dataHeader, payload, buffer);
        var decoded = codec.Decode(buffer, out var decodedHeader, out var decodedDataHeader);

        Assert.Equal(buffer.Length, written);
        Assert.Equal(header, decodedHeader);
        Assert.Equal(dataHeader, decodedDataHeader);
        Assert.Equal(payload, decoded.ToArray());
    }

    [Fact]
    public void Decode_ReturnsPayloadWithoutCopying()
    {
        var buffer = new byte[codec.HeaderSize + 1];
        codec.Encode(header, dataHeader, new byte[] { 42 }, buffer);

        var payload = codec.Decode(buffer, out _, out _);
        buffer[codec.HeaderSize] = 99;

        Assert.Equal(99, payload[0]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Encode_SupportsOverlappingPayload(int offset)
    {
        var buffer = new byte[codec.HeaderSize + 3];
        byte[] expected = [10, 20, 30];
        expected.CopyTo(buffer, offset);

        codec.Encode(header, dataHeader, buffer.AsSpan(offset, expected.Length), buffer);

        Assert.Equal(expected, codec.Decode(buffer, out _, out _).ToArray());
    }

    [Fact]
    public void Encode_RejectsShortDestinationWithoutWriting()
    {
        var buffer = Enumerable.Repeat((byte)0xCC, codec.HeaderSize).ToArray();

        Assert.Throws<ArgumentException>(() => codec.Encode(header, dataHeader, new byte[] { 1 }, buffer));
        Assert.All(buffer, value => Assert.Equal(0xCC, value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(10)]
    public void Decode_RejectsTruncatedHeaders(int length)
    {
        Assert.Throws<ArgumentException>(() => codec.Decode(new byte[length], out _, out _));
    }

    [Theory]
    [InlineData(FrameKind.Ack)]
    [InlineData((FrameKind)255)]
    public void Encode_RejectsNonDataFrames(FrameKind kind)
    {
        Assert.Throws<ArgumentException>(() =>
            codec.Encode(header with { FrameKind = kind }, dataHeader, [], new byte[codec.HeaderSize]));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(255)]
    public void Decode_RejectsNonDataFrames(byte kind)
    {
        var buffer = new byte[codec.HeaderSize];
        codec.Encode(header, dataHeader, [], buffer);
        buffer[4] = kind;

        Assert.Throws<FormatException>(() => codec.Decode(buffer, out _, out _));
    }

    [Fact]
    public void Decode_RejectsInvalidMagic()
    {
        var buffer = new byte[codec.HeaderSize];
        codec.Encode(header, dataHeader, [], buffer);
        buffer[0] = 0;

        Assert.Throws<FormatException>(() => codec.Decode(buffer, out _, out _));
    }
}
