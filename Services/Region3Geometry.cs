using System.Numerics;

namespace BullerStudio.Services;

internal readonly record struct Region3Geometry(Vector3 Min, Vector3 Max)
{
    internal bool TryGetProperties(out Vector3 center, out Vector3 size)
    {
        center = new Vector3(
            (float)(((double)Min.X + Max.X) / 2),
            (float)(((double)Min.Y + Max.Y) / 2),
            (float)(((double)Min.Z + Max.Z) / 2));
        size = new Vector3(
            (float)((double)Max.X - Min.X),
            (float)((double)Max.Y - Min.Y),
            (float)((double)Max.Z - Min.Z));
        return IsFinite(center) && IsFinite(size);
    }

    internal bool TryExpand(double resolution, out Region3Geometry expanded)
    {
        expanded = default;
        if (!double.IsFinite(resolution) || resolution <= 0) return false;
        float Floor(float coordinate) => (float)(Math.Floor(coordinate / resolution) * resolution);
        float Ceiling(float coordinate) => (float)(Math.Ceiling(coordinate / resolution) * resolution);
        var min = new Vector3(Floor(Min.X), Floor(Min.Y), Floor(Min.Z));
        var max = new Vector3(Ceiling(Max.X), Ceiling(Max.Y), Ceiling(Max.Z));
        expanded = new(min, max);
        return IsFinite(min) && IsFinite(max) && expanded.TryGetProperties(out _, out _);
    }

    private static bool IsFinite(Vector3 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
}
