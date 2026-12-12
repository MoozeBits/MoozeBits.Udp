using MoozeBits.Udp.Serialization;

namespace MoozeBits.Udp.Tests.Serialization;

public class PacketCodecProviderTests
{
    [Fact]
    public void GetCodec_ReturnsExplicitlyRegisteredInstance()
    {
        var provider = new PacketCodecProvider();
        var codec = new CborPacketCodec<int>();
        provider.Register(codec);

        Assert.Same(codec, provider.GetCodec<int>());
    }

    [Fact]
    public void Register_RejectsDuplicateWithoutReplacingCodec()
    {
        var provider = new PacketCodecProvider();
        var original = new CborPacketCodec<int>();
        provider.Register(original);

        Assert.Throws<InvalidOperationException>(() => provider.Register(new CborPacketCodec<int>()));
        Assert.Same(original, provider.GetCodec<int>());
    }

    [Fact]
    public void Register_RejectsNullCodec()
    {
        Assert.Throws<ArgumentNullException>(() => new PacketCodecProvider().Register<int>(null!));
    }

    [Fact]
    public void GetCodec_RejectsUnregisteredType()
    {
        Assert.Throws<InvalidOperationException>(() => new PacketCodecProvider().GetCodec<int>());
    }

    [Fact]
    public void GetCodec_KeepsDifferentTypesSeparate()
    {
        var provider = new PacketCodecProvider();
        var numberCodec = new CborPacketCodec<int>();
        var textCodec = new CborPacketCodec<string>();
        provider.Register(numberCodec);
        provider.Register(textCodec);

        Assert.Same(numberCodec, provider.GetCodec<int>());
        Assert.Same(textCodec, provider.GetCodec<string>());
    }
}
