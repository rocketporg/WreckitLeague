using System;

namespace WreckitLeague.Core.Vehicles.Steering;

internal class SteeringComponent
{
    public float Direction;
    public float TurnSpeed;

    public void ResetSteering() => Direction = 0;
    public void SteerLeft(float strength = 1) => Direction = -Math.Clamp(strength, 0, 1);
    public void SteerRight(float strength = 1) => Direction = Math.Clamp(strength, 0, 1);
}
