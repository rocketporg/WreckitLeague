namespace WreckitLeague.ContentReaders.Vehicles;

/// <summary>
/// Defines the physical and identifying properties of a vehicle. Each one of 
/// these properties maps to a corresponding property in the 'vehicle-configurations.json' file.
/// </summary>
public class VehicleConfigurations
{
    public float AngularDragRateOfChange {  get; set; }
    public float LinearDragRateOfChange { get; set; }
    public VehicleConfiguration[] Configurations { get; set; } = default!;
}
