using System.Globalization;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class ParticleColorSequenceText
{
    public static List<ParticleColorKeypoint> NormalizeColor(IEnumerable<ParticleColorKeypoint>? source)
    {
        if (source is null) return [];
        var points = source.Take(21).ToList();
        if (points.Count is < 2 or > 20 || points[0].Time != 0 || points[^1].Time != 1) return [];
        var result = new List<ParticleColorKeypoint>(points.Count);
        var previous = -1f;
        foreach (var point in points)
        {
            if (!float.IsFinite(point.Time) || point.Time <= previous || point.Time is < 0 or > 1
                || !TryNormalizeHex(point.Value, out var color)) return [];
            result.Add(new ParticleColorKeypoint(point.Time, color));
            previous = point.Time;
        }
        return result;
    }

    public static string FormatColor(IReadOnlyList<ParticleColorKeypoint> points, string fallback) => points.Count < 2
        ? fallback : string.Join(", ", points.Select(point => $"{point.Time.ToString(CultureInfo.InvariantCulture)}:{point.Value}"));

    public static bool TryParseColorText(string text, out List<ParticleColorKeypoint> points)
    {
        points = [];
        var parsed = new List<ParticleColorKeypoint>();
        foreach (var token in text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = token.IndexOf(':');
            if (separator < 0 || !float.TryParse(token[..separator], NumberStyles.Float, CultureInfo.InvariantCulture, out var time)) return false;
            parsed.Add(new ParticleColorKeypoint(time, token[(separator + 1)..].Trim()));
        }
        points = NormalizeColor(parsed);
        return points.Count > 0;
    }

    public static bool TryNormalizeHex(string? value, out string color)
    {
        color = string.Empty;
        if (value is null || value.Length != 7 || value[0] != '#'
            || !uint.TryParse(value.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb)) return false;
        color = $"#{rgb:X6}";
        return true;
    }
}
