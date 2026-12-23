namespace BullerStudio.Services;

internal static class ComponentEquality
{
    internal static bool Equal(ReadOnlySpan<float> left, ReadOnlySpan<float> right)
    {
        if (left.Length is not (2 or 4) || left.Length != right.Length) return false;
        for (var index = 0; index < left.Length; index++)
            if (!float.IsFinite(left[index]) || left[index] != right[index]) return false;
        return true;
    }
}
