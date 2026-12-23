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

    internal static bool TryBetween(Vector3 from, Vector3 to, out float[] components)
    {
        components = [];
        if (!float.IsFinite(from.X) || !float.IsFinite(from.Y) || !float.IsFinite(from.Z)
            || !float.IsFinite(to.X) || !float.IsFinite(to.Y) || !float.IsFinite(to.Z)
            || from == Vector3.Zero || to == Vector3.Zero) return false;
        var x = (double)from.Y * to.Z - (double)from.Z * to.Y;
        var y = (double)from.Z * to.X - (double)from.X * to.Z;
        var z = (double)from.X * to.Y - (double)from.Y * to.X;
        var length = Math.Sqrt(x * x + y * y + z * z);
        var dot = (double)from.X * to.X + (double)from.Y * to.Y + (double)from.Z * to.Z;
        if (length == 0)
        {
            if (dot > 0) return TryCreate(Vector3.UnitX, 0, out components);
            var fallback = MathF.Abs(from.X) <= MathF.Abs(from.Y) && MathF.Abs(from.X) <= MathF.Abs(from.Z)
                ? Vector3.UnitX : MathF.Abs(from.Y) <= MathF.Abs(from.Z) ? Vector3.UnitY : Vector3.UnitZ;
            return TryCreate(Vector3.Cross(from, fallback), Math.PI, out components);
        }
        return TryCreate(new Vector3((float)(x / length), (float)(y / length), (float)(z / length)),
            Math.Atan2(length, dot), out components);
    }

    internal static bool TryAngleBetween(float[] from, float[] to, out double radians)
    {
        radians = 0;
        if (!CFrameDirection.IsRigid(from) || !CFrameDirection.IsRigid(to)) return false;
        double M(int row, int column) =>
            (double)from[3 + row] * to[3 + column] +
            (double)from[6 + row] * to[6 + column] +
            (double)from[9 + row] * to[9 + column];
        var x = M(2, 1) - M(1, 2);
        var y = M(0, 2) - M(2, 0);
        var z = M(1, 0) - M(0, 1);
        var sine = Math.Sqrt(x * x + y * y + z * z) / 2;
        var cosine = (M(0, 0) + M(1, 1) + M(2, 2) - 1) / 2;
        radians = Math.Atan2(sine, Math.Clamp(cosine, -1, 1));
        return true;
    }

    internal static bool TryDecompose(float[] components, out Vector3 axis, out double radians)
    {
        axis = Vector3.UnitX;
        radians = 0;
        if (!CFrameDirection.IsRigid(components)) return false;
        var q = Quaternion.CreateFromRotationMatrix(new Matrix4x4(
            components[3], components[6], components[9], 0,
            components[4], components[7], components[10], 0,
            components[5], components[8], components[11], 0, 0, 0, 0, 1));
        var x = (double)q.X;
        var y = (double)q.Y;
        var z = (double)q.Z;
        var vectorLength = Math.Sqrt(x * x + y * y + z * z);
        if (vectorLength == 0) return true;
        var sign = q.W < 0 ? -1 : 1;
        axis = new Vector3((float)(sign * x / vectorLength), (float)(sign * y / vectorLength), (float)(sign * z / vectorLength));
        radians = 2 * Math.Atan2(vectorLength, Math.Abs((double)q.W));
        return true;
    }
}
