namespace MoozeBits.Udp.Dispatching;

public interface IPacketDispatcher
{
    ValueTask DispatchAsync(
        PacketContext context,
        ReadOnlyMemory<byte> payload,
        CancellationToken cancellationToken = default
    );
}
