namespace BullerStudio.Models;

public sealed class LocalAudioGraphData
{
    public static readonly string[] WireProperties = ["Connected", "SourceInstance", "SourceName", "TargetInstance", "TargetName"];
    public static readonly string[] EffectMethods = ["GetConnectedWires", "GetInputPins", "GetOutputPins", "WiringChanged"];
    public string SourceId { get; set; } = string.Empty;
    public string TargetId { get; set; } = string.Empty;
    public string SourceName { get; set; } = "Output";
    public string TargetName { get; set; } = "Input";
    public bool Bypass { get; set; }
    public float Volume { get; set; } = 1;
    public float Level { get; set; } = .5f;

    public static bool IsEffect(SceneNode? node) => node?.Type is "AudioFader" or "AudioDistortion";
    public static bool IsGraphNode(SceneNode? node) => node?.Type == "Wire" || IsEffect(node);
}
