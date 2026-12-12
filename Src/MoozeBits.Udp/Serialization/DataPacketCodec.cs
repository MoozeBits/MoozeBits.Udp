using MoozeBits.Udp.Protocol;

namespace MoozeBits.Udp.Serialization;

public sealed class DataPacketCodec(
    IPacketCodec<PacketHeader> headerCodec,
    IPacketCodec<DataPacketHeader> dataHeaderCodec
) : IDataPacketCodec
{
    public int HeaderSize => PacketHeaderCodec.EncodedSize + DataPacketHeaderCodec.EncodedSize;

    public int Encode(
        PacketHeader header,
        DataPacketHeader dataHeader,
        ReadOnlySpan<byte> payload,
        Span<byte> destination
    )
    {
        if (header.FrameKind != FrameKind.Data)
            throw new ArgumentException("Expected a Data frame.", nameof(header));

        if (destination.Length < HeaderSize ||
            payload.Length > destination.Length - HeaderSize)
            throw new ArgumentException("Destination is too short for the data packet.", nameof(destination));

        payload.CopyTo(destination[HeaderSize..]);
        headerCodec.Encode(header, destination);
        dataHeaderCodec.Encode(dataHeader, destination[PacketHeaderCodec.EncodedSize..]);

        return HeaderSize + payload.Length;
    }

    public ReadOnlySpan<byte> Decode(
        ReadOnlySpan<byte> datagram,
        out PacketHeader header,
        out DataPacketHeader dataHeader
    )
    {
        if (datagram.Length < HeaderSize)
            throw new ArgumentException("Data packet requires at least 11 bytes.", nameof(datagram));

        var packetHeader = headerCodec.Decode(datagram);
        if (packetHeader.FrameKind != FrameKind.Data)
            throw new FormatException("Expected a Data frame.");

        var packetDataHeader = dataHeaderCodec.Decode(datagram[PacketHeaderCodec.EncodedSize..]);

        header = packetHeader;
        dataHeader = packetDataHeader;
        return datagram[HeaderSize..];
    }
}
