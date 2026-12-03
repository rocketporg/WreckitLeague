using MonoGame.Extended.ECS.Systems;
using System.Collections;
using System.Collections.Generic;

namespace WreckitLeague.Core.Entities;

/// <summary>
/// A collection of ECS systems that can be added to a world builder in bulk.
/// </summary>
internal class ECSSystemCollection : IEnumerable<ISystem>
{
    private readonly List<ISystem> _systems = [];

    /// <summary>
    /// Adds a single system to the collection.
    /// </summary>
    /// <param name="system">The system to add.</param>
    public void AddSystem(ISystem system) => _systems.Add(system);

    /// <summary>
    /// Adds multiple systems to the collection.
    /// </summary>
    /// <param name="systems">The systems to add.</param>
    public void AddSystems(params ISystem[] systems)
    {
        foreach (var system in systems) AddSystem(system);
    }

    /// <summary>
    /// Returns an enumerator that iterates through the collection.
    /// </summary>
    /// <returns>An enumerator for the contained systems.</returns>
    public IEnumerator<ISystem> GetEnumerator()
    {
        return ((IEnumerable<ISystem>)_systems).GetEnumerator();
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator()
    {
        return _systems.GetEnumerator();
    }
}
