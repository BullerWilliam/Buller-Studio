using System.Globalization;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class ParticleSizeSequenceEditor
{
    public static bool Handles(SceneNode node, string property) =>
        (node.Type, property) is ("ParticleEmitter", "Size") or ("Trail", "WidthScale");

    public static string Format(SceneNode node) => node.Type == "ParticleEmitter"
        ? ParticleNumberSequenceText.FormatNumber(node.SizeSequence, node.EffectSize)
        : ParticleNumberSequenceText.FormatNumber(node.TrailWidthSequence, node.TrailWidth);

    public static bool TryApply(SceneNode node, string text, out bool changed)
    {
        changed = false;
        if (text == Format(node)) return true;
        var emitter = node.Type == "ParticleEmitter";
        var points = emitter ? node.SizeSequence : node.TrailWidthSequence;
        var scalar = emitter ? node.EffectSize : node.TrailWidth;
        var max = emitter ? 100f : 1f;
        List<ParticleNumberKeypoint> next;
        float value;
        if (text.Contains(':'))
        {
            if (!ParticleNumberSequenceText.TryParseNumberText(text, 0, max, out next)) return false;
            value = next[0].Value;
        }
        else
        {
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) || !float.IsFinite(value)) return false;
            value = Math.Clamp(value, emitter ? .1f : 0f, max);
            next = [];
        }
        if (scalar == value && points.SequenceEqual(next)) return true;
        if (emitter)
        {
            node.SizeSequence = next;
            node.EffectSize = value;
        }
        else
        {
            node.TrailWidthSequence = next;
            node.TrailWidth = value;
        }
        changed = true;
        return true;
    }
}
