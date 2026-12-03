using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using System;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Extensions;
using WreckitLeague.Core.Physics;

namespace WreckitLeague.Core.Vehicles.Braking;

/// <summary>
/// Applies vehicle braking forces to entities that have both brake and rigid-body 
/// components. Brake forces oppose the entity's current forward motion and are not 
/// applied below the <see cref="MinBrakingSpeed"/>.
/// </summary>
/// <remarks>
/// Brakes only oppose the vehicle's current motion: they slow it down but never push it, so
/// holding the brake on a stationary vehicle does nothing. Reversing is handled separately by
/// the ReverseSystem (engaged via player input when braking at a standstill).
/// </remarks>
internal class BrakingSystem() : EntityProcessingSystem(Aspect.All(
    typeof(BrakeComponent),
    typeof(EntityStateComponent),
    typeof(RigidBodyComponent)))
{
    /// <summary>
    /// Vehicles moving slower than this are considered stationary, and the brakes 
    /// will not be applied to them.
    /// </summary>
    private const float MinBrakingSpeed = 0.1f;

    private ComponentMapper<BrakeComponent> _brakeMapper = default!;
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;

    /// <summary>
    /// Initializes component mappers used to retrieve braking and rigid-body state
    /// for active entities.
    /// </summary>
    /// <param name="mapperService">The service used to obtain entity component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _brakeMapper = mapperService.GetMapper<BrakeComponent>();
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
    }

    /// <summary>
    /// Applies handbrake or directional braking forces to active vehicles and updates
    /// each brake component's braking state.
    /// </summary>
    /// <param name="gameTime">Snapshot of the game's timing information.</param>
    /// <param name="entityId">The ID of the entity being processed.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        // If the entity is not currently active, don't process it.
        var entityStateComponent = _entityStateMapper.Get(entityId);
        if (!entityStateComponent.IsAlive)
            return;

        // Get references for our components.
        var brakeComponent = _brakeMapper.Get(entityId);
        var rigidBodyComponent = _rigidBodyMapper.Get(entityId);

        // Get the current forward speed of the vehicle.
        var forwardSpeed = rigidBodyComponent.Body.ForwardSpeed;

        // First assume no braking...
        var brakingStrength = 0f;

        if (MathF.Abs(forwardSpeed) > MinBrakingSpeed)
        {
            // If we're using the handbrake, just apply hand brake power, ignoring
            // the amount of braking being applied to the vehicle. The handbrake opposes
            // motion in either direction and can never push a stationary vehicle.
            if (brakeComponent.IsHandBrakeEngaged)
            {
                brakingStrength = brakeComponent.HandBrakePower;
            }
            else if (brakeComponent.BrakingAmount > 0)
            {
                // Otherwise, if we're braking, set the strength to the amount of braking
                // multiplied by the strength of the brakes on this vehicle.
                brakingStrength = brakeComponent.BrakePower * brakeComponent.BrakingAmount;
            }

            // Apply a force that opposes the current direction of travel.
            var brakingDirection = forwardSpeed > 0 ? -1f : 1f;
            rigidBodyComponent.Body.ApplyForce(rigidBodyComponent.Body.Rotation.ForwardVector
                * (brakingStrength * brakingDirection));
        }

        // Set braking flag.
        brakeComponent.IsBraking = brakingStrength != 0 || brakeComponent.IsHandBrakeEngaged;
    }
}