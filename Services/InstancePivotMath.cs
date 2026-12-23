using System.Numerics;

namespace BullerStudio.Services;

internal static class InstancePivotMath
{
    internal static bool TryFrame(float[] position, float[] rotation, out float[] frame)
    {
        frame = [];
        if (position.Length != 3 || rotation.Length != 3 ||
            position.Any(value => !float.IsFinite(value)) || rotation.Any(value => !float.IsFinite(value)))
            return false;
        var matrix = RotationMath.FromDegrees(rotation);
        frame = [position[0], position[1], position[2],
            matrix.M11, matrix.M21, matrix.M31,
            matrix.M12, matrix.M22, matrix.M32,
            matrix.M13, matrix.M23, matrix.M33];
        return frame.All(float.IsFinite);
    }
}
