using Microsoft.Extensions.DependencyInjection;

namespace MoozeBits.Udp.Hosting;

public static class MoozeBitsExtension
{
    public static IServiceCollection AddMoozeBitsUdp(
        this IServiceCollection services,
        Action<MoozeBitsUdpBuilder>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(services);

        services
            .AddOptions<MoozeBitsUdpOptions>()
            .Validate(
                static options => options.MaxDatagramSize is > 0 and <= 65507,
                $"{nameof(MoozeBitsUdpOptions.MaxDatagramSize)} must be between 1 and 65507."
            )
            .ValidateOnStart();

        var builder = new MoozeBitsUdpBuilder(services);
        configure?.Invoke(builder);

        services.AddPacketReceivers(builder.Assemblies.ToArray());

        return services;
    }
}
