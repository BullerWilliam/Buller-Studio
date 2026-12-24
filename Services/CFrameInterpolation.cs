namespace BullerStudio.Services;

internal static class CFrameInterpolation
{
    internal static bool TryLerp(float[] start, float[] goal, double alpha, out float[] result)
    {
        result = [];
        if (!double.IsFinite(alpha) || !CFrameDirection.IsRigid(start) || !CFrameDirection.IsRigid(goal)) return false;
        if (alpha == 0) { result = [.. start]; return true; }
        if (alpha == 1) { result = [.. goal]; return true; }

        float[] fromRotation = [.. start];
        float[] toRotation = [.. goal];
        Array.Clear(fromRotation, 0, 3);
        Array.Clear(toRotation, 0, 3);
        if (!CFrameDirection.TryCompose(fromRotation, toRotation, true, out var relative) ||
            !CFrameAxisAngle.TryDecompose(relative, out var axis, out var angle) ||
            !CFrameAxisAngle.TryCreate(axis, angle * alpha, out var interpolatedRelative) ||
            !CFrameDirection.TryCompose(fromRotation, interpolatedRelative, false, out var frame)) return false;

        for (int i = 0; i < 3; i++)
        {
            double position = start[i] + ((double)goal[i] - start[i]) * alpha;
            if (!double.IsFinite(position) || Math.Abs(position) > float.MaxValue) return false;
            frame[i] = (float)position;
        }
        result = frame;
        return true;
    }
}
