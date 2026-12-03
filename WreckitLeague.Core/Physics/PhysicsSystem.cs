using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using WreckitLeague.Core.Entities;

namespace WreckitLeague.Core.Physics;

/// <summary>
/// ECS update system that steps the physics simulation each frame and syncs the resulting
/// rigid body positions and rotations back onto entity transforms.
/// </summary>
internal class PhysicsSystem(PhysicsService physicsService) : EntityUpdateSystem(Aspect.All(
    typeof(RigidBodyComponent),
    typeof(Transform2)))
{
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;

    /// <summary>
    /// Captures the component mappers used by this system, disables gravity (since we're using 
    /// a top-down arcade view), and configures the pixel-to-simulation-unit ratio (8 pixels = 1 metre).
    /// </summary>
    public override void Initialize(IComponentMapperService mapperService)
    {
        // Get component mappers.
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
        _transformMapper = mapperService.GetMapper<Transform2>();

        // For this 'simulation' we don't use gravity so...
        physicsService.Gravity = Vector2.Zero;

        // For the physics simulation to work correctly we need to indicate how many pixels
        // on the screen correspond to how many simulation units. So 'X' number of pixels
        // for 1 metre in the physics simulation. If our car is 32 pixels long, and if we say
        // the car is about 4 metres then 32/4 = 8. So 8 pixels will be about 1 metre in the
        // physics simulation. The same thinking must also apply to other unit conversions!
        physicsService.SetDisplayUnitToSimUnitRatio(8);
    }

    /// <summary>
    /// Advances the physics world by the elapsed frame time, then copies each live entity's
    /// rigid body position and rotation into its <see cref="Transform2"/>.
    /// </summary>
    public override void Update(GameTime gameTime)
    {
        // Simulate our physics stuff ;-)
        physicsService.Step(gameTime.GetElapsedSeconds());

        // Update any physics based entities.
        foreach (var entityId in ActiveEntities)
        {
            // Skip this entity if its not alive.
            if (!IsAlive(entityId))
                continue;

            // Get components.
            var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
            var transformComponent = _transformMapper.Get(entityId);

            // Set the transform according to the entities currenty physics status.
            transformComponent.Position = physicsService.ToDisplayUnits(rigidBodyComponent.Body.Position);
            transformComponent.Rotation = rigidBodyComponent.Body.Rotation;
        }
    }

    /// <summary>
    /// Returns true when the entity has a valid <see cref="EntityStateComponent"/> and is 
    /// not in a dying or dead state.
    /// </summary>
    private bool IsAlive(int entityId)
    {
        // All entities should really have an entity state, but just incase
        if (!_entityStateMapper.Has(entityId))
            return false;

        // Get this entities state
        var entityStateComponent = _entityStateMapper.Get(entityId);

        // We're counting dying as not being alive
        if (entityStateComponent.State == EntityState.Dying)
            return false;

        // Obviously, if its dead ;-)
        if (entityStateComponent.State == EntityState.Dead)
            return false;

        // Otherwise, its alive or in a non-dead/dying state
        return true;
    }
}
