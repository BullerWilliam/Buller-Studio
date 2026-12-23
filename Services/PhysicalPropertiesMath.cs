namespace BullerStudio.Services;

internal static class PhysicalPropertiesMath
{
    internal static bool TryNormalize(ReadOnlySpan<double> input, out float[] values)
    {
        values = [];
        if (input.Length is not (3 or 5 or 6)) return false;
        foreach (var value in input)
            if (!double.IsFinite(value)) return false;
        values = [
            (float)Math.Clamp(input[0], .0001, 100),
            (float)Math.Clamp(input[1], 0, 2),
            (float)Math.Clamp(input[2], 0, 1),
            input.Length >= 5 ? (float)Math.Clamp(input[3], 0, 100) : 1,
            input.Length >= 5 ? (float)Math.Clamp(input[4], 0, 100) : 1,
            input.Length == 6 ? (float)Math.Clamp(input[5], 0, 1) : .5f
        ];
        return true;
    }
}
