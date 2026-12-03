using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Collision.Shapes;
using nkast.Aether.Physics2D.Dynamics;
using System;
using System.Linq;
using System.Reflection;
using WreckitLeague.Core.Extensions;
using WreckitLeague.Core.Shared;

namespace WreckitLeague.Core.Physics;

/// <summary>
/// Provides access to the Aether.Physics2D world: body creation, raycasting, simulation 
/// stepping, and conversion between display (pixel) units and simulation units.
/// </summary>
internal class PhysicsService : IDisposable, IGameService
{
    /// <summary>Number of display (pixel) units per one simulation unit.</summary>
    private float _displayUnitsToSimUnitsRatio = 100f;

    /// <summary>
    /// Number of simulation units per one display (pixel) unit; the 
    /// inverse of <see cref="_displayUnitsToSimUnitsRatio"/>.</summary>
    private float _simUnitsToDisplayUnitsRatio = 1 / 100f;

    /// <summary>The underlying physics world that owns all bodies and contact state.</summary>
    private World _world;

    /// <summary>Creates a new service with an empty physics world.</summary>
    public PhysicsService() => _world = CreateWorld();

    /// <summary>
    /// Creates a physics body in the world.
    /// </summary>
    /// <param name="bodyType">The type of body to create.</param>
    /// <returns>The newly created body.</returns>
    public Body CreateBody(BodyType bodyType)
    {
        var body = _world.CreateBody(bodyType: bodyType);
        return body;
    }

    /// <summary>
    /// Creates a physics body at the specified position and rotation.
    /// </summary>
    /// <param name="position">The initial position of the body in simulation units.</param>
    /// <param name="rotation">The initial rotation of the body, in radians.</param>
    /// <param name="bodyType">The type of body to create.</param>
    /// <returns>The newly created body.</returns>
    public Body CreateBody(Vector2 position, float rotation, BodyType bodyType)
    {
        var body = _world.CreateBody(position, rotation, bodyType);
        return body;
    }

    /// <summary>
    /// Creates a static edge body with an edge fixture.
    /// </summary>
    /// <param name="start">The starting point of the edge.</param>
    /// <param name="end">The ending point of the edge.</param>
    /// <returns>The created edge body.</returns>
    public Body CreateEdgeWithFixture(Vector2 start, Vector2 end)
    {
        // Create a static body for the edge.
        var body = _world.CreateEdge(start, end);
        var shape = new EdgeShape(start, end);

        // Add the shape (edge fixture in this case).
        body.CreateFixture(shape);

        return body;
    }

    /// <summary>
    /// Disposes the underlying physics world and releases all of its bodies. This
    /// is essential for proper resource management as we're using dependency injection.
    /// </summary>
    public void Dispose() => DisposeWorld();

    /// <summary>
    /// Gets or sets the gravitational acceleration for the physics world.
    /// </summary>
    public Vector2 Gravity { set => _world.Gravity = value; }

