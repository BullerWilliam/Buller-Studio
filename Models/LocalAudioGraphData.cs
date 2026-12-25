namespace BullerStudio.Models;

public sealed class LocalAudioGraphData
{
    public void Normalize()
    {
        if (AccessType is not ("Allow" or "Deny")) AccessType = "Deny";
        AccessList ??= [];
        AccessList = AccessList.Where(id => id >= 0 && id <= 9007199254740991L).Take(10000).ToList();
        Volume = float.IsFinite(Volume) ? Math.Clamp(Volume, 0, 3) : 1;
    }
    public static readonly string[] WireProperties = ["Connected", "SourceInstance", "SourceName", "TargetInstance", "TargetName"];
    public static readonly string[] EffectMethods = ["GetConnectedWires", "GetInputPins", "GetOutputPins", "WiringChanged"];
    public string SourceId { get; set; } = string.Empty;
    public string TargetId { get; set; } = string.Empty;
    public string SourceName { get; set; } = "Output";
    public string TargetName { get; set; } = "Input";
    public string AccessType { get; set; } = "Deny";
    public bool Muted { get; set; }
    public List<long> AccessList { get; set; } = [];
    public bool Bypass { get; set; }
    public string FilterType { get; set; } = "Peak";
    public string WindowSize { get; set; } = "Medium";
    public bool SpectrumEnabled { get; set; } = true;
    public static readonly string[] WindowSizes = ["Small", "Medium", "Large"];
    public static readonly string[] FilterTypes = ["Peak","LowShelf","HighShelf","Lowpass12dB","Lowpass24dB","Lowpass48dB","Highpass12dB","Highpass24dB","Highpass48dB","Bandpass","Notch","Lowpass6dB"];
    public LocalSpatialAudioData? Spatial { get; set; }
    public string Layout { get; set; } = "Stereo";
    public static readonly string[] Layouts = ["Mono", "Stereo", "Quad", "Surround_5", "Surround_5_1", "Surround_7_1", "Surround_7_1_4"];
    private static readonly string[] ChannelPins = ["Left", "Right", "Center", "SurroundLeft", "SurroundRight", "BackLeft", "BackRight", "Sub", "TopLeft", "TopRight", "TopBackLeft", "TopBackRight"];
    public static bool IsStreamNode(SceneNode? node)=>node?.Type is "AudioStreamReader" or "AudioStreamWriter";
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

