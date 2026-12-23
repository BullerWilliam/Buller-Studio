namespace BullerStudio.Models;

public sealed class IKControlData
{
    public static readonly string[] Types = ["Transform", "Position", "Rotation", "LookAt"];
    public static readonly string[] References = ["ChainRoot", "EndEffector", "Target", "Pole"];
    public static readonly string[] Properties = [.. References, "Enabled", "EndEffectorOffset", "Offset", "Priority", "SmoothTime", "Type", "Weight"];
    public Dictionary<string, string> ReferenceIds { get; set; } = new(StringComparer.Ordinal);
    public float[] Offset { get; set; } = SceneNode.IdentityCFrame();
    public float[] EndEffectorOffset { get; set; } = SceneNode.IdentityCFrame();
    public int Priority { get; set; }
    public float SmoothTime { get; set; } = .05f;
    public string Type { get; set; } = "Transform";
    public float Weight { get; set; } = 1;

    public static bool ValidReference(string property, SceneNode value) => SceneNodeTypes.IsBasePart(value) || value.Type == "Bone"
        || property != "ChainRoot" && value.Type is ("Attachment" or "Motor6D");
}
