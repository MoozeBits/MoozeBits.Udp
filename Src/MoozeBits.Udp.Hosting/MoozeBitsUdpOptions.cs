namespace MoozeBits.Udp.Hosting;

public class MoozeBitsUdpOptions
{
    public int MaxDatagramSize { get; set; } = 1200;
    public ushort ProtocolVersion { get; set; } = 1;
}
