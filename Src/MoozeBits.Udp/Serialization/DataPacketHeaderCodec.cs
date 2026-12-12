using System.Buffers.Binary;
using MoozeBits.Udp.Protocol;

namespace MoozeBits.Udp.Serialization;

internal class DataPacketHeaderCodec : IPacketCodec<DataPacketHeader>
{
    public const int EncodedSize = 3;

    public DataPacketHeader Decode(ReadOnlySpan<byte> buffer)
    {
        if (buffer.Length < EncodedSize)
            throw new ArgumentException("Data header requires at least 3 bytes.", nameof(buffer));

        return new DataPacketHeader(
            SchemaVersion: buffer[0],
            PacketId: BinaryPrimitives.ReadUInt16BigEndian(buffer[1..])
        );
    }

    public int Encode(DataPacketHeader packet, Span<byte> buffer)
    {
        if (buffer.Length < EncodedSize)
            throw new ArgumentException("Data header requires at least 3 bytes.", nameof(buffer));

        buffer[0] = packet.SchemaVersion;
        BinaryPrimitives.WriteUInt16BigEndian(buffer[1..], packet.PacketId);

        return EncodedSize;
    }
}
