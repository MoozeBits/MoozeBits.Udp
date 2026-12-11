namespace Moose.Udp.Transport;

public interface IPacketSender
{
    ValueTask SendAsync<T>(
        T message,
        CancellationToken cancellationToken = default
    );
}
