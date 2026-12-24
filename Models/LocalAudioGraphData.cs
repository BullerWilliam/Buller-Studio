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
    public string FilterType { get; set; } = "Peak";
    public static readonly string[] FilterTypes = ["Peak","LowShelf","HighShelf","Lowpass12dB","Lowpass24dB","Lowpass48dB","Highpass12dB","Highpass24dB","Highpass48dB","Bandpass","Notch","Lowpass6dB"];
    public LocalSpatialAudioData? Spatial { get; set; }
    public string Layout { get; set; } = "Stereo";
    public static readonly string[] Layouts = ["Mono", "Stereo", "Quad", "Surround_5", "Surround_5_1", "Surround_7_1", "Surround_7_1_4"];
    private static readonly string[] ChannelPins = ["Left", "Right", "Center", "SurroundLeft", "SurroundRight", "BackLeft", "BackRight", "Sub", "TopLeft", "TopRight", "TopBackLeft", "TopBackRight"];
    public static bool IsChannelNode(SceneNode? node) => node?.Type is "AudioChannelMixer" or "AudioChannelSplitter";
    public static string[] LayoutChannels(string layout) => layout switch
    {
        "Mono" => ["Center"],
        "Stereo" => ["Left", "Right"],
        "Quad" => ["Left", "Right", "BackLeft", "BackRight"],
        "Surround_5" => ["Left", "Right", "BackLeft", "BackRight", "Center"],
        "Surround_5_1" => ["Left", "Right", "BackLeft", "BackRight", "Center", "Sub"],
        "Surround_7_1" => ["Left", "Right", "BackLeft", "BackRight", "Center", "Sub", "SurroundLeft", "SurroundRight"],
        "Surround_7_1_4" => [.. ChannelPins],
        _ => []
    };
    public float Volume { get; set; } = 1;
    public float Level { get; set; } = .5f;

    public static readonly string[] DynamicsTypes = ["AudioGate", "AudioLimiter", "AudioCompressor", "AudioEqualizer", "AudioChorus", "AudioEcho", "AudioFilter"];
    public static readonly IReadOnlyDictionary<string, string[]> DynamicProperties = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["AudioGate"] = ["Attack", "Release", "Threshold"],
        ["AudioLimiter"] = ["MaxLevel", "Release"],
        ["AudioCompressor"] = ["Attack", "Threshold", "Ratio", "Release", "MakeupGain"],
        ["AudioEqualizer"] = ["LowGain", "MidGain", "HighGain", "MidRange"],
        ["AudioChorus"] = ["Depth", "Mix", "Rate"],
        ["AudioEcho"] = ["DelayTime", "DryLevel", "WetLevel", "Feedback", "RampTime"],
        ["AudioFilter"] = ["Frequency", "Gain", "Q"]
    };
    public Dictionary<string, float> DynamicsValues { get; set; } = new(StringComparer.Ordinal);
    public float[] GateThreshold { get; set; } = [-36, -24];
    public float[] EqualizerMidRange { get; set; } = [400, 4000];

    public static bool IsEffectType(string? type) => type is "AudioFader" or "AudioDistortion" or "AudioGate" or "AudioLimiter" or "AudioCompressor" or "AudioEqualizer" or "AudioChorus" or "AudioEcho" or "AudioChannelMixer" or "AudioChannelSplitter" or "AudioEmitter" or "AudioListener" or "AudioFilter" or "AudioDeviceOutput";
    public static bool IsEffect(SceneNode? node) => IsEffectType(node?.Type);
    public static bool IsDynamics(SceneNode? node) => node is not null && DynamicProperties.ContainsKey(node.Type);
    public static string[] InputPins(SceneNode node) => node.Type switch
    {
        "AudioCompressor" => ["Input", "Sidechain"],
        "AudioListener" => [],
        "AudioChannelMixer" => ["Input", .. ChannelPins],
        _ => ["Input"]
    };
    public static string[] OutputPins(SceneNode node) => node.Type switch { "AudioChannelSplitter" => ["Output", .. ChannelPins], "AudioEmitter" or "AudioDeviceOutput" => [], _ => ["Output"] };
    public static string[] Properties(SceneNode node) => node.Type switch
    {
        "Wire" => WireProperties,
        "AudioChannelMixer" or "AudioChannelSplitter" => ["Layout"],
        "AudioEmitter" or "AudioListener" => LocalSpatialAudioData.Properties(node),
        "AudioFilter" => ["Bypass", "FilterType", .. DynamicProperties["AudioFilter"]],
        "AudioDeviceOutput" => ["Player"],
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
        ("AudioEqualizer", "LowGain" or "MidGain" or "HighGain") => (-80, 10, 0),
        ("AudioChorus", "Depth" or "Mix") => (0, 1, .5f),
        ("AudioChorus", "Rate") => (0, 20, .5f),
        ("AudioEcho", "DelayTime") => (.001f, 5, 1),
        ("AudioEcho", "DryLevel" or "WetLevel") => (-80, 10, 0),
        ("AudioEcho", "Feedback") => (0, 1, .5f),
        ("AudioEcho", "RampTime") => (0, 60000, 0),
        ("AudioFilter", "Frequency") => (20, 22000, 1000),
        ("AudioFilter", "Gain") => (-30, 30, 0),
        ("AudioFilter", "Q") => (.1f, 10, .70710678f),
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

    public bool TrySetEqualizerMidRange(float[] values)
    {
        if (values.Length != 2 || values.Any(value => !float.IsFinite(value)) || values[0] > values[1]) return false;
        EqualizerMidRange = [Math.Clamp(values[0], 200, 20000), Math.Clamp(values[1], 200, 20000)];
        return true;
    }

    public static bool IsGraphNode(SceneNode? node) => node?.Type == "Wire" || IsEffect(node);
}
