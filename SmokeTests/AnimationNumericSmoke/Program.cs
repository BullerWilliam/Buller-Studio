using BullerStudio.Models;
using BullerStudio.Services;
using System.Globalization;
using System.Text.Json;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
foreach (var (type, property, max) in new[] { ("Keyframe", "Time", 60f), ("Pose", "Weight", 1f), ("NumberPose", "Weight", 1f) })
{
    var model = new SceneNode { Type = type, KeyframeTime = .125f, PoseWeight = .125f };
    void Check(string input, bool valid, bool changed, string canonical)
    {
        var before = JsonSerializer.Serialize(model);
        if (AnimationNumericEditor.TryApply(model, property, input, out var actualChanged) != valid || actualChanged != changed)
            throw new Exception($"Unexpected outcome: {type} {input}");
        if (!changed && before != JsonSerializer.Serialize(model))
            throw new Exception("Unchanged property altered model.");
        if (AnimationNumericEditor.Format(model, property) != canonical)
            throw new Exception("Property text not canonical.");
        var restored = JsonSerializer.Deserialize<SceneNode>(JsonSerializer.Serialize(model))!;
        if (AnimationNumericEditor.Format(restored, property) != canonical)
            throw new Exception("Value lost on serialization.");
        if ((type == "Keyframe" ? restored.PoseWeight : restored.KeyframeTime) != .125f)
            throw new Exception("Unrelated value changed.");
    }
    foreach (var invalid in new[] { "", "wrong", "NaN", "Infinity", "-Infinity", "1e90", "0,25" })
        Check(invalid, false, false, "0.125");
    Check("0.125", true, false, "0.125");
    Check(" 2.5e-1 ", true, true, "0.25");
    Check("0.25", true, false, "0.25");
    Check("999", true, true, max.ToString(CultureInfo.InvariantCulture));
    Check(max.ToString(CultureInfo.InvariantCulture), true, false, max.ToString(CultureInfo.InvariantCulture));
    Check("-10", true, true, "0");
    Check("0", true, false, "0");
}
var unrelated = new SceneNode { Type = "Part" };
if (AnimationNumericEditor.Format(unrelated, "Time") is not null || AnimationNumericEditor.TryApply(unrelated, "Time", "4", out var changed) || changed)
    throw new Exception("Unsupported property handled.");
Console.WriteLine("Animation numeric editor passed.");
