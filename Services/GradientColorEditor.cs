using System.Text.RegularExpressions;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class GradientColorEditor
{
    public static string GetEndpoint(SceneNode node, bool start) => node.ColorSequence.Count >= 2
        ? node.ColorSequence[start ? 0 : node.ColorSequence.Count - 1].Value
        : start ? node.StartColor : node.EndColor;

    public static bool TryApplyEndpoint(SceneNode node, bool start, string text, out bool changed)
    {
        changed = false;
        if (!Regex.IsMatch(text, "^#[0-9A-Fa-f]{6}$")) return false;
        var color = text.ToUpperInvariant();
        if (string.Equals(GetEndpoint(node, start), color, StringComparison.OrdinalIgnoreCase)) return true;
        if (node.ColorSequence.Count >= 2)
        {
            var index = start ? 0 : node.ColorSequence.Count - 1;
            node.ColorSequence[index] = node.ColorSequence[index] with { Value = color };
            node.StartColor = node.ColorSequence[0].Value;
            node.EndColor = node.ColorSequence[^1].Value;
        }
        else if (start) node.StartColor = color;
        else node.EndColor = color;
        changed = true;
        return true;
    }
}
