namespace MoozeBits.Udp.Routing;

[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
public partial class PacketHandlerAttribute : Attribute
{
    public ushort PacketId { get; private set; }
    public byte SchemaVersion { get; init; } = 0;

    public PacketHandlerAttribute(ushort packetId)
    {
        PacketId = packetId;
    }

    public PacketHandlerAttribute(object packetId)
    {
        ArgumentNullException.ThrowIfNull(packetId);
        PacketId = Convert.ToUInt16(packetId);
    }
}
