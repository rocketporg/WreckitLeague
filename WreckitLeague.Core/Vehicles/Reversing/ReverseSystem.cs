using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Extensions;
using WreckitLeague.Core.Physics;

namespace WreckitLeague.Core.Vehicles.Reversing;

/// <summary>
/// Applies reverse propulsion to active vehicles and their configured 
/// reversing power/limits.
/// </summary>
/// <remarks>
/// Ignores inactive entities and vehicles already moving at or beyond their 
/// maximum reverse speed. For each vehicle we want to apply a force in 
/// the 'reverse' direction while reversing, up to the maximum reversing 
/// speed for this vehicle. Reversing is only ever engaged via player 
/// input (braking at a standstill), never as a side effect of the brakes 
/// themselves.
/// </remarks>
internal class ReverseSystem() : EntityProcessingSystem(Aspect.All(
    typeof(EntityStateComponent),
    typeof(ReverseComponent),
    typeof(RigidBodyComponent)))
{
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<ReverseComponent> _reverseMapper = default!;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;

    public override void Initialize(IComponentMapperService mapperService)
    {
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _reverseMapper = mapperService.GetMapper<ReverseComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
    }

    public override void Process(GameTime gameTime, int entityId)
    {
        // If the entity is not currently active, don't process it.
        var entityStateComponent = _entityStateMapper.Get(entityId);
        if (!entityStateComponent.IsAlive)
            return;

        // If the entity is not currently reversing, don't apply any reverse force.
        var reverseComponent = _reverseMapper.Get(entityId);
        if (reverseComponent.ReversingAmount <= 0)
            return;

        // If we're already at max reversing speed, don't apply any more reverse force.
        var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
        if (rigidBodyComponent.Body.ForwardSpeed < -reverseComponent.MaxReverseSpeed)
            return;

        // Finally, apply a force in the reverse direction based on the configured
        // reverse power and the current reversing amount.
        var acceleration = reverseComponent.ReversePower * reverseComponent.ReversingAmount;
        rigidBodyComponent.Body.ApplyForce(rigidBodyComponent.Body.Rotation.ForwardVector * -acceleration);
    }
}
