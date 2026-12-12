using MoozeBits.Udp.Protocol;
using MoozeBits.Udp.Serialization;

namespace MoozeBits.Udp.Tests.Serialization;

public class DataPacketHeaderCodecTests
{
    private readonly DataPacketHeaderCodec codec = new();

    [Fact]
    public void Encode_WritesExpectedBytesAndPreservesTail()
    {
        var buffer = Enumerable.Repeat((byte)0xCC, 6).ToArray();

        var written = codec.Encode(new DataPacketHeader(3, 0x789A), buffer);

        Assert.Equal(3, written);
        Assert.Equal(new byte[] { 3, 0x78, 0x9A }, buffer[..written]);
        Assert.All(buffer[written..], value => Assert.Equal(0xCC, value));
    }

    [Fact]
    public void Decode_ReadsKnownBytesAndIgnoresPayload()
    {
        Assert.Equal(
            new DataPacketHeader(3, 0x789A),
            codec.Decode(new byte[] { 3, 0x78, 0x9A, 0xAA })
        );
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(255, 65535)]
    public void RoundTrip_PreservesBoundaryValues(byte schemaVersion, ushort packetId)
    {
        var header = new DataPacketHeader(schemaVersion, packetId);
        var buffer = new byte[DataPacketHeaderCodec.EncodedSize];

        codec.Encode(header, buffer);

        Assert.Equal(header, codec.Decode(buffer));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void ShortBuffer_IsRejected(int length)
    {
        var buffer = new byte[length];

        Assert.Throws<ArgumentException>(() => codec.Encode(new DataPacketHeader(0, 1), buffer));
        Assert.Throws<ArgumentException>(() => codec.Decode(buffer));
    }
}
