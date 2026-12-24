namespace BullerStudio.Services;

internal static class CFrameOrthonormalization
{
    private readonly record struct Axis(double X, double Y, double Z)
    {
        internal double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
        internal Axis Cross(Axis other) => new(Y * other.Z - Z * other.Y, Z * other.X - X * other.Z, X * other.Y - Y * other.X);
        internal double Dot(Axis other) => X * other.X + Y * other.Y + Z * other.Z;
        internal Axis Divide(double length) => new(X / length, Y / length, Z / length);
    }

    internal static bool TryNormalize(float[] frame, out float[] result)
    {
        result = [];
        if (frame.Length != 12 || !frame.All(float.IsFinite)) return false;
        var right = new Axis(frame[3], frame[6], frame[9]);
        var up = new Axis(frame[4], frame[7], frame[10]);
        var back = new Axis(frame[5], frame[8], frame[11]);
        double rightLength = right.Length, upLength = up.Length, backLength = back.Length;
        if (!(rightLength > 0) || !(upLength > 0) || !(backLength > 0)) return false;
        right = right.Divide(rightLength);
        up = up.Divide(upLength);
        back = back.Divide(backLength);
        var cross = right.Cross(up);
        double crossLength = cross.Length;
        if (crossLength < 1e-8) return false;
        var correctedBack = cross.Divide(crossLength);
        if (correctedBack.Dot(back) < 1e-8) return false;
        var correctedUp = correctedBack.Cross(right);
        float[] normalized = [frame[0], frame[1], frame[2],
            (float)right.X, (float)correctedUp.X, (float)correctedBack.X,
            (float)right.Y, (float)correctedUp.Y, (float)correctedBack.Y,
            (float)right.Z, (float)correctedUp.Z, (float)correctedBack.Z];
        if (!CFrameDirection.IsRigid(normalized)) return false;
        result = normalized;
        return true;
    }
}
