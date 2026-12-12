namespace MoozeBits.Udp.Serialization;

public interface IPacketCodecProvider
{
    IPacketCodec<T> GetCodec<T>();
}
