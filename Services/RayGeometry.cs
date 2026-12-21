using System.Numerics;

namespace BullerStudio.Services;

internal readonly record struct RayGeometry(Vector3 Origin, Vector3 Direction)
{
    internal RayGeometry Unit
    {
        get
        {
            var length = Math.Sqrt(Dot(Direction, Direction));
            return length == 0 ? this : new RayGeometry(Origin, new Vector3(
                (float)(Direction.X / length), (float)(Direction.Y / length), (float)(Direction.Z / length)));
        }
    }

    private (double X, double Y, double Z) Project(Vector3 point)
    {
        var denominator = Dot(Direction, Direction);
        var t = denominator == 0 ? 0 : Math.Max(0, (((double)point.X - Origin.X) * Direction.X
            + ((double)point.Y - Origin.Y) * Direction.Y + ((double)point.Z - Origin.Z) * Direction.Z) / denominator);
        return (Origin.X + t * Direction.X, Origin.Y + t * Direction.Y, Origin.Z + t * Direction.Z);
    }

    internal Vector3 ClosestPoint(Vector3 point)
    {
        var (x, y, z) = Project(point);
        return new Vector3(Saturate(x), Saturate(y), Saturate(z));
    }

    internal double Distance(Vector3 point)
    {
        var (x, y, z) = Project(point);
        x -= point.X;
        y -= point.Y;
        z -= point.Z;
        return Math.Sqrt(x * x + y * y + z * z);
    }

    private static double Dot(Vector3 a, Vector3 b) =>
        (double)a.X * b.X + (double)a.Y * b.Y + (double)a.Z * b.Z;

    private static float Saturate(double value) => (float)Math.Clamp(value, -float.MaxValue, float.MaxValue);
}
