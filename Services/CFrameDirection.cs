using System.Numerics;

namespace BullerStudio.Services;

internal static class CFrameDirection
{
    internal static bool TryToWorld(float[] frame, Vector3 local, out Vector3 world)
    {
        world = new Vector3(
            (float)((double)frame[3] * local.X + (double)frame[4] * local.Y + (double)frame[5] * local.Z),
            (float)((double)frame[6] * local.X + (double)frame[7] * local.Y + (double)frame[8] * local.Z),
            (float)((double)frame[9] * local.X + (double)frame[10] * local.Y + (double)frame[11] * local.Z));
        return float.IsFinite(world.X) && float.IsFinite(world.Y) && float.IsFinite(world.Z);
    }

    internal static bool TryPointToWorld(float[] frame, Vector3 local, out Vector3 world)
    {
        world = new Vector3(
            (float)((double)frame[3] * local.X + (double)frame[4] * local.Y + (double)frame[5] * local.Z + frame[0]),
            (float)((double)frame[6] * local.X + (double)frame[7] * local.Y + (double)frame[8] * local.Z + frame[1]),
            (float)((double)frame[9] * local.X + (double)frame[10] * local.Y + (double)frame[11] * local.Z + frame[2]));
        return float.IsFinite(world.X) && float.IsFinite(world.Y) && float.IsFinite(world.Z);
    }

    internal static bool IsRigid(float[] frame)
    {
        if (frame.Length != 12 || !frame.All(float.IsFinite)) return false;
        var x = new Vector3(frame[3], frame[6], frame[9]);
        var y = new Vector3(frame[4], frame[7], frame[10]);
        var z = new Vector3(frame[5], frame[8], frame[11]);
        const float epsilon = .00001f;
        return MathF.Abs(x.LengthSquared() - 1) <= epsilon
            && MathF.Abs(y.LengthSquared() - 1) <= epsilon
            && MathF.Abs(z.LengthSquared() - 1) <= epsilon
            && MathF.Abs(Vector3.Dot(x, y)) <= epsilon
            && Vector3.DistanceSquared(Vector3.Cross(x, y), z) <= epsilon * epsilon;
    }

    internal static bool TryToObjectRigid(float[] frame, Vector3 world, bool point, out Vector3 local)
    {
        var x = (double)world.X - (point ? frame[0] : 0);
        var y = (double)world.Y - (point ? frame[1] : 0);
        var z = (double)world.Z - (point ? frame[2] : 0);
        local = new Vector3(
            (float)(frame[3] * x + frame[6] * y + frame[9] * z),
            (float)(frame[4] * x + frame[7] * y + frame[10] * z),
            (float)(frame[5] * x + frame[8] * y + frame[11] * z));
        return float.IsFinite(local.X) && float.IsFinite(local.Y) && float.IsFinite(local.Z);
    }

    internal static bool TryInverse(float[] frame, out float[] inverse)
    {
        inverse = [];
        if (!IsRigid(frame) || !TryToObjectRigid(frame, Vector3.Zero, true, out var position))
            return false;
        inverse = [position.X, position.Y, position.Z,
            frame[3], frame[6], frame[9],
            frame[4], frame[7], frame[10],
            frame[5], frame[8], frame[11]];
        return true;
    }

    internal static bool TryCompose(float[] frame, float[] other, bool objectSpace, out float[] result)
    {
        result = [];
        if (!IsRigid(frame) || !IsRigid(other)) return false;
        var origin = new Vector3(other[0], other[1], other[2]);
        Vector3 position;
        if (!(objectSpace ? TryToObjectRigid(frame, origin, true, out position) : TryPointToWorld(frame, origin, out position)))
            return false;
        float[] composed = [position.X, position.Y, position.Z, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        for (var column = 0; column < 3; column++)
        {
            var axis = new Vector3(other[3 + column], other[6 + column], other[9 + column]);
            Vector3 transformed;
            if (!(objectSpace ? TryToObjectRigid(frame, axis, false, out transformed) : TryToWorld(frame, axis, out transformed)))
                return false;
            composed[3 + column] = transformed.X;
            composed[6 + column] = transformed.Y;
            composed[9 + column] = transformed.Z;
        }
        if (!IsRigid(composed)) return false;
        result = composed;
        return true;
    }

    internal static bool TryLook(Vector3 position, Vector3 targetOrDirection, Vector3 up, bool target, out float[] frame)
    {
        frame = [];
        if (!Finite(position) || !Finite(targetOrDirection) || !Finite(up)) return false;
        static bool Normalize(double x, double y, double z, out Vector3 unit)
        {
            var length = Math.Sqrt(x * x + y * y + z * z);
            if (!(length > 0) || !double.IsFinite(length))
            {
                unit = default;
                return false;
            }
            unit = new((float)(x / length), (float)(y / length), (float)(z / length));
            return true;
        }

        if (!Normalize((double)targetOrDirection.X - (target ? position.X : 0),
                (double)targetOrDirection.Y - (target ? position.Y : 0),
                (double)targetOrDirection.Z - (target ? position.Z : 0), out var forward)
            || !Normalize(up.X, up.Y, up.Z, out var upUnit)) return false;
        var back = -forward;
        var rightCross = Vector3.Cross(upUnit, back);
        if (rightCross.LengthSquared() < 1e-12f)
        {
            var fallback = MathF.Abs(back.X) <= MathF.Abs(back.Y) && MathF.Abs(back.X) <= MathF.Abs(back.Z)
                ? Vector3.UnitX : MathF.Abs(back.Y) <= MathF.Abs(back.Z) ? Vector3.UnitY : Vector3.UnitZ;
            rightCross = Vector3.Cross(fallback, back);
        }
        var right = Vector3.Normalize(rightCross);
        var correctedUp = Vector3.Normalize(Vector3.Cross(back, right));
        return TryFromMatrix(position, right, correctedUp, back, out frame);
    }

    private static bool Finite(Vector3 vector) => float.IsFinite(vector.X) && float.IsFinite(vector.Y) && float.IsFinite(vector.Z);

    internal static bool TryFromMatrix(Vector3 position, Vector3 x, Vector3 y, Vector3? z, out float[] frame)
    {
        if (!z.HasValue)
        {
            var cross = Vector3.Cross(x, y);
            var length = cross.Length();
            if (!(length > 0) || !float.IsFinite(length))
            {
                frame = [];
                return false;
            }
            z = cross / length;
        }
        var third = z.Value;
        frame = [position.X, position.Y, position.Z,
            x.X, y.X, third.X, x.Y, y.Y, third.Y, x.Z, y.Z, third.Z];
        return IsRigid(frame);
    }
}
