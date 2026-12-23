using System.Numerics;

namespace BullerStudio.Services;

internal static class LightingSolarPath
{
    internal static (double X, double Y, double Z) TowardSun(float clockTime)
    {
        var phase = (LightingClock.Hours(clockTime) - 6) * Math.PI / 12;
        return (Math.Cos(phase), Math.Sin(phase), .45);
    }

    internal static Vector3 Direction(float clockTime)
    {
        var sun = TowardSun(clockTime);
        return Vector3.Normalize(new Vector3((float)sun.X, (float)sun.Y, (float)sun.Z));
    }
}
