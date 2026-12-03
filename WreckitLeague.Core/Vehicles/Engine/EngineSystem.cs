using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Extensions;
using WreckitLeague.Core.Physics;

namespace WreckitLeague.Core.Vehicles.Engine;

/// <summary>
/// Applies engine propulsion to active vehicles based on their configured 
/// engine power and current throttle amount.
/// </summary>
/// <remarks>
/// Ignores inactive entities, vehicles with no throttle applied, and 
/// vehicles already moving at or beyond their maximum forward speed. For 
/// each remaining vehicle we apply a force in the 'forward' direction, 
/// scaled by the current throttle amount, to accelerate it.
/// </remarks>
internal class EngineSystem() : EntityProcessingSystem(Aspect.All(
    typeof(EngineComponent),
    typeof(EntityStateComponent),
    typeof(RigidBodyComponent)))
{
    private ComponentMapper<EngineComponent> _engineMapper = default!;
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;

    /// <summary>
    /// Resolves the component mappers used by this system.
    /// </summary>
    /// <param name="mapperService">The service used to obtain component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _engineMapper = mapperService.GetMapper<EngineComponent>();
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
    }

    /// <summary>
    /// Applies engine force to a single entity if it is active, has throttle 
    /// applied, and is below its maximum forward speed.
    /// </summary>
    /// <param name="gameTime">The current game time.</param>
    /// <param name="entityId">The id of the entity to process.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        // If the entity is not currently active, don't process it.
        var entityStateComponent = _entityStateMapper.Get(entityId);
        if (!entityStateComponent.IsAlive)
            return;

        // Get references for our components.
        var engineComponent = _engineMapper.Get(entityId);
        var rigidBodyComponent = _rigidBodyMapper.Get(entityId);

        // If the we're not currently applying throttle, don't apply any
        // engine force and skip the rest of the processing for this entity.
        if (engineComponent.ThrottleAmount <= 0)
            return;

        // Limit the maximum forward speed. Note, the max reversing speed
        // cap is handled by the ReverseSystem not here.
        if (rigidBodyComponent.Body.ForwardSpeed > engineComponent.MaxForwardSpeed)
            return;

        // If we're here then we're not at top speed, so we apply the 'engine power' force
        // in the 'forward' direction which will accelerate the vehicle.
        var acceleration = engineComponent.EnginePower * engineComponent.ThrottleAmount;
        rigidBodyComponent.Body.ApplyForce(rigidBodyComponent.Body.Rotation.ForwardVector * acceleration);
    }
}
