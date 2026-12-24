namespace BullerStudio.Models;

public sealed class LocalSpatialAudioData
{
    public static readonly string[] PositionTypes = ["Parent", "Instance"];
    public static readonly string[] DistanceModes = ["Custom", "InverseTapered", "Linear", "LinearSquared", "Inverse"];
    public static readonly string[] Fidelities = ["None", "Automatic"];
    public static readonly string[] SimulationModes = ["Default", "Enabled", "Disabled"];
    public bool AcousticSimulationEnabled { get; set; } = true;
    public string AudioInteractionGroup { get; set; } = string.Empty;
    public string PositionType { get; set; } = "Parent";
    public string SimulationFidelity { get; set; } = "Automatic";
    public string OcclusionEnabled { get; set; } = "Default";
    public string DiffractionEnabled { get; set; } = "Default";
    public string ReverbEnabled { get; set; } = "Default";
    public string DistanceAttenuationMode { get; set; } = "Custom";
    public float[] DistanceAttenuationBounds { get; set; } = [1,10000];
    public SortedDictionary<double,double> Distance { get; set; } = new();
    public SortedDictionary<double,double> Angle { get; set; } = new();
    public static bool IsSpatial(SceneNode? node) => node?.Type is "AudioEmitter" or "AudioListener";
    public static string[] Properties(SceneNode node) => node.Type == "AudioEmitter"
        ? [.. CommonProperties, "DistanceAttenuationMode", "DistanceAttenuationBounds"] : [.. CommonProperties];
    private static readonly string[] CommonProperties=["AcousticSimulationEnabled","AudioInteractionGroup","PositionType","PositionInstance","SimulationFidelity","OcclusionEnabled","DiffractionEnabled","ReverbEnabled"];
    public static string[] Methods(SceneNode node) => ["GetAngleAttenuation","SetAngleAttenuation","GetDistanceAttenuation","SetDistanceAttenuation","GetAudibilityFor","GetWorldCFrame",node.Type=="AudioEmitter"?"GetInteractingListeners":"GetInteractingEmitters"];
    public bool TrySetBounds(float[] values)
    {
        if (values is not { Length:2 } || !values.All(float.IsFinite) || values[0]<0 || values[1]<values[0]) return false;
        DistanceAttenuationBounds=[.. values]; return true;
    }
    public string? GetEnum(string name) => name switch
    {
        "PositionType"=>PositionType,"SimulationFidelity"=>SimulationFidelity,"OcclusionEnabled"=>OcclusionEnabled,
        "DiffractionEnabled"=>DiffractionEnabled,"ReverbEnabled"=>ReverbEnabled,"DistanceAttenuationMode"=>DistanceAttenuationMode,_=>null
    };
    public bool TrySetEnum(string name,string value)
    {
        switch(name)
        {
            case "PositionType" when PositionTypes.Contains(value):PositionType=value;return true;
            case "SimulationFidelity" when Fidelities.Contains(value):SimulationFidelity=value;return true;
            case "OcclusionEnabled" when SimulationModes.Contains(value):OcclusionEnabled=value;return true;
            case "DiffractionEnabled" when SimulationModes.Contains(value):DiffractionEnabled=value;return true;
            case "ReverbEnabled" when SimulationModes.Contains(value):ReverbEnabled=value;return true;
            case "DistanceAttenuationMode" when DistanceModes.Contains(value):DistanceAttenuationMode=value;return true;
            default:return false;
        }
    }
}
