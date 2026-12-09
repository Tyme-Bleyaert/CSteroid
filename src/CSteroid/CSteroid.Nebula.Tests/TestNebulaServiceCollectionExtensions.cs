using System;
using System.Linq;
using CSteroid.Nebula.Tests.Profiles;
using Microsoft.Extensions.DependencyInjection;

namespace CSteroid.Nebula
{
    internal static class TestNebulaServiceCollectionExtensions
    {
        internal static IServiceCollection AddTestNebula(
            this IServiceCollection services,
            NebulaFramework framework)
        {
            if (services is null)
            {
                throw new ArgumentNullException(nameof(services));
            }

            var existing = services.LastOrDefault(
                descriptor => descriptor.ServiceType == typeof(INebulaProfile));
            if (existing is not null)
            {
                if (existing.ImplementationInstance is INebulaProfile profile &&
                    profile.Framework == framework)
                {
                    return services;
                }

                throw new InvalidOperationException(
                    "A different Nebula profile is already registered for this application.");
            }

            services.AddSingleton<INebulaProfile>(framework switch
            {
                NebulaFramework.Plain => new PlainNebulaProfile(),
                NebulaFramework.Tailwind => new Tailwind4NebulaProfile(),
                NebulaFramework.Bootstrap => new Bootstrap5NebulaProfile(),
                NebulaFramework.Bulma => new Bulma1NebulaProfile(),
                _ => throw new ArgumentOutOfRangeException(nameof(framework))
            });

            return services;
        }
    }
}
