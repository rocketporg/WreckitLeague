using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using nkast.Aether.Physics2D.Dynamics;
using WreckitLeague.Core.Extensions;
using WreckitLeague.Core.Map.Collisions;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Sprites;

namespace WreckitLeague.Core.Map.UpperLevel;

/// <summary>
/// Moves entities to the upper level when they intersect an upper-level transition trigger.
/// </summary>
/// <remarks>
/// On transition, updates the sprite's upper-level state and configures its fixture to ignore
/// ground-level objects.
/// </remarks>
/// <param name="mapService">Provides the map's upper-level transition triggers.</param>
internal class UpperLevelTransitionSystem(MapService mapService) : EntityProcessingSystem(Aspect.All(
    typeof(SpriteComponent),
    typeof(Transform2)))
{
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;
    private ComponentMapper<SpriteComponent> _spriteMapper = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;

    /// <summary>
    /// Initializes the component mappers used by the system.
    /// </summary>
    /// <param name="mapperService">The service that provides component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
        _spriteMapper = mapperService.GetMapper<SpriteComponent>();
        _transformMapper = mapperService.GetMapper<Transform2>();
    }

    /// <summary>
    /// Processes an entity's transition from the ground level to the upper level.
    /// </summary>
    /// <remarks>
    /// Updates the entity's ground-level state and physics collision categories 
    /// when it intersects an upper-level transition trigger.
    /// </remarks>
    /// <param name="gameTime">Provides timing information for the current game frame.</param>
    /// <param name="entityId">Identifies the entity to process.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
        var spriteComponent = _spriteMapper.Get(entityId);
        var transformComponent = _transformMapper.Get(entityId);

        // Check if this entity has hit a trigger.
        foreach (var underTrigger in mapService.TransitionToUpperLevelTriggers)
        {
            // Rough 'collision' check using circle, needs improving.
            var isTransitioningToUpperLevel = underTrigger.IntersectsCircle(
                (int)transformComponent.Position.X,
                (int)transformComponent.Position.Y,
                (int)spriteComponent.Sprite.Origin.X);

            if (isTransitioningToUpperLevel)
            {
                // Flag that this sprite is now on the upper level.
                spriteComponent.IsGroundLevel = false;

                // Also tell the physics engine to IGNORE objects on the ground level.
                rigidBodyComponent.Body.FixtureList[0].CollisionCategories = MapObjectCollisionCategory.UpperLevelObjectsCollisionCategory;
                rigidBodyComponent.Body.FixtureList[0].CollidesWith = Category.All
                    & ~MapObjectCollisionCategory.GroundLevelObjectsCollisionCategory;

                // We've transitioned, so we don't need to check other
                // triggers, so we can now break out of the loop.
                break;
            }
        }
    }
}
