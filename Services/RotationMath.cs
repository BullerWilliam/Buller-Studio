using System.Numerics;

namespace BullerStudio.Services;

internal static class RotationMath
{
    // Match the scene renderer: local Z, then X, then Y (row-vector order).
    public static Matrix4x4 FromDegrees(float[] degrees)
    {
        var factor = MathF.PI / 180;
        return Matrix4x4.CreateRotationZ(degrees[2] * factor)
            * Matrix4x4.CreateRotationX(degrees[0] * factor)
            * Matrix4x4.CreateRotationY(degrees[1] * factor);
    }

    public static float[] ToDegrees(Matrix4x4 matrix)
    {
        var cosinePitch = Math.Sqrt((double)matrix.M12 * matrix.M12 + (double)matrix.M22 * matrix.M22);
        var pitch = Math.Atan2(-matrix.M32, cosinePitch);
        var yaw = cosinePitch > .000001
            ? Math.Atan2(matrix.M31, matrix.M33)
            : Math.Atan2(-matrix.M13, matrix.M11);
        var roll = cosinePitch > .000001 ? Math.Atan2(matrix.M12, matrix.M22) : 0;
        var factor = 180 / Math.PI;
        return [(float)(pitch * factor), (float)(yaw * factor), (float)(roll * factor)];
    }
}
