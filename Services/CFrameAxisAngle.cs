using System.Numerics;

namespace BullerStudio.Services;

internal static class CFrameAxisAngle
{
    internal static bool TryCreate(Vector3 axis, double radians, out float[] components)
    {
        components = [];
        var scale = Math.Max(Math.Abs((double)axis.X), Math.Max(Math.Abs((double)axis.Y), Math.Abs((double)axis.Z)));
        if (!double.IsFinite(scale) || scale == 0 || !double.IsFinite(radians)) return false;
        var x = axis.X / scale;
        var y = axis.Y / scale;
        var z = axis.Z / scale;
        var magnitude = Math.Sqrt(x * x + y * y + z * z);
        x /= magnitude;
        y /= magnitude;
        z /= magnitude;
        var sine = Math.Sin(radians);
        var cosine = Math.Cos(radians);
        var t = 1 - cosine;
        components =
        [
            0, 0, 0,
            (float)(cosine + x * x * t), (float)(x * y * t - z * sine), (float)(x * z * t + y * sine),
            (float)(y * x * t + z * sine), (float)(cosine + y * y * t), (float)(y * z * t - x * sine),
            (float)(z * x * t - y * sine), (float)(z * y * t + x * sine), (float)(cosine + z * z * t)
        ];
        return true;
    }
}
