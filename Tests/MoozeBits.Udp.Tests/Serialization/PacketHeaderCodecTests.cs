using MoozeBits.Udp.Protocol;
using MoozeBits.Udp.Serialization;

namespace MoozeBits.Udp.Tests.Serialization;

public class PacketHeaderCodecTests
{
    private readonly PacketHeaderCodec codec = new();

    [Theory]
    [InlineData(FrameKind.Data, 1)]
    [InlineData(FrameKind.Ack, 0)]
    public void Encode_WritesExpectedBigEndianBytes(FrameKind kind, byte kindByte)
    {
        var header = new PacketHeader(0x12, 0x3456, 0x0102, kind);
        var buffer = Enumerable.Repeat((byte)0xCC, 12).ToArray();

        var written = codec.Encode(header, buffer);

        Assert.Equal(8, written);
        Assert.Equal(
            new byte[] { 0x4D, 0x55, 1, 2, kindByte, 0x12, 0x34, 0x56 },
            buffer[..written]
        );
        Assert.All(buffer[written..], value => Assert.Equal(0xCC, value));
    }

    [Fact]
    public void Decode_ReadsKnownBytesAndIgnoresPayload()
    {
        byte[] buffer = [0x4D, 0x55, 1, 2, 1, 0x12, 0x34, 0x56, 0xAA];

        var header = codec.Decode(buffer);

        Assert.Equal(new PacketHeader(0x12, 0x3456, 0x0102, FrameKind.Data), header);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(65535)]
    public void RoundTrip_PreservesBoundaryValues(ushort value)
    {
        var header = new PacketHeader(byte.MaxValue, value, value, FrameKind.Data);
        var buffer = new byte[PacketHeaderCodec.EncodedSize];

        codec.Encode(header, buffer);

        Assert.Equal(header, codec.Decode(buffer));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void ShortBuffer_IsRejected(int length)
    {
        var buffer = new byte[length];
        var header = new PacketHeader(0, 0, 1, FrameKind.Data);

        Assert.Throws<ArgumentException>(() => codec.Encode(header, buffer));
        Assert.Throws<ArgumentException>(() => codec.Decode(buffer));
    }

    [Fact]
    public void Decode_RejectsInvalidMagic()
    {
        byte[] buffer = [0x55, 0x4D, 0, 1, 1, 0, 0, 0];

        Assert.Throws<FormatException>(() => codec.Decode(buffer));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(255)]
    public void UnknownFrameKind_IsRejected(byte value)
    {
        byte[] buffer = [0x4D, 0x55, 0, 1, value, 0, 0, 0];
        var header = new PacketHeader(0, 0, 1, (FrameKind)value);

        Assert.Throws<FormatException>(() => codec.Decode(buffer));
        Assert.Throws<ArgumentException>(() => codec.Encode(header, buffer));
    }
}
