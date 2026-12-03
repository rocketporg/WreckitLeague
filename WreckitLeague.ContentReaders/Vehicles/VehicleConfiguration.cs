namespace WreckitLeague.ContentReaders.Vehicles;

public class VehicleConfiguration
{
    public float AngularDrag { get; set; }
    public float BrakePower { get; set; }
    public float Density { get; set; }
    public float DriftFactor { get; set; }
    public float DriftSkidThreshold { get; set; }
    public float EnginePower { get; set; }
    public float HandBrakePower { get; set; }
    public float LinearDrag { get; set; }
    public float Mass { get; set; }
    public float MaxForwardSpeed { get; set; }
    public float MaxReversingSpeed { get; set; }
    public string Name { get; set; } = default!;
    public float Restitution { get; set; }
    public float ReversePower { get; set; }
    public float SkiddingDriftFactor { get; set; }
    public float TurnSpeed { get; set; }
    public float TyreScale { get; set; }
}
