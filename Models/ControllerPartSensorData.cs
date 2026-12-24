namespace BullerStudio.Models;

public sealed class ControllerPartSensorData
{
    public static readonly string[] Modes = ["Floor", "Ladder", "ClassicFloor", "ClassicLadder"];
    public static readonly string[] UpdateTypes = ["OnRead", "Manual"];
    public static readonly string[] OutputProperties = ["SensedPart", "SensedMaterial", "HitFrame", "HitNormal"];
    public static readonly string[] Properties = ["SensorMode", "UpdateType", "SearchDistance", "LadderSearchHeight", "LadderSearchOffset", .. OutputProperties];
    public string SensorMode { get; set; } = "Floor";
    public string UpdateType { get; set; } = "OnRead";
    public float SearchDistance { get; set; } = 3;
    public float LadderSearchHeight { get; set; } = 6;
    public float LadderSearchOffset { get; set; } = 5;
    public string SensedMaterial { get; set; } = "Air";
    public float[] HitFrame { get; set; } = SceneNode.IdentityCFrame();
    public float[] HitNormal { get; set; } = [0, 0, 0];
}
