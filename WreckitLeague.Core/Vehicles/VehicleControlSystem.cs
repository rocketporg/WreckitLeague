using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Player;
using WreckitLeague.Core.Vehicles.Braking;
using WreckitLeague.Core.Vehicles.Engine;
using WreckitLeague.Core.Vehicles.Reversing;
using WreckitLeague.Core.Vehicles.Steering;

namespace WreckitLeague.Core.Vehicles;

/// <summary>
/// Applies the driver's input to a vehicle by updating its throttle, braking, 
/// steering, handbrake and reversing state.
/// </summary>
/// <remarks>
/// Reads the intent stored in a <see cref="DriverInputComponent"/> (written by
/// the systems such as the players <see cref="PlayerInputSystem"/> and AI control
/// systems etc...) and copies it into the vehicle's engine, brake, steering and 
/// reverse components. Holding the brake near a standstill engages reverse so 
/// the car can back up.
/// </remarks>
internal class VehicleControlSystem() : EntityProcessingSystem(Aspect.All(
    typeof(BrakeComponent),
    typeof(DriverInputComponent),
    typeof(EngineComponent),
    typeof(ReverseComponent),
    typeof(RigidBodyComponent),
    typeof(SteeringComponent)))
{
    /// <summary>
    /// Vehicles moving slower than this are considered stationary, and 
    /// holding the brake will engage reverse.
    /// </summary>
    private const float StandstillSpeed = 0.25f;

    private ComponentMapper<BrakeComponent> _brakeMapper = default!;
    private ComponentMapper<DriverInputComponent> _driverInputMapper = default!;
    private ComponentMapper<EngineComponent> _engineMapper = default!;
    private ComponentMapper<ReverseComponent> _reverseMapper = default!;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;
    private ComponentMapper<SteeringComponent> _steeringMapper = default!;

    /// <summary>
    /// Acquires component mappers for all components this system reads or 
    /// writes, so they can be looked up quickly during processing.
    /// </summary>
    /// <param name="mapperService">The service used to obtain component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _brakeMapper = mapperService.GetMapper<BrakeComponent>();
        _driverInputMapper = mapperService.GetMapper<DriverInputComponent>();
        _engineMapper = mapperService.GetMapper<EngineComponent>();
        _reverseMapper = mapperService.GetMapper<ReverseComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
        _steeringMapper = mapperService.GetMapper<SteeringComponent>();
    }

    /// <summary>
    /// Applies the driver's input to the vehicle: throttle, braking, steering, 
    /// handbrake and reverse.
    /// </summary>
    /// <param name="gameTime">The current game time.</param>
    /// <param name="entityId">The id of the entity being processed.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        // Get references for our components.
        var brakeComponent = _brakeMapper.Get(entityId);
        var driverInputComponent = _driverInputMapper.Get(entityId);
        var engineComponent = _engineMapper.Get(entityId);
        var reverseComponent = _reverseMapper.Get(entityId);
        var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
        var steeringComponent = _steeringMapper.Get(entityId);

        // Update the steering component based on driver input.
        steeringComponent.Direction = driverInputComponent.SteeringPosition;

        // Holding the brake while (nearly) stationary engages reverse so the car can back up.
        // The brakes themselves only oppose motion and will never push a stopped vehicle.
        if (driverInputComponent.IsBraking && rigidBodyComponent.Body.ForwardSpeed <= StandstillSpeed)
            reverseComponent.ReversingAmount = driverInputComponent.Braking;
        else
            reverseComponent.ReversingAmount = 0f;

        // Update the engine and brake components based on driver input.
        brakeComponent.BrakingAmount = driverInputComponent.Braking;
        brakeComponent.IsHandBrakeEngaged = driverInputComponent.IsHandBrakeEngaged;
        engineComponent.ThrottleAmount = driverInputComponent.Throttle;
    }
}
