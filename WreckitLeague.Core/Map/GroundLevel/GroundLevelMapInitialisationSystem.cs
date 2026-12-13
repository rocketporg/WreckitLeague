using MonoGame.Extended.ECS.Systems;
using nkast.Aether.Physics2D.Dynamics;
using WreckitLeague.Core.Map.Collisions;
using World = MonoGame.Extended.ECS.World;

namespace WreckitLeague.Core.Map.GroundLevel;

/// <summary>
/// Initializes ground-level map collision objects.
/// </summary>
/// <param name="collisionService">The service used to add map collision objects to the physics world.</param>
/// <param name="mapService">The service that provides ground-level collision objects.</param>
internal class GroundLevelMapInitialisationSystem(MapObjectCollisionService collisionService, MapService mapService) : ISystem
{
    /// <inheritdoc />
    public void Dispose() { }

    /// <summary>
    /// Initializes the ground-level collision objects.
    /// </summary>
    /// <param name="world">The world in which the ground-level collision objects are initialized.</param>
    public void Initialize(World world)
    {
        // Add collision objects on the ground level.
        collisionService.AddPhysicsCollisionObjects(
            mapService.GroundLevelCollisionObjects,
            MapObjectCollisionCategory.GroundLevelObjectsCollisionCategory,
            Category.All & ~MapObjectCollisionCategory.UpperLevelObjectsCollisionCategory);
    }
}
