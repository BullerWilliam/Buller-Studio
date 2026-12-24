namespace BullerStudio.Services;

internal static class VectorGeometry
{
    internal static double Magnitude(float[] vector)
        => Math.Sqrt(vector.Sum(component => (double)component * component));

    internal static float[] Unit(float[] vector)
    {
        var magnitude = Magnitude(vector);
        return magnitude == 0 ? new float[vector.Length] : vector.Select(component => (float)(component / magnitude)).ToArray();
    }

    internal static bool TryLerp(float[] first, float[] second, double alpha, out float[] result)
    {
        result = [];
        if (first.Length != second.Length || first.Length is not (2 or 3) ||
            !first.All(float.IsFinite) || !second.All(float.IsFinite) ||
            !double.IsFinite(alpha) || Math.Abs(alpha) > float.MaxValue) return false;
        var values = new float[first.Length];
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = alpha == 0 ? first[i] : alpha == 1 ? second[i]
                : (float)(first[i] + ((double)second[i] - first[i]) * alpha);
            if (!float.IsFinite(values[i])) return false;
        }
        result = values;
        return true;
    }

    internal static float[] Extremum(float[] initial, IEnumerable<float[]> others, Func<float, float, float> operation)
    {
        var result = (float[])initial.Clone();
        foreach (var other in others)
            for (var index = 0; index < result.Length; index++)
                result[index] = operation(result[index], other[index]);
        return result;
    }

    internal static double Angle2(float[] first, float[] second, bool signed)
    {
        if (first.All(value => value == 0) || second.All(value => value == 0)) return 0;
        var cross = (double)first[0] * second[1] - (double)first[1] * second[0];
        var dot = (double)first[0] * second[0] + (double)first[1] * second[1];
        return Math.Atan2(signed ? cross : Math.Abs(cross), dot);
    }

    internal static double Angle3(float[] first, float[] second, float[]? axis)
    {
        if (first.All(value => value == 0) || second.All(value => value == 0)) return 0;
        var crossX = (double)first[1] * second[2] - (double)first[2] * second[1];
        var crossY = (double)first[2] * second[0] - (double)first[0] * second[2];
        var crossZ = (double)first[0] * second[1] - (double)first[1] * second[0];
        var crossMagnitude = Math.Sqrt(crossX * crossX + crossY * crossY + crossZ * crossZ);
        var dot = (double)first[0] * second[0] + (double)first[1] * second[1] + (double)first[2] * second[2];
        var angle = Math.Atan2(crossMagnitude, dot);
        return axis is not null && crossX * axis[0] + crossY * axis[1] + crossZ * axis[2] < 0 ? -angle : angle;
    }
}
