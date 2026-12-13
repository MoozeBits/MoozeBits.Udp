namespace MoozeBits.Udp.Dispatching;

public interface IPacketDispatcher
{
    ValueTask DispatchAsync(
        ReadOnlyMemory<byte> payload,
        CancellationToken cancellationToken = default
    );
}
