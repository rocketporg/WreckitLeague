using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using WreckitLeague.Core.Extensions;
using WreckitLeague.Core.Sprites;
using WreckitLeague.Core.Vehicles.Steering;

namespace WreckitLeague.Core.Vehicles.TyreMarks;

/// <summary>
/// Updates tyre mark positions and trigger states for entities.
/// </summary>
internal class TyreMarksUpdateSystem() : EntityProcessingSystem(Aspect.All(
    typeof(DriftComponent),
    typeof(Transform2),
    typeof(TyreMarksComponent)))
{
    private ComponentMapper<DriftComponent> _driftMapper = default!;
    private ComponentMapper<SpriteComponent> _spriteMapper = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;
    private ComponentMapper<TyreMarksComponent> _tyreMarksMapper = default!;

    /// <summary>
    /// Initializes component mappers used to update tyre marks.
    /// </summary>
    /// <param name="mapperService">The service used to obtain component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _driftMapper = mapperService.GetMapper<DriftComponent>();
        _spriteMapper = mapperService.GetMapper<SpriteComponent>();
        _transformMapper = mapperService.GetMapper<Transform2>();
        _tyreMarksMapper = mapperService.GetMapper<TyreMarksComponent>();
    }

    /// <summary>
    /// Updates the left and right tyre skid marks for the specified entity. TODO: turn off 
    /// skid marks when the vehicle is not on the ground.
    /// </summary>
    /// <param name="gameTime">The elapsed game time.</param>
    /// <param name="entityId">The identifier of the entity whose tyre marks are updated.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        var driftComponent = _driftMapper.Get(entityId);
        var spriteComponent = _spriteMapper.Get(entityId);
        var transformComponent = _transformMapper.Get(entityId);
        var skidMarkComponent = _tyreMarksMapper.Get(entityId);

        // Trigger the skid marks if the vehicle is skidding.
        if (driftComponent.IsSkidding)
        {
            skidMarkComponent.LeftTyre.Trigger();
            skidMarkComponent.RightTyre.Trigger();
        }

        var forwardVector = transformComponent.Rotation.ForwardVector;
        var rightVector = transformComponent.Rotation.RightVector;

        // Offset the left side skid mark position to be at the left side.
        var leftWheelOffset = (forwardVector * (-spriteComponent.Sprite.Origin.Y))
            + rightVector * -(2 + skidMarkComponent.TyreScale);

        skidMarkComponent.LeftTyre.Position = transformComponent.Position + leftWheelOffset;
        skidMarkComponent.LeftTyre.Update(gameTime);

        // Offset the right side skid mark position to be at the right side.
        var rightWheelOffset = (forwardVector * (-spriteComponent.Sprite.Origin.Y))
            + rightVector * (2 + skidMarkComponent.TyreScale);

        skidMarkComponent.RightTyre.Position = transformComponent.Position + rightWheelOffset;
        skidMarkComponent.RightTyre.Update(gameTime);
    }
}
