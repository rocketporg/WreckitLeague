using MonoGame.Extended.ECS.Systems;
using nkast.Aether.Physics2D.Dynamics;
using WreckitLeague.Core.Map.Collisions;
using World = MonoGame.Extended.ECS.World;

namespace WreckitLeague.Core.Map.UpperLevel;

/// <summary>
/// Initializes upper-level map collision objects.
/// </summary>
/// <param name="collisionService">The service used to add map collision objects to the physics world.</param>
/// <param name="mapService">The service that provides upper-level collision objects.</param>
internal class UpperLevelMapInitialisationSystem(MapObjectCollisionService collisionService, MapService mapService) : ISystem
{
    /// <inheritdoc />
    public void Dispose() { }

    /// <summary>
    /// Initializes the upper-level collision objects.
    /// </summary>
    /// <param name="world">The world in which the upper-level collision objects are initialized.</param>
    public void Initialize(World world)
    {
        // Add collision objects on the upper level.
        collisionService.AddPhysicsCollisionObjects(
            mapService.UpperLevelCollisionObjects,
            MapObjectCollisionCategory.UpperLevelObjectsCollisionCategory,
            Category.All & ~MapObjectCollisionCategory.GroundLevelObjectsCollisionCategory);
    }
}
