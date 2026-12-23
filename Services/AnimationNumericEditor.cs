using System.Globalization;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class AnimationNumericEditor
{
    internal static string? Format(SceneNode node, string property) => (node.Type, property) switch
    {
        ("Keyframe", "Time") => node.KeyframeTime.ToString(CultureInfo.InvariantCulture),
        ("Pose" or "NumberPose", "Weight") => node.PoseWeight.ToString(CultureInfo.InvariantCulture),
        _ => null
    };

    internal static bool TryApply(SceneNode node, string property, string input, out bool changed)
    {
        changed = false;
        if (Format(node, property) is null ||
            !float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
            !float.IsFinite(value)) return false;
        if (property == "Time")
        {
            value = Math.Clamp(value, 0, 60);
            changed = node.KeyframeTime != value;
            if (changed) node.KeyframeTime = value;
        }
        else
        {
            value = Math.Clamp(value, 0, 1);
            changed = node.PoseWeight != value;
            if (changed) node.PoseWeight = value;
        }
        return true;
    }
}
