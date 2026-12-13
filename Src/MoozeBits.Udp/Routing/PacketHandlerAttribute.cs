namespace MoozeBits.Udp.Routing;

[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
public class PacketHandlerAttribute(ushort packetId) : Attribute
{
    public ushort PacketId { get; } = packetId;
    public byte SchemaVersion { get; init; } = 0;
}
