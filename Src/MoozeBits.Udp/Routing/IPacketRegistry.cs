namespace MoozeBits.Udp.Routing;

public interface IPacketRegistry
{
    void Register<T>(ushort packetId, byte schemaVersion = 0);

    bool TryGetPacketInfo<T>(out ushort packetId, out byte schemaVersion);

    Type GetMessageType(ushort packetId, byte schemaVersion = 0);

    bool TryGetMessageType(ushort packetId, byte schemaVersion, out Type? messageType);
}
