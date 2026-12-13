using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace MoozeBits.Udp.Hosting;

public sealed class MoozeBitsUdpBuilder
{
    private readonly IServiceCollection services;
    private readonly HashSet<Assembly> assemblies = [];

    internal IReadOnlyCollection<Assembly> Assemblies => assemblies;

    internal MoozeBitsUdpBuilder(IServiceCollection services)
    {
        this.services = services;
    }

    public MoozeBitsUdpBuilder IncludeAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        assemblies.Add(assembly);

        return this;
    }

    public MoozeBitsUdpBuilder Configure(Action<MoozeBitsUdpOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        services.Configure(configure);

        return this;
    }
}
