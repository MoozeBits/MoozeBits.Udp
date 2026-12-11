namespace Moose.Udp.Protocol;

internal readonly record struct DataPacketHeader(
    byte SchemaVersion,
    ushort PacketId
);