    /// <summary>
    /// Casts a ray from the specified body in its facing direction and returns information 
    /// about the first fixture hit within the given distance.
    /// </summary>
    /// <remarks>
    /// If multiple fixtures are intersected along the ray, only the closest one that matches the
    /// specified filters is returned. The method can be customized to cast from a specific point or 
    /// in a specific direction, and supports filtering by tag and collision category. The originating 
    /// body and the specified fixture (if any) are always ignored during the raycast.
    /// </remarks>
    /// <param name="originBody">The body from which the ray is cast. The ray originates from this body's 
    /// position unless overridden by <paramref name="customOrigin"/>.</param>
    /// <param name="maxDistance">The maximum distance, in world units, that the ray will travel from the origin.</param>
    /// <param name="tagFilter">An optional tag used to filter fixtures. Only fixtures with a matching tag 
    /// are considered for ray intersection. If <see langword="null"/>, no tag filtering is applied.</param>
    /// <param name="categoryMask">An optional collision category mask. Only fixtures whose collision categories 
    /// overlap with this mask are considered. If <see langword="null"/>, all categories are included.</param>
    /// <param name="ignoreFixture">An optional fixture to ignore during the raycast, typically used to exclude 
    /// the originating fixture or body itself.</param>
    /// <param name="customOrigin">An optional world position to use as the ray's starting point. If <see langword="null"/>, the 
    /// body's current position is used.</param>
    /// <param name="customDirection">An optional direction vector for the ray. If <see langword="null"/>, the 
    /// body's current facing direction is used.</param>
    /// <returns>
    /// A <see cref="RayHit"/> structure containing information about the first fixture hit by the 
    /// ray, or <see langword="null"/> if no fixtures are intersected within the specified distance.
    /// </returns>
    public RayHit? RaycastFirstAhead(
        Body originBody,
        float maxDistance,
        object? tagFilter = null,
        Category? categoryMask = null,
        Fixture? ignoreFixture = null,
        Vector2? customOrigin = null,
        Vector2? customDirection = null
    )
    {
        // Start with no hits...
        RayHit? bestHit = null;

        // Create handler for the ray
        float handler(Fixture fixture, Vector2 point, Vector2 normal, float fraction)
        {
            // 1) Ignore self or specific fixture.
            if (fixture == ignoreFixture || fixture.Body == originBody)
                return -1f; // skip this fixture and continue.

            // 2) Optional category filter.
            if (categoryMask.HasValue)
            {
                // Aether uses category flags (bitmask). We check if there is any overlap.
                var fixtureCategory = fixture.CollidesWith & fixture.CollisionCategories;

                // If no collision, then skip and continue.
                if ((fixtureCategory & categoryMask.Value) == 0)
                    return -1f;
            }

            // 3) Optional tag filter.
            if (tagFilter is not null)
            {
                // If the fixture or body tag DOES NOT match the tag
                // we've specified, then we ignore and continue...
                if (!(fixture.Tag == tagFilter || fixture.Body.Tag == tagFilter))
                    return -1f;
            }

            // 4) Record the closest hit (smallest fraction).
            var distance = maxDistance * fraction;

            if (bestHit is null || distance < bestHit.Distance)
            {
                bestHit = new RayHit
                {
                    Fixture = fixture,
                    Point = point,
                    Normal = normal,
                    Distance = distance
                };
            }

            // Returning the fraction tells the engine to "clip" at this hit,
            // effectively stopping at the first intersection on this ray.
            return fraction;
        }

        // Cast ray ;-)
        var start = customOrigin ?? originBody.Position;
        var direction = Vector2.Normalize(customDirection ?? originBody.Rotation.ForwardVector);
        var end = start + direction * maxDistance;

        _world.RayCast(handler, start, end);

        return bestHit;
    }

    /// <summary>
    /// Disposes the current physics world (and all of its bodies) and replaces it with a fresh, empty one.
    /// </summary>
    public void ResetWorld()
    {
        // Dispose old world and all bodies. If we don't do this, we'll leak memory and event handlers.
        DisposeWorld();

        // Create a completely fresh world.
        _world = CreateWorld();
    }

    /// <summary>
    /// Sets the conversion ratio between display (pixel) units and simulation units.
    /// </summary>
    /// <param name="displayUnitsPerSimUnit">The number of display units that make up one simulation unit.</param>
    public void SetDisplayUnitToSimUnitRatio(float displayUnitsPerSimUnit)
    {
        _displayUnitsToSimUnitsRatio = displayUnitsPerSimUnit;
        _simUnitsToDisplayUnitsRatio = 1 / displayUnitsPerSimUnit;
    }

    /// <summary>Advances the physics simulation by the given time step.</summary>
    /// <param name="deltaTime">The elapsed time since the last step, in seconds.</param>
    public void Step(float deltaTime) => _world.Step(deltaTime);

    /// <summary>Converts a scalar distance from simulation units to display (pixel) units.</summary>
    /// <param name="simUnits">The value in simulation units.</param>
    /// <returns>The equivalent value in display units.</returns>
    public float ToDisplayUnits(float simUnits) => simUnits * _displayUnitsToSimUnitsRatio;

