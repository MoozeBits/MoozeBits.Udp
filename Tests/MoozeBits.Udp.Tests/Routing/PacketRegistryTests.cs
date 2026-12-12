using MoozeBits.Udp.Routing;

namespace MoozeBits.Udp.Tests.Routing;

public class PacketRegistryTests
{
    [Fact]
    public void Register_EnablesLookupInBothDirections()
    {
        var registry = new PacketRegistry();
        registry.Register<int>(42, 3);

        Assert.True(registry.TryGetPacketInfo<int>(out var id, out var version));
        Assert.Equal(42, id);
        Assert.Equal(3, version);
        Assert.Equal(typeof(int), registry.GetMessageType(42, 3));
        Assert.True(registry.TryGetMessageType(42, 3, out var type));
        Assert.Equal(typeof(int), type);
    }

    [Fact]
    public void Register_DefaultSchemaVersionIsZero()
    {
        var registry = new PacketRegistry();
        registry.Register<int>(42);

        Assert.Equal(typeof(int), registry.GetMessageType(42));
    }

    [Fact]
    public void Register_RejectsDuplicateTypeWithoutChangingOriginal()
    {
        var registry = new PacketRegistry();
        registry.Register<int>(42, 3);

        var exception = Assert.Throws<InvalidOperationException>(() => registry.Register<int>(99, 4));

        Assert.Contains(typeof(int).ToString(), exception.Message);
        Assert.Equal(typeof(int), registry.GetMessageType(42, 3));
        Assert.False(registry.TryGetMessageType(99, 4, out _));
    }

    [Fact]
    public void Register_ConflictingIdMustNotPartiallyRegisterNewType()
    {
        var registry = new PacketRegistry();
        registry.Register<int>(42, 3);

        var exception = Assert.Throws<InvalidOperationException>(() => registry.Register<string>(42, 3));

        Assert.Contains("42", exception.Message);
        Assert.Contains("3", exception.Message);
        Assert.Contains(typeof(int).ToString(), exception.Message);
        Assert.Equal(typeof(int), registry.GetMessageType(42, 3));
        Assert.False(registry.TryGetPacketInfo<string>(out _, out _));
        registry.Register<string>(99, 3);
        Assert.Equal(typeof(string), registry.GetMessageType(99, 3));
    }

    [Fact]
    public void Register_AllowsSameIdWithDifferentSchemaVersions()
    {
        var registry = new PacketRegistry();
        registry.Register<int>(42, 0);
        registry.Register<string>(42, 1);

        Assert.Equal(typeof(int), registry.GetMessageType(42, 0));
        Assert.Equal(typeof(string), registry.GetMessageType(42, 1));
    }

    [Fact]
    public void TryGet_ReturnsFalseForUnknownContracts()
    {
        var registry = new PacketRegistry();

        Assert.False(registry.TryGetPacketInfo<int>(out _, out _));
        Assert.False(registry.TryGetMessageType(42, 0, out var type));
        Assert.Null(type);
    }

    [Fact]
    public void GetMessageType_ReportsUnknownIdAndVersion()
    {
        var registry = new PacketRegistry();

        var exception = Assert.Throws<KeyNotFoundException>(() => registry.GetMessageType(42, 3));

        Assert.Contains("42", exception.Message);
        Assert.Contains("3", exception.Message);
    }
}
