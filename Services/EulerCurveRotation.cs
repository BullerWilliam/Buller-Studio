using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class EulerCurveRotation
{
    internal static bool TryCompose(double x, double y, double z, CurveRotationOrder order, out float[] frame)
    {
        frame = [];
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(z) || !Enum.IsDefined(order)) return false;
        frame = Compose(x, y, z, order);
        return true;
    }

    internal static bool TryQuaternion(double x, double y, double z, double qx, double qy, double qz, double qw, out float[] frame)
    {
        frame = [];
        if (!float.IsFinite((float)x) || !float.IsFinite((float)y) || !float.IsFinite((float)z)
            || !double.IsFinite(qx) || !double.IsFinite(qy) || !double.IsFinite(qz) || !double.IsFinite(qw)) return false;
        var scale = Math.Max(Math.Max(Math.Abs(qx), Math.Abs(qy)), Math.Max(Math.Abs(qz), Math.Abs(qw)));
        if (scale == 0) return false;
        qx /= scale; qy /= scale; qz /= scale; qw /= scale;
        var length = Math.Sqrt(qx * qx + qy * qy + qz * qz + qw * qw);
        qx /= length; qy /= length; qz /= length; qw /= length;
        frame = [(float)x, (float)y, (float)z,
            (float)(1 - 2 * (qy * qy + qz * qz)), (float)(2 * (qx * qy - qz * qw)), (float)(2 * (qx * qz + qy * qw)),
            (float)(2 * (qx * qy + qz * qw)), (float)(1 - 2 * (qx * qx + qz * qz)), (float)(2 * (qy * qz - qx * qw)),
            (float)(2 * (qx * qz - qy * qw)), (float)(2 * (qy * qz + qx * qw)), (float)(1 - 2 * (qx * qx + qy * qy))];
        return true;
    }

    internal static float[] Compose(double x, double y, double z, CurveRotationOrder order)
    {
        static float Radians(double angle) => double.IsFinite(angle)
            ? (float)Math.IEEERemainder(angle, Math.Tau) : 0;
        var rx = Matrix4x4.CreateRotationX(Radians(x));
        var ry = Matrix4x4.CreateRotationY(Radians(y));
        var rz = Matrix4x4.CreateRotationZ(Radians(z));
        var rows = order switch
        {
            CurveRotationOrder.XZY => ry * rz * rx,
            CurveRotationOrder.YZX => rx * rz * ry,
            CurveRotationOrder.YXZ => rz * rx * ry,
            CurveRotationOrder.ZXY => ry * rx * rz,
            CurveRotationOrder.ZYX => rx * ry * rz,
            _ => rz * ry * rx
        };
        return [0, 0, 0, rows.M11, rows.M21, rows.M31, rows.M12, rows.M22, rows.M32, rows.M13, rows.M23, rows.M33];
    }
}
