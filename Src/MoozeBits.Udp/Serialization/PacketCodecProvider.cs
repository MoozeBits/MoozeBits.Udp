using System.Collections.Concurrent;

namespace MoozeBits.Udp.Serialization;

public sealed class PacketCodecProvider : IPacketCodecProvider
{
    private readonly ConcurrentDictionary<Type, object> codecs = new();

    public void Register<T>(IPacketCodec<T> codec)
    {
        ArgumentNullException.ThrowIfNull(codec);
        if (!codecs.TryAdd(typeof(T), codec))
            throw new InvalidOperationException($"A codec for '{typeof(T)}' is already registered.");
    }

    public IPacketCodec<T> GetCodec<T>()
    {
        if (!codecs.TryGetValue(typeof(T), out var codec))
            throw new InvalidOperationException($"No codec for '{typeof(T)}' is registered.");

        return (IPacketCodec<T>)codec;
    }
}
