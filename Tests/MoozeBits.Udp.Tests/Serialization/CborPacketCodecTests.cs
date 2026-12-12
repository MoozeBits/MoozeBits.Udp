using MoozeBits.Udp.Serialization;

namespace MoozeBits.Udp.Tests.Serialization;

public class CborPacketCodecTests
{
    [Fact]
    public void RoundTrip_PreservesObjectFields()
    {
        var codec = new CborPacketCodec<SamplePacket>();
        var packet = new SamplePacket { PlayerId = 42, Name = "Игрок 🫎", Values = [1, -2, 3] };
        var buffer = new byte[1024];

        var written = codec.Encode(packet, buffer);
        var decoded = codec.Decode(buffer.AsSpan(0, written));

        Assert.InRange(written, 1, buffer.Length);
        Assert.Equal(packet.PlayerId, decoded.PlayerId);
        Assert.Equal(packet.Name, decoded.Name);
        Assert.Equal(packet.Values, decoded.Values);
    }

    [Fact]
    public void Encode_RejectsInsufficientBuffer()
    {
        var codec = new CborPacketCodec<string>();

        Assert.Throws<ArgumentException>(() => codec.Encode("message", new byte[1]));
    }

    [Fact]
    public void Encode_ReturnsActualLengthAndPreservesTail()
    {
        var codec = new CborPacketCodec<int>();
        var buffer = Enumerable.Repeat((byte)0xCC, 64).ToArray();

        var written = codec.Encode(42, buffer);

        Assert.InRange(written, 1, buffer.Length - 1);
        Assert.Equal(42, codec.Decode(buffer.AsSpan(0, written)));
        Assert.All(buffer[written..], value => Assert.Equal(0xCC, value));
    }

    [Fact]
    public void Decode_RejectsNullMessage()
    {
        var codec = new CborPacketCodec<string>();

        Assert.Throws<FormatException>(() => codec.Decode(new byte[] { 0xF6 }));
    }

    public sealed class SamplePacket
    {
        public uint PlayerId { get; set; }
        public string Name { get; set; } = "";
        public int[] Values { get; set; } = [];
    }
}
