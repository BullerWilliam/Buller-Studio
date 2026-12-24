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

    public static readonly string[] DynamicsTypes = ["AudioGate", "AudioLimiter", "AudioCompressor"];
    public static readonly IReadOnlyDictionary<string, string[]> DynamicProperties = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["AudioGate"] = ["Attack", "Release", "Threshold"],
        ["AudioLimiter"] = ["MaxLevel", "Release"],
        ["AudioCompressor"] = ["Attack", "Threshold", "Ratio", "Release", "MakeupGain"]
    };
    public Dictionary<string, float> DynamicsValues { get; set; } = new(StringComparer.Ordinal);
    public float[] GateThreshold { get; set; } = [-36, -24];

    public static bool IsEffectType(string? type) => type is "AudioFader" or "AudioDistortion" or "AudioGate" or "AudioLimiter" or "AudioCompressor";
    public static bool IsEffect(SceneNode? node) => IsEffectType(node?.Type);
    public static bool IsDynamics(SceneNode? node) => node is not null && DynamicProperties.ContainsKey(node.Type);
    public static string[] InputPins(SceneNode node) => node.Type == "AudioCompressor" ? ["Input", "Sidechain"] : ["Input"];
    public static string[] Properties(SceneNode node) => node.Type switch
    {
        "Wire" => WireProperties,
        "AudioFader" => ["Bypass", "Volume"],
        "AudioDistortion" => ["Bypass", "Level"],
        _ => DynamicProperties.TryGetValue(node.Type, out var fields) ? ["Bypass", .. fields] : []
    };

    private static (float Min, float Max, float Default)? NumericRange(string type, string property) => (type, property) switch
    {
        ("AudioGate", "Attack") => (.001f, 5, .01f),
        ("AudioGate", "Release") => (.001f, 5, .1f),
        ("AudioLimiter", "MaxLevel") => (-12, 0, 0),
        ("AudioLimiter", "Release") => (.001f, 1, .1f),
        ("AudioCompressor", "Attack") => (.0001f, .5f, .01f),
        ("AudioCompressor", "Threshold") => (-60, 0, -20),
        ("AudioCompressor", "Ratio") => (1, 50, 4),
        ("AudioCompressor", "Release") => (.01f, 5, .1f),
        ("AudioCompressor", "MakeupGain") => (-30, 30, 0),
        _ => null
    };

    public float GetDynamicsNumber(string type, string property) => NumericRange(type, property) is { } range
        ? DynamicsValues.GetValueOrDefault(property, range.Default) : 0;
    public bool TrySetDynamicsNumber(string type, string property, double value)
    {
        if (NumericRange(type, property) is not { } range || !double.IsFinite(value)) return false;
        DynamicsValues[property] = (float)Math.Clamp(value, range.Min, range.Max);
        return true;
    }
    public bool TrySetGateThreshold(float[] values)
    {
        if (values.Length != 2 || values.Any(value => !float.IsFinite(value)) || values[0] > values[1]) return false;
        GateThreshold = [Math.Clamp(values[0], -80, 30), Math.Clamp(values[1], -80, 30)];
        return true;
    }

    public static bool IsGraphNode(SceneNode? node) => node?.Type == "Wire" || IsEffect(node);
}
