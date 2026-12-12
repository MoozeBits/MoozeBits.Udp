namespace MoozeBits.Udp.Protocol;

public readonly record struct DataPacketHeader(
    byte SchemaVersion,
    ushort PacketId
);
