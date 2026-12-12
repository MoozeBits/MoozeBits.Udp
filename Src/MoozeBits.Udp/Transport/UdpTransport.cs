using System.Net;
using System.Net.Sockets;

namespace MoozeBits.Udp.Transport;

public class UdpTransport : ITransport
{
    private int receiving;
    private readonly Socket socket;
    private readonly EndPoint receiveEndPoint;

    public int MaxDatagramSize { get; }
    public IPEndPoint LocalEndPoint { get; private set; }

    public UdpTransport(
        IPEndPoint localEndPoint,
        int maxDatagramSize = 1200
    )
    {
        ArgumentNullException.ThrowIfNull(localEndPoint);
        if (maxDatagramSize is < 1 or > 65507)
            throw new ArgumentOutOfRangeException(nameof(maxDatagramSize));

        MaxDatagramSize = maxDatagramSize;
        var receiveAddress = localEndPoint.AddressFamily == AddressFamily.InterNetworkV6
            ? IPAddress.IPv6Any
            : IPAddress.Any;

        receiveEndPoint = new IPEndPoint(receiveAddress, 0);

        socket = new Socket(localEndPoint.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            socket.Bind(localEndPoint);
            LocalEndPoint = (IPEndPoint)socket.LocalEndPoint!;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public async ValueTask<ReceivedDatagram> ReceiveAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken = default
    )
    {
        if (buffer.Length < MaxDatagramSize)
            throw new ArgumentException("Receive buffer must fit the maximum datagram size.", nameof(buffer));

        if (Interlocked.CompareExchange(ref receiving, 1, 0) != 0)
            throw new InvalidOperationException("Only one receive operation may be active.");

        try
        {
            var result = await socket.ReceiveMessageFromAsync(
                buffer[..MaxDatagramSize],
                SocketFlags.None,
                receiveEndPoint,
                cancellationToken
            )
            .ConfigureAwait(false);

            if ((result.SocketFlags & SocketFlags.Truncated) != 0)
                throw new SocketException((int)SocketError.MessageSize);

            return new ReceivedDatagram(result.ReceivedBytes, (IPEndPoint)result.RemoteEndPoint);
        }
        finally
        {
            Volatile.Write(ref receiving, 0);
        }
    }

    public async ValueTask SendAsync(
        ReadOnlyMemory<byte> bytes,
        IPEndPoint destination,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(destination);
        if (bytes.Length > MaxDatagramSize)
            throw new ArgumentException("Datagram exceeds the configured size limit.", nameof(bytes));

        var sent = await socket.SendToAsync(
            bytes,
            SocketFlags.None,
            destination,
            cancellationToken
        )
        .ConfigureAwait(false);

        if (sent != bytes.Length)
            throw new IOException("The complete UDP datagram could not be sent.");
    }

    public void Dispose() => socket.Dispose();
}
