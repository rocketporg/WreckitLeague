using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using MonoGame.Extended.Input;
using WreckitLeague.Core.Vehicles;

namespace WreckitLeague.Core.Player;

/// <summary>
/// Processes player keyboard input and stores it in the entity's 
/// <see cref="DriverInputComponent"/>.
/// </summary>
/// <remarks>
/// Uses the up and down keys for throttle and braking, the left and right 
/// keys for steering, and the space key for the handbrake. The stored intent is
/// then applied to the vehicle by the <see cref="VehicleControlSystem"/>.
/// </remarks>
/// <para>
/// The system only processes entities that have both a <see cref="PlayerComponent"/>
/// and a <see cref="DriverInputComponent"/>; other vehicles are ignored.
/// </para>
internal class PlayerInputSystem() : EntityProcessingSystem(Aspect.All(
    typeof(DriverInputComponent),
    typeof(PlayerComponent)))
{
    private ComponentMapper<DriverInputComponent> _driverInputMapper = default!;

    /// <summary>
    /// Acquires component mappers for all components this system reads or 
    /// writes, so they can be looked up quickly during processing.
    /// </summary>
    /// <param name="mapperService">The service used to obtain component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _driverInputMapper = mapperService.GetMapper<DriverInputComponent>();
    }

    /// <summary>
    /// Reads the current keyboard state and stores it in the player's input 
    /// component: throttle, braking, steering, and handbrake.
    /// </summary>
    /// <param name="gameTime">The current game time.</param>
    /// <param name="entityId">The id of the entity being processed.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        var keyboardState = KeyboardExtended.GetState();

        // Get references for our components.
        var driverInputComponent = _driverInputMapper.Get(entityId);

        // Acceleration and braking.
        driverInputComponent.Throttle = 0.0f;
        driverInputComponent.Braking = 0.0f;

        if (keyboardState.IsKeyDown(Keys.Up))
        {
            driverInputComponent.Throttle = 1.0f;
        }
        else if (keyboardState.IsKeyDown(Keys.Down))
        {
            driverInputComponent.Braking = 1.0f;
        }

        // Steering.
        if (keyboardState.IsKeyDown(Keys.Left)) driverInputComponent.SteeringPosition = -1.0f;
        else if (keyboardState.IsKeyDown(Keys.Right)) driverInputComponent.SteeringPosition = 1.0f;
        else driverInputComponent.SteeringPosition = 0.0f;

        // Handbrake.
        if (keyboardState.IsKeyDown(Keys.Space))
            driverInputComponent.IsHandBrakeEngaged = true;
        else
            driverInputComponent.IsHandBrakeEngaged = false;
    }
}
