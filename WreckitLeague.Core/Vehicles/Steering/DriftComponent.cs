namespace WreckitLeague.Core.Vehicles.Steering;

internal class DriftComponent
{
    public float DefaultDriftFactor = 0.92f;
    public float DriftFactor;
    public float DriftSkidThreshold;
    public bool IsDriftingEnabled;
    public bool IsSkidding;
    public float SavedDriftFactor;
    public float SkiddingDriftFactor;    
}
