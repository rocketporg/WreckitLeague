using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using WreckitLeague.Core.Sprites;

namespace WreckitLeague.Core.Vehicles.Jumping;

/// <summary>
/// Updates jumping entities by applying gravity and visual scaling.
/// </summary>
/// <remarks>
/// Lowers each entity's height over time, resets landed entities to ground level, and adjusts their
/// scale and sprite shadow position.
/// </remarks>
internal class JumpSystem() : EntityUpdateSystem(Aspect.All(
    typeof(JumpComponent),
    typeof(SpriteShadowComponent),
    typeof(Transform2)))
{
    private const float JumpGravityStrength = 1.6f;
    private const float ShadowPixelOffset = 30f;

    private ComponentMapper<JumpComponent> _jumpMapper = default!;
    private ComponentMapper<SpriteShadowComponent> _spriteShadowMapper = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;

    /// <summary>
    /// Initializes component mappers for jumping, sprite shadows, and transforms.
    /// </summary>
    /// <param name="mapperService">The component mapper service used to obtain component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        // Get component mappers
        _jumpMapper = mapperService.GetMapper<JumpComponent>();
        _spriteShadowMapper = mapperService.GetMapper<SpriteShadowComponent>();
        _transformMapper = mapperService.GetMapper<Transform2>();
    }

    /// <summary>
    /// Updates jumping entities by applying gravity and adjusting their scale and shadow offset.
    /// </summary>
    /// <param name="gameTime">The game time used to calculate the elapsed time.</param>
    public override void Update(GameTime gameTime)
    {
        var deltaTime = gameTime.GetElapsedSeconds();

        foreach (var entityId in ActiveEntities)
        {
            // Get components.
            var jumpComponent = _jumpMapper.Get(entityId);
            var spriteShadowComponent = _spriteShadowMapper.Get(entityId);
            var transformComponent = _transformMapper.Get(entityId);

            // If the entity is currently jumping...
            if (jumpComponent.HeightOffTheGround > 0)
            {
                // We gradually bring them back down to earth. Probably should use a more
                // realistic gravity model, but this is good enough for now.
                jumpComponent.HeightOffTheGround -= JumpGravityStrength * deltaTime;

                // Reset to 0 if we've landed...
                if (jumpComponent.HeightOffTheGround < 0)
                    jumpComponent.HeightOffTheGround = 0;

                // Scale the entity during the jump and set the shadow offset. This gives
                // the impression of the vehicle getting bigger as it jumps higher, and the
                // shadow further away from the vehicle as it gets higher.
                transformComponent.Scale = new Vector2(1 + jumpComponent.HeightOffTheGround);
                spriteShadowComponent.Offset = new Vector2(jumpComponent.HeightOffTheGround, jumpComponent.HeightOffTheGround) * ShadowPixelOffset;
            }
        }
    }
}