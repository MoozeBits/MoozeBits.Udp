using MoozeBits.Udp.Protocol;

namespace MoozeBits.Udp.Routing;

public class PacketRegistry : IPacketRegistry
{
    private readonly Dictionary<Type, DataPacketHeader> headers = [];
    private readonly Dictionary<DataPacketHeader, Type> messages = [];

    public void Register<T>(ushort packetId, byte schemaVersion = 0)
    {
        var messageType = typeof(T);
        var header = new DataPacketHeader(schemaVersion, packetId);

        if (headers.TryGetValue(messageType, out var existingHeader))
            throw new InvalidOperationException(
                $"Packet type '{messageType}' is already registered with ID " +
                $"{existingHeader.PacketId} and schema version {existingHeader.SchemaVersion}."
            );

        if (messages.TryGetValue(header, out var existingType))
            throw new InvalidOperationException(
                $"Packet ID {packetId} with schema version {schemaVersion} " +
                $"is already registered for type '{existingType}'."
            );

        headers.Add(messageType, header);
        messages.Add(header, messageType);
    }

    internal bool TryGetHeader<T>(out DataPacketHeader header)
        => headers.TryGetValue(typeof(T), out header);

    internal DataPacketHeader GetHeader<T>()
    {
        if (!headers.TryGetValue(typeof(T), out var header))
            throw new KeyNotFoundException(
                $"Packet type '{typeof(T)}' is not registered. Register it before requesting its header."
            );

        return header;
    }

    public bool TryGetPacketInfo<T>(out ushort packetId, out byte schemaVersion)
    {
        var found = headers.TryGetValue(typeof(T), out var header);
        packetId = header.PacketId;
        schemaVersion = header.SchemaVersion;
        return found;
    }

    public Type GetMessageType(ushort packetId, byte schemaVersion = 0)
    {
        if (!messages.TryGetValue(new DataPacketHeader(schemaVersion, packetId), out var messageType))
            throw new KeyNotFoundException(
                $"No packet type is registered for ID {packetId} with schema version {schemaVersion}."
            );

        return messageType;
    }

    public bool TryGetMessageType(ushort packetId, byte schemaVersion, out Type? messageType)
        => messages.TryGetValue(
            new DataPacketHeader(schemaVersion, packetId),
            out messageType
        );
}
