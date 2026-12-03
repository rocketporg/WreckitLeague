using MonoGame.Extended.ECS;

namespace WreckitLeague.Core.Entities;

/// <summary>
/// Provides extension methods for adding ECS system collections to a world builder.
/// </summary>
internal static class ECSWorldBuilderExtensions
{
    /// <summary>
    /// Adds each system in the specified collection to the world builder.
    /// </summary>
    /// <param name="worldBuilder">The world builder to which the systems are added.</param>
    /// <param name="systemCollection">The collection of systems to add.</param>
    /// <returns>The world builder, with the systems added.</returns>
    public static WorldBuilder AddSystemCollection(this WorldBuilder worldBuilder, ECSSystemCollection systemCollection)
    {
        foreach (var system in systemCollection)
            worldBuilder.AddSystem(system);

        return worldBuilder;
    }
}
