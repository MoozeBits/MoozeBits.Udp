using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MoozeBits.Udp.Routing;

namespace MoozeBits.Udp.Hosting;

public static class ReceiverRegistrationExtensions
{
    public static IServiceCollection AddPacketReceivers(
        this IServiceCollection services,
        params Assembly[] assemblies
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);

        foreach (var assembly in assemblies.Distinct())
        {
            ArgumentNullException.ThrowIfNull(assembly);

            foreach (var type in assembly.GetTypes())
            {
                if (!type.IsClass || type.IsAbstract || type.ContainsGenericParameters)
                    continue;

                var hasHandlers = type
                    .GetMethods(
                        BindingFlags.Public |
                        BindingFlags.Instance |
                        BindingFlags.DeclaredOnly
                    )
                    .Any(static method =>
                        method.IsDefined(
                            typeof(PacketHandlerAttribute),
                            inherit: false
                        )
                    );

                if (hasHandlers)
                    services.TryAddScoped(type);
            }
        }

        return services;
    }
}
