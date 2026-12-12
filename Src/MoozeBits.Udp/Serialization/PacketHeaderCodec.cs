using System.Buffers.Binary;
using MoozeBits.Udp.Protocol;

namespace MoozeBits.Udp.Serialization;

internal class PacketHeaderCodec : IPacketCodec<PacketHeader>
{
    public const int EncodedSize = 8;

    public PacketHeader Decode(ReadOnlySpan<byte> buffer)
    {
        if (buffer.Length < EncodedSize)
            throw new ArgumentException("Packet header requires at least 8 bytes.", nameof(buffer));

        if (BinaryPrimitives.ReadUInt16BigEndian(buffer) != PacketHeader.Magic)
            throw new FormatException("Invalid packet magic.");

        var frameKind = (FrameKind)buffer[4];
        if (frameKind is not (FrameKind.Ack or FrameKind.Data))
            throw new FormatException("Unknown frame kind.");

        return new PacketHeader(
            ChannelId: buffer[5],
            SequenceNumber: BinaryPrimitives.ReadUInt16BigEndian(buffer[6..]),
            ProtocolVersion: BinaryPrimitives.ReadUInt16BigEndian(buffer[2..]),
            FrameKind: frameKind
        );
    }

    public int Encode(PacketHeader packet, Span<byte> buffer)
    {
        if (buffer.Length < EncodedSize)
            throw new ArgumentException("Packet header requires at least 8 bytes.", nameof(buffer));

        if (packet.FrameKind is not (FrameKind.Ack or FrameKind.Data))
            throw new ArgumentException("Unknown frame kind.", nameof(packet));

        BinaryPrimitives.WriteUInt16BigEndian(buffer, PacketHeader.Magic);
        BinaryPrimitives.WriteUInt16BigEndian(buffer[2..], packet.ProtocolVersion);
        buffer[4] = (byte)packet.FrameKind;
        buffer[5] = packet.ChannelId;
        BinaryPrimitives.WriteUInt16BigEndian(buffer[6..], packet.SequenceNumber);

        return EncodedSize;
    }
}