    public static readonly string[] DynamicsTypes = ["AudioGate", "AudioLimiter", "AudioCompressor", "AudioEqualizer", "AudioChorus", "AudioEcho", "AudioFilter", "AudioFlanger", "AudioPitchShifter", "AudioReverb", "AudioTremolo"];
    public static readonly IReadOnlyDictionary<string, string[]> DynamicProperties = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["AudioGate"] = ["Attack", "Release", "Threshold"],
        ["AudioLimiter"] = ["MaxLevel", "Release"],
        ["AudioCompressor"] = ["Attack", "Threshold", "Ratio", "Release", "MakeupGain"],
        ["AudioEqualizer"] = ["LowGain", "MidGain", "HighGain", "MidRange"],
        ["AudioChorus"] = ["Depth", "Mix", "Rate"],
        ["AudioEcho"] = ["DelayTime", "DryLevel", "WetLevel", "Feedback", "RampTime"],
        ["AudioFilter"] = ["Frequency", "Gain", "Q"],
        ["AudioFlanger"] = ["Depth", "Mix", "Rate"],
        ["AudioPitchShifter"] = ["Pitch"],
        ["AudioReverb"] = ["DecayRatio", "DecayTime", "Density", "Diffusion", "DryLevel", "EarlyDelayTime", "HighCutFrequency", "LateDelayTime", "LowShelfFrequency", "LowShelfGain", "ReferenceFrequency", "WetLevel"],
        ["AudioTremolo"] = ["Depth", "Duty", "Frequency", "Shape", "Skew", "Square"]
    };
    public Dictionary<string, float> DynamicsValues { get; set; } = new(StringComparer.Ordinal);
    public float[] GateThreshold { get; set; } = [-36, -24];
    public float[] EqualizerMidRange { get; set; } = [400, 4000];

    public static bool IsEffectType(string? type) => type is "AudioPlayer" or "AudioFader" or "AudioDistortion" or "AudioGate" or "AudioLimiter" or "AudioCompressor" or "AudioEqualizer" or "AudioChorus" or "AudioEcho" or "AudioChannelMixer" or "AudioChannelSplitter" or "AudioEmitter" or "AudioListener" or "AudioFilter" or "AudioDeviceInput" or "AudioDeviceOutput" or "AudioFlanger" or "AudioPitchShifter" or "AudioReverb" or "AudioTremolo" or "AudioStreamReader" or "AudioStreamWriter" or "AudioAnalyzer";
    public static bool IsEffect(SceneNode? node) => IsEffectType(node?.Type);
    public static bool IsDynamics(SceneNode? node) => node is not null && DynamicProperties.ContainsKey(node.Type);
    public static string[] InputPins(SceneNode node) => node.Type switch
    {
        "AudioPlayer" => [],
        "AudioCompressor" => ["Input", "Sidechain"],
        "AudioDeviceInput" => [],
        "AudioListener" or "AudioStreamWriter" => [],
        "AudioChannelMixer" => ["Input", .. ChannelPins],
        _ => ["Input"]
    };
    public static string[] OutputPins(SceneNode node) => node.Type switch { "AudioPlayer" => ["Output"], "AudioChannelSplitter" => ["Output", .. ChannelPins], "AudioEmitter" or "AudioDeviceOutput" or "AudioStreamReader" or "AudioAnalyzer" => [], _ => ["Output"] };
    public static string[] Properties(SceneNode node) => node.Type switch
    {
        "Wire" => WireProperties,
        "AudioChannelMixer" or "AudioChannelSplitter" => ["Layout"],
        "AudioStreamReader" or "AudioStreamWriter"=>["Layout","WindowSize","SampleFormat","SampleRate"],
        "AudioAnalyzer"=>["PeakLevel","RmsLevel","SpectrumEnabled","WindowSize"],
        "AudioEmitter" or "AudioListener" => LocalSpatialAudioData.Properties(node),
        "AudioDeviceInput" => ["AccessType", "Active", "IsReady", "Muted", "Player", "Volume"],
        "AudioFilter" => ["Bypass", "FilterType", .. DynamicProperties["AudioFilter"]],
        "AudioPitchShifter" => ["Bypass", "WindowSize", .. DynamicProperties["AudioPitchShifter"]],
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
        ("AudioFlanger", "Depth") => (.01f, 1, .5f),
        ("AudioFlanger", "Mix") => (0, 1, .5f),
        ("AudioFlanger", "Rate") => (0, 20, .5f),
        ("AudioPitchShifter", "Pitch") => (.5f, 2, 1),
        ("AudioReverb", "DecayRatio") => (.1f, 1, .5f),
        ("AudioReverb", "DecayTime") => (.1f, 20, 1.5f),
        ("AudioReverb", "Density" or "Diffusion") => (.1f, 1, 1),
        ("AudioReverb", "DryLevel" or "WetLevel") => (-80, 20, 0),
        ("AudioReverb", "EarlyDelayTime") => (0, .3f, 0),
        ("AudioReverb", "LateDelayTime") => (0, .1f, .01f),
        ("AudioReverb", "HighCutFrequency") => (20, 20000, 20000),
        ("AudioReverb", "LowShelfFrequency") => (20, 20000, 250),
        ("AudioReverb", "LowShelfGain") => (-36, 12, 0),
        ("AudioReverb", "ReferenceFrequency") => (20, 20000, 5000),
        ("AudioTremolo", "Depth") => (0, 1, 1),
        ("AudioTremolo", "Duty") => (0, 1, .5f),
        ("AudioTremolo", "Frequency") => (.1f, 20, 5),
        ("AudioTremolo", "Shape" or "Square") => (0, 1, 0),
        ("AudioTremolo", "Skew") => (-1, 1, 0),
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
