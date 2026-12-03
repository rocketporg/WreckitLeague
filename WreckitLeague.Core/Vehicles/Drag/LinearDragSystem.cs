using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using System;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Physics;

namespace WreckitLeague.Core.Vehicles.Drag;

/// <summary>
/// Applies gradual linear drag to entities with linear drag and rigid body components. This 
/// is to simulate drag/friction on the vehicle, which will slow it down over time.
/// </summary>
/// <remarks>
/// Interpolates each rigid body's linear damping toward the configured drag value 
/// using the elapsed update time.
/// </remarks>
internal class LinearDragSystem() : EntityUpdateSystem(Aspect.All(
    typeof(EntityStateComponent),
    typeof(LinearDragComponent),
    typeof(RigidBodyComponent)))
{
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<LinearDragComponent> _linearDragMapper = default!;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;

    public override void Initialize(IComponentMapperService mapperService)
    {
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _linearDragMapper = mapperService.GetMapper<LinearDragComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
    }

    public override void Update(GameTime gameTime)
    {
        // Get the delta time for this update, this is the time since the last update in
        // seconds. We will set this here so we can use the same 'delta time' for each entity.
        var deltaTime = gameTime.GetElapsedSeconds();

        // Loop through all the active entities that have the required components and apply
        // the linear drag calculation to each one.
        foreach (var entityId in ActiveEntities)
        {
            // If the entity is not currently active, don't process it.
            var entityStateComponent = _entityStateMapper.Get(entityId);
            if (!entityStateComponent.IsAlive)
                continue;

            // Get references for our components.
            var linearDragComponent = _linearDragMapper.Get(entityId);
            var rigidBodyComponent = _rigidBodyMapper.Get(entityId);

            // Apply a gradual 'drag' to slow us down over time and bring the vehicle to a halt. This
            // is done by lerping the linear damping of the rigid body to the drag value over time. The
            // rate of change is used to control how quickly we lerp to the target value. We're using
            // the linear damping to simulate drag/friction on the vehicle, which will slow it down
            // over time. Note, the higher the linear damping, the more drag is applied to the vehicle.            
            var amount = 1f - MathF.Exp(-linearDragComponent.RateOfChange * deltaTime);
            rigidBodyComponent.Body.LinearDamping = MathHelper.Lerp(
                rigidBodyComponent.Body.LinearDamping,
                linearDragComponent.Drag,
                amount);
        }
    }
}