    /// <summary>Converts a position from simulation units to display (pixel) units.</summary>
    /// <param name="simUnits">The position in simulation units.</param>
    /// <returns>The equivalent position in display units.</returns>
    public Vector2 ToDisplayUnits(Vector2 simUnits) => simUnits * _displayUnitsToSimUnitsRatio;

    /// <summary>Converts a scalar distance from display (pixel) units to simulation units.</summary>
    /// <param name="displayUnits">The value in display units.</param>
    /// <returns>The equivalent value in simulation units.</returns>
    public float ToSimUnits(int displayUnits) => displayUnits * _simUnitsToDisplayUnitsRatio;

    /// <summary>Converts a scalar distance from display (pixel) units to simulation units.</summary>
    /// <param name="displayUnits">The value in display units.</param>
    /// <returns>The equivalent value in simulation units.</returns>
    public float ToSimUnits(float displayUnits) => displayUnits * _simUnitsToDisplayUnitsRatio;

    /// <summary>Converts a position from display (pixel) units to simulation units.</summary>
    /// <param name="displayUnits">The position in display units.</param>
    /// <returns>The equivalent position in simulation units.</returns>
    public Vector2 ToSimUnits(Vector2 displayUnits) => displayUnits * _simUnitsToDisplayUnitsRatio;

    /// <summary>Creates a new, empty physics world with no gravity.</summary>
    private static World CreateWorld() => new(Vector2.Zero);

    /// <summary>
    /// Removes all bodies from the current world, detaches any contact event handlers, and clears forces
    /// so that no delegates or state are left behind when the world is disposed.
    /// </summary>
    private void DisposeWorld()
    {
        // If the world is null, there's nothing to dispose or clear, so we can simply return.
        if (_world is null)
            return;

        // Now remove all bodies from the world. We use ToArray() to
        // avoid modifying the collection while iterating.
        foreach (var item in _world.BodyList.ToArray())
            _world.Remove(item);

        // Unsubscribe any existing event handlers to prevent memory leaks or unintended behavior.
        UnsubscribeEvent(_world.ContactManager, nameof(ContactManager.BeginContact));
        UnsubscribeEvent(_world.ContactManager, nameof(ContactManager.EndContact));
        UnsubscribeEvent(_world.ContactManager, nameof(ContactManager.PreSolve));
        UnsubscribeEvent(_world.ContactManager, nameof(ContactManager.PostSolve));

        // Clear any remaining event handlers to ensure a clean slate.
        _world.ContactManager.BeginContact = null;
        _world.ContactManager.EndContact = null;
        _world.ContactManager.PreSolve = null;
        _world.ContactManager.PostSolve = null;

        // Clear any forces and reset the world state to ensure it's ready for reuse.
        _world.ClearForces();
        _world.Clear();
    }

    /// <summary>
    /// Removes all handlers attached to a named event on the given object via reflection,
    /// so that no delegates are left behind when the world is disposed.
    /// </summary>
    /// <param name="obj">The object that owns the event.</param>
    /// <param name="eventName">The name of the event to clear.</param>
    private static void UnsubscribeEvent(object obj, string eventName)
    {
        // Get the EventInfo for the named event on the object's type.
        var eventInfo = obj.GetType().GetEvent(eventName);

        // Nothing to unsubscribe if the event doesn't exist.
        if (eventInfo == null)
            return;

        // Get the hidden field where the event keeps its delegate.
        var field = obj.GetType().GetField(eventName, BindingFlags.Instance | BindingFlags.NonPublic);

        // Bail out if the backing field can't be located via reflection.
        if (field == null)
            return;

        // Skip if no delegate is currently attached to the event.
        if (field.GetValue(obj) is not Delegate eventDelegate)
            return;

        // Remove each handler from the event's invocation list.
        foreach (var handler in eventDelegate.GetInvocationList())
        {
            eventInfo.RemoveEventHandler(obj, handler);
        }
    }
}
