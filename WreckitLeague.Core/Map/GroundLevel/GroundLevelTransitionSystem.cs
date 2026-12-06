using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using nkast.Aether.Physics2D.Dynamics;
using WreckitLeague.Core.Extensions;
using WreckitLeague.Core.Map.Collisions;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Sprites;

namespace WreckitLeague.Core.Map.GroundLevel;

/// <summary>
/// Moves entities to the ground level when they intersect a ground-level transition trigger.
/// </summary>
/// <remarks>
/// On transition, updates the sprite's ground-level state and configures its fixture to ignore
/// upper-level objects.
/// </remarks>
/// <param name="mapService">Provides the map's ground-level transition triggers.</param>
internal class GroundLevelTransitionSystem(MapService mapService) : EntityProcessingSystem(Aspect.All(
    typeof(SpriteComponent),
    typeof(Transform2)))
{
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;
    private ComponentMapper<SpriteComponent> _spriteMapper = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;

    /// <summary>
    /// Initializes the component mappers used by the system.
    /// </summary>
    /// <param name="mapperService">The service used to obtain the component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
        _spriteMapper = mapperService.GetMapper<SpriteComponent>();
        _transformMapper = mapperService.GetMapper<Transform2>();
    }

    /// <summary>
    /// Processes ground-level transition triggers for an entity.
    /// </summary>
    /// <remarks>
    /// Updates the entity's ground-level state and physics collision categories 
    /// when it intersects a ground-level transition trigger.
    /// </remarks>
    /// <param name="gameTime">The current game time.</param>
    /// <param name="entityId">The identifier of the entity to process.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
        var spriteComponent = _spriteMapper.Get(entityId);
        var transformComponent = _transformMapper.Get(entityId);

        // Check if this entity has hit a trigger.
        foreach (var underTrigger in mapService.TransitionToGroundLevelTriggers)
        {
            // Rough 'collision' check using circle, needs improving.
            var isTransitioningToGroundLevel = underTrigger.IntersectsCircle(
                (int)transformComponent.Position.X,
                (int)transformComponent.Position.Y,
                (int)spriteComponent.Sprite.Origin.X);

            if (isTransitioningToGroundLevel)
            {
                // Flag that this sprite is now on the ground level.
                spriteComponent.IsGroundLevel = true;

                // Also tell the physics engine to now IGNORE objects on the upper
                // level and only bother with objects on the ground level.
                rigidBodyComponent.Body.FixtureList[0].CollisionCategories = MapObjectCollisionCategory.GroundLevelObjectsCollisionCategory;
                rigidBodyComponent.Body.FixtureList[0].CollidesWith = Category.All
                    & ~MapObjectCollisionCategory.UpperLevelObjectsCollisionCategory;

                // We've transitioned, so we don't need to check other
                // triggers, so we can now break out of the loop.
                break;
            }
        }
    }
}
