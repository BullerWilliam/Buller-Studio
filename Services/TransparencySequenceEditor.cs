using System.Globalization;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class TransparencySequenceEditor
{
    public static bool IsSequenceProperty(SceneNode node, string property) => property == "Transparency" && node.Type is ("UIGradient" or "ParticleEmitter" or "Trail");

    public static string Format(SceneNode node) => ParticleNumberSequenceText.FormatNumber(node.TransparencySequence, node.Transparency);

    public static bool TryApply(SceneNode node, string text, out bool changed)
    {
        changed = false;
        if (text == Format(node)) return true;
        if (text.Contains(':'))
        {
            if (!ParticleNumberSequenceText.TryParseNumberText(text, 0, 1, out var points)) return false;
            if (node.TransparencySequence.SequenceEqual(points) && node.Transparency == points[0].Value) return true;
            node.TransparencySequence = points;
            node.Transparency = points[0].Value;
            changed = true;
            return true;
        }
        var previous = node.Transparency;
        var hadSequence = node.TransparencySequence.Count != 0;
        if (!TryApplyUniform(node, text)) return false;
        changed = hadSequence || previous != node.Transparency;
        return true;
    }

    public static bool TryApplyUniform(SceneNode node, string text)
    {
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !float.IsFinite(value)) return false;
        node.Transparency = Math.Clamp(value, 0, 1);
        node.TransparencySequence = [];
        return true;
    }
}
