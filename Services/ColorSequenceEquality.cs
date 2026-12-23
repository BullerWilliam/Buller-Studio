namespace BullerStudio.Services;

internal readonly record struct RepresentedColorKeypoint(float Time, float R, float G, float B);

internal static class ColorSequenceEquality
{
    internal static bool Equal(IReadOnlyList<RepresentedColorKeypoint> left, IReadOnlyList<RepresentedColorKeypoint> right)
    {
        if (left.Count != right.Count) return false;
        for (var index = 0; index < left.Count; index++)
        {
            var a = left[index];
            var b = right[index];
            if (a.Time != b.Time || a.R != b.R || a.G != b.G || a.B != b.B) return false;
        }
        return true;
    }
}
