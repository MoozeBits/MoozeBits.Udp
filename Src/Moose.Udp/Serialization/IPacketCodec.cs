namespace Moose.Udp.Serialization;

public interface IPacketCodec<T>
{
    public int Encode(T packet, Span<byte> buffer);
    public T Decode(ReadOnlySpan<byte> buffer);
}
