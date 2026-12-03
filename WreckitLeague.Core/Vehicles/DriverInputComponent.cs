namespace WreckitLeague.Core.Vehicles;

internal class DriverInputComponent
{
    public float Braking;
    public float Throttle;
    public bool IsAccelerating => Throttle > 0;
    public bool IsBraking => Braking > 0;
    public bool IsHandBrakeEngaged;
    public bool IsSteeringLeft => SteeringPosition < 0;
    public bool IsSteeringRight => SteeringPosition > 0;
    public float SteeringPosition;
}
