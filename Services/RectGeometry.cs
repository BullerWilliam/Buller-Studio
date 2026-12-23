namespace BullerStudio.Services;

internal static class RectGeometry
{
    internal static bool TryCreate(ReadOnlySpan<double> coordinates, out float[] bounds)
    {
        bounds = [];
        if (coordinates.Length != 4) return false;
        var values = new float[4];
        for (var index = 0; index < values.Length; index++)
        {
            values[index] = (float)coordinates[index];
            if (!float.IsFinite(values[index])) return false;
        }
        values[2] = Math.Max(values[0], values[2]);
        values[3] = Math.Max(values[1], values[3]);
        bounds = values;
        return true;
    }

    internal static double Width(ReadOnlySpan<float> bounds) => Math.Max(0, (double)bounds[2] - bounds[0]);
    internal static double Height(ReadOnlySpan<float> bounds) => Math.Max(0, (double)bounds[3] - bounds[1]);
}
