namespace WreckitLeague.ContentReaders.Vehicles;

public class VehicleConfigurations
{
    public float AngularDragRateOfChange {  get; set; }
    public float LinearDragRateOfChange { get; set; }
    public VehicleConfiguration[] Vehicles { get; set; } = default!;
}
