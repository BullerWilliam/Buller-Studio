using BullerStudio.Models;
namespace BullerStudio.Services;

internal static class ParticleColorSequenceEditor
{
    public static bool Handles(SceneNode node, string property) =>
        property == "Color" && node.Type is ("ParticleEmitter" or "Trail");

    public static string Format(SceneNode node) => ParticleColorSequenceText.FormatColor(node.ColorSequence, node.Color);

    public static bool TryApply(SceneNode node, string text, out bool changed)
    {
        changed = false;
        if (text == Format(node)) return true;
        List<ParticleColorKeypoint> next;
        string color;
        if (text.Contains(':'))
        {
            if (!ParticleColorSequenceText.TryParseColorText(text, out next)) return false;
            color = next[0].Value;
        }
        else
        {
            if (!ParticleColorSequenceText.TryNormalizeHex(text, out color)) return false;
            next = [];
        }
        if (string.Equals(node.Color, color, StringComparison.OrdinalIgnoreCase) && node.ColorSequence.SequenceEqual(next)) return true;
        node.ColorSequence = next;
        node.Color = color;
        changed = true;
        return true;
    }
}
