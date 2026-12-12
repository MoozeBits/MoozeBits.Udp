using System.Buffers;
using Spotflow.Cbor;

namespace MoozeBits.Udp.Serialization;

internal class CborPacketCodec<T> : IPacketCodec<T>
{
    public T Decode(ReadOnlySpan<byte> buffer)
    {
        var rented = ArrayPool<byte>.Shared.Rent(buffer.Length);
        try
        {
            buffer.CopyTo(rented);
            return CborSerializer.Deserialize<T>(rented.AsMemory(0, buffer.Length)) ??
                throw new FormatException("Null packet is not allowed."); ;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    public int Encode(T packet, Span<byte> buffer)
    {
        if (!CborSerializer.TrySerialize(packet, buffer, out int bitesWritten))
            throw new ArgumentException("Buffer is too small for this packet");

        return bitesWritten;
    }
}
