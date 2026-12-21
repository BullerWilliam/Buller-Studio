using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class EulerCurveRotation
{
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
