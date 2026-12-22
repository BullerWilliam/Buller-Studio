using System.Globalization;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class ParticleNumberSequenceText
{
    public static List<ParticleNumberKeypoint> NormalizeNumber(IEnumerable<ParticleNumberKeypoint>? source, float minimum, float maximum)
    {
        if (source is null) return [];
        var points = source.Take(21).ToList();
        if (points.Count is < 2 or > 20 || points[0].Time != 0 || points[^1].Time != 1) return [];
        var result = new List<ParticleNumberKeypoint>(points.Count);
        var previous = -1f;
        foreach (var point in points)
        {
            if (!float.IsFinite(point.Time) || !float.IsFinite(point.Value) || !float.IsFinite(point.Envelope)
                || point.Time <= previous || point.Time is < 0 or > 1 || point.Envelope < 0) return [];
            result.Add(new ParticleNumberKeypoint(point.Time, Math.Clamp(point.Value, minimum, maximum),
                Math.Clamp(point.Envelope, 0, maximum - minimum)));
            previous = point.Time;
        }
        return result;
    }

    public static string FormatNumber(IReadOnlyList<ParticleNumberKeypoint> points, float fallback) => points.Count < 2
        ? fallback.ToString(CultureInfo.InvariantCulture)
        : string.Join(", ", points.Select(point => $"{point.Time.ToString(CultureInfo.InvariantCulture)}:{point.Value.ToString(CultureInfo.InvariantCulture)}"
            + (point.Envelope > 0 ? $":{point.Envelope.ToString(CultureInfo.InvariantCulture)}" : string.Empty)));

    public static bool TryParseNumberText(string text, float minimum, float maximum, out List<ParticleNumberKeypoint> points)
    {
        points = [];
        var parsed = new List<ParticleNumberKeypoint>();
        foreach (var token in text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var fields = token.Split(':', StringSplitOptions.TrimEntries);
            if (fields.Length is < 2 or > 3
                || !float.TryParse(fields[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var time)
                || !float.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) return false;
            var envelope = 0f;
            if (fields.Length == 3 && !float.TryParse(fields[2], NumberStyles.Float, CultureInfo.InvariantCulture, out envelope)) return false;
            parsed.Add(new ParticleNumberKeypoint(time, value, envelope));
        }
        points = NormalizeNumber(parsed, minimum, maximum);
        return points.Count > 0;
    }

}
