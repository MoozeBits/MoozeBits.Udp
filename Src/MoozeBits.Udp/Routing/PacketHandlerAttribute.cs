namespace MoozeBits.Udp.Routing;

[AttributeUsage(AttributeTargets.Method)]
public class PacketHandlerAttribute(ushort packetId) : Attribute
{
    public ushort PacketId = packetId;
    public byte SchemaVersion = 0;
}
