namespace MoozeBits.Udp.Protocol;

internal readonly record struct PacketHeader(
    byte ChannelId,
    ushort SequenceNumber,
    ushort ProtocolVersion,
    FrameKind FrameKind
)
{
    public const ushort Magic = 0x4D55;
}
