using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Vehicles.Braking;
using WreckitLeague.Core.Vehicles.Drag;
using WreckitLeague.Core.Vehicles.Engine;
using WreckitLeague.Core.Vehicles.Jumping;
using WreckitLeague.Core.Vehicles.Reversing;
using WreckitLeague.Core.Vehicles.Steering;

namespace WreckitLeague.Core.Vehicles;

/// <summary>
/// Collects and orders the systems that control vehicle behavior.
/// </summary>
/// <remarks>System order is significant because drift processing occurs after movement processing.</remarks>
internal class VehicleSystemCollection : ECSSystemCollection
{
    public VehicleSystemCollection(        
        BrakingSystem brakingSystem,
        DriftSystem driftSystem,
        EngineSystem engineSystem,
        LinearDragSystem linearDragSystem,
        ReverseSystem reverseSystem,
        SteeringSystem steeringSystem,
        JumpSystem jumpSystem)
    {
        // Add all the vehicle systems... note the order matters, we MUST add the movement before the drift system!
        AddSystems(
            engineSystem,
            brakingSystem,
            driftSystem,
            reverseSystem,
            linearDragSystem,
            steeringSystem,
            jumpSystem);
    }
}
