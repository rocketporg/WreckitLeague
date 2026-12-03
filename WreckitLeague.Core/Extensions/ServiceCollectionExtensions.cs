using Microsoft.Extensions.DependencyInjection;
using MonoGame.Extended.ECS.Systems;
using MonoGame.Extended.Screens;
using System.Linq;
using System.Reflection;
using WreckitLeague.Core.Shared;

namespace WreckitLeague.Core.Extensions;

/// <summary>
/// Extension methods for <see cref="IServiceCollection"/> that support auto-registration of game types.
/// Used by <c><see cref="GameMain.ConfigureServices()"/></c> to pick up new implementations of marker interfaces
/// (e.g., <c><see cref="ISystem"/></c>, <c><see cref="Screen"/></c>, <c><see cref="IGameService"/></c>) without 
/// manual registrations.
/// </summary>
internal static class ServiceCollectionExtensions
{
    /// <summary>
    /// Scans the given assembly for all concrete classes that implement or derive from <typeparamref name="TBase"/>
    /// and registers each one as its own type (self-registration) with the specified lifetime.
    /// </summary>
    /// <typeparam name="TBase">The base interface or class to discover implementations of.</typeparam>
    /// <param name="services">The service collection to register the discovered types into.</param>
    /// <param name="lifetime">The service lifetime applied to each registered type.</param>
    /// <param name="assembly">The assembly to scan for candidate types.</param>
    /// <returns>The same <see cref="IServiceCollection"/> with the new registrations, for chaining.</returns>
    public static IServiceCollection AddAllImplementationsAsSelf<TBase>(this IServiceCollection services, ServiceLifetime lifetime, Assembly assembly)
    {
        var baseType = typeof(TBase);

        // Find all concrete (non-abstract) classes assignable to TBase in the assembly.
        var types = assembly
            .GetTypes()
            .Where(t => baseType.IsAssignableFrom(t) && t.IsClass && !t.IsAbstract);

        foreach (var type in types)
        {
            // Self-registration: each implementation is registered under its own concrete type,
            // so consumers can depend on the exact type while DI resolves it automatically.
            var descriptor = new ServiceDescriptor(type, type, lifetime);
            services.Add(descriptor);
        }

        return services;
    }
}
