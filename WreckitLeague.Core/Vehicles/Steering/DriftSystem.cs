using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using System;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Vehicles.Braking;

namespace WreckitLeague.Core.Vehicles.Steering;

/// <summary>
/// ECS system that handles vehicle drifting. Each frame it reduces the vehicle's
/// sideways velocity according to its drift factor, detects when the vehicle is
/// skidding (braking or exceeding the lateral speed threshold) and applies an
/// increased 'handbrake' style drift factor while the handbrake is engaged.
/// </summary>
internal class DriftSystem() : EntityProcessingSystem(Aspect.All(
    typeof(BrakeComponent),
    typeof(DriftComponent),
    typeof(EntityStateComponent),
    typeof(RigidBodyComponent)))
{
    private ComponentMapper<BrakeComponent> _brakeMapper = default!;
    private ComponentMapper<DriftComponent> _driftMapper = default!;
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;

    /// <summary>
    /// Initializes the component mappers used to access entity components during processing.
    /// </summary>
    /// <param name="mapperService">The service used to obtain component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _brakeMapper = mapperService.GetMapper<BrakeComponent>();
        _driftMapper = mapperService.GetMapper<DriftComponent>();
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
    }

    /// <summary>
    /// Processes a single entity: applies the drift factor to its velocity,
    /// restores any saved drift factor and updates its skidding state.
    /// </summary>
    /// <param name="gameTime">The current game time.</param>
    /// <param name="entityId">The id of the entity to process.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        // If the entity is not currently active, don't process it.
        var entityStateComponent = _entityStateMapper.Get(entityId);
        if (!entityStateComponent.IsAlive)
            return;

        // Entity is alive if we're here, so lets get references for our components.
        var brakeComponent = _brakeMapper.Get(entityId);
        var driftComponent = _driftMapper.Get(entityId);
        var rigidBodyComponent = _rigidBodyMapper.Get(entityId);

        // If drifting is enabled, set the drift factor. If drifting is NOT enabled then
        // we set it to 0 (i.e. no drift, so the vehicle is basically like driving on
        // rails ;-)
        var driftFactor = driftComponent.IsDriftingEnabled ? driftComponent.DriftFactor : 0;

        // Reduce 'sideways' velocity depending on the vehicles drift factor.
        rigidBodyComponent.Body.LinearVelocity = rigidBodyComponent.Body.ForwardVelocity
            + (rigidBodyComponent.Body.RightVelocity * driftFactor);

        // Reset drift factor if we were previous drifting.
        if (driftComponent.SavedDriftFactor != 0)
        {
            driftComponent.DriftFactor = driftComponent.SavedDriftFactor;
            driftComponent.SavedDriftFactor = 0;
        }

        // Calculate if we're skidding/drifting.
        driftComponent.IsSkidding = IsSkidding(
            rigidBodyComponent.Body.LateralSpeed,
            brakeComponent.IsBraking,
            driftComponent.DriftSkidThreshold);

        // We want to have a extra/increased drift if/when the handbrake is engaged...
        if (brakeComponent.IsHandBrakeEngaged && driftComponent.IsSkidding)
        {
            // Save previous drift factor before skidding if we've not saved it already.
            if (driftComponent.SavedDriftFactor != driftComponent.DriftFactor)
                driftComponent.SavedDriftFactor = driftComponent.DriftFactor;

            // Set a high drift factor for 'handbrake' style drift.
            driftComponent.DriftFactor = driftComponent.SkiddingDriftFactor;
        }
    }

    /// <summary>
    /// Determines whether the vehicle is skidding: it is if braking, or if its
    /// lateral speed exceeds the configured drift skid threshold.
    /// </summary>
    /// <param name="lateralSpeed">The vehicle's current lateral (sideways) speed.</param>
    /// <param name="isBraking">Whether the vehicle is currently braking.</param>
    /// <param name="driftSkidThreshold">The lateral speed above which the vehicle is considered skidding.</param>
    /// <returns><c>true</c> if the vehicle is skidding; otherwise, <c>false</c>.</returns>
    private static bool IsSkidding(float lateralSpeed, bool isBraking, float driftSkidThreshold)
    {
        if (isBraking)
            return true;

        if (MathF.Abs(lateralSpeed) > driftSkidThreshold)
            return true;

        return false;
    }
}
