using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using System;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Vehicles.Engine;

namespace WreckitLeague.Core.Vehicles.Steering;

/// <summary>
/// ECS system that applies steering input to vehicle entities. While the player is
/// turning, it raises the body's angular damping; when straightening out, it eases the
/// damping back down so the vehicle stops rotating. It also adds angular velocity
/// proportional to the vehicle's current linear speed, so slower vehicles turn less
/// sharply.
/// </summary>
internal class SteeringSystem() : EntityUpdateSystem(Aspect.All(
    typeof(AngularDragComponent),
    typeof(EntityStateComponent),
    typeof(RigidBodyComponent),
    typeof(SteeringComponent)))
{
    private ComponentMapper<AngularDragComponent> _angularDragMapper = default!;
    private ComponentMapper<EngineComponent> _engineMapper = default!;
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;
    private ComponentMapper<SteeringComponent> _steeringMapper = default!;

    /// <summary>
    /// Retrieves component mappers for fast per-entity access during updates.
    /// </summary>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _angularDragMapper = mapperService.GetMapper<AngularDragComponent>();
        _engineMapper = mapperService.GetMapper<EngineComponent>();
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
        _steeringMapper = mapperService.GetMapper<SteeringComponent>();
    }

    /// <summary>
    /// Updates steering for all active entities by adjusting angular damping based on
    /// the current steering direction and applying angular velocity scaled to the
    /// vehicle's linear speed.
    /// </summary>
    public override void Update(GameTime gameTime)
    {
        // Get the delta time for this update. We do this here since we want to
        // use the same delta time for all entities in this update.
        var deltaTime = gameTime.GetElapsedSeconds();

        foreach (var entityId in ActiveEntities)
        {
            // If the entity is not currently active, don't process it.
            var entityStateComponent = _entityStateMapper.Get(entityId);
            if (!entityStateComponent.IsAlive)
                continue;

            // Entity is alive if we're here, so lets get references for our components.
            var angularDragComponent = _angularDragMapper.Get(entityId);
            var engineComponent = _engineMapper.Get(entityId);
            var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
            var steeringComponent = _steeringMapper.Get(entityId);

            // Steers left or right depending on the X direction.
            if (steeringComponent.Direction == 0)
            {
                // We're not turning left or right, so slowly reduce the angular damping so
                // that the vehicle doesn't keep turning forever.
                rigidBodyComponent.Body.AngularDamping = MathHelper.Lerp(
                    rigidBodyComponent.Body.AngularDamping,
                    angularDragComponent.Drag,
                    angularDragComponent.RateOfChange * deltaTime);
            }
            else
            {
                // We're turning one way or the other, so apply some angular drag.
                rigidBodyComponent.Body.AngularDamping = angularDragComponent.Drag;
            }

            // Apply steering to (increase) angular velocity, note we take into account the forward/linear
            // velocity as we want to turn less if we are moving forward/reverse slower. A very slow moving
            // car doesn't have a high turning speed, so this is how we (roughly) simulate that feeling.
            rigidBodyComponent.Body.AngularVelocity += steeringComponent.Direction
                * MathHelper.ToRadians(steeringComponent.TurnSpeed)
                * (MathF.Abs(rigidBodyComponent.Body.LinearVelocity.Length()) / engineComponent.MaxForwardSpeed);
        }
    }
}
