namespace WreckitLeague.ContentReaders.Obstacles;

/// <summary>
/// Defines the physical and identifying properties of an obstacle. Each one of 
/// these properties maps to a corresponding property in the 'obstacle-configurations.json' file.
/// </summary>
public class ObstacleConfiguration
{
    public float AngularDamping { get; set; }    
    public float Density { get; set; }
    public float DestructionImpulseThreshold { get; set; }
    public float LinearDamping { get; set; }
    public float Mass { get; set; }
    public string Name { get; set; } = default!;
    public float Restitution { get; set; }    
}
