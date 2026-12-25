namespace BullerStudio.Models;

public sealed class BuoyancySensorData
{
    public string UpdateType { get; set; } = "OnRead";
    public bool TouchingSurface { get; set; }
    public bool FullySubmerged { get; set; }

    public void Normalize()
    {
        if (!ControllerPartSensorData.UpdateTypes.Contains(UpdateType)) UpdateType = "OnRead";
    }
}
