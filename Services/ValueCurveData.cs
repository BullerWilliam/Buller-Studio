using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class ValueCurveData
{
    internal const int MaximumKeys = 4096;
    internal static string ValueType(IReadOnlyList<ValueCurveKeyData> keys) => keys.Count == 0 ? "Nil" : keys[0].Value.Type;

    internal static bool IsValidValue(ValueCurveStoredValue? value) => value?.Type switch
    {
        "Number" => double.IsFinite(value.Number),
        "Boolean" => true,
        "String" => value.Text is not null,
        "Vector2" => float.IsFinite(value.X) && float.IsFinite(value.Y),
        "Vector3" or "Color3" => float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z),
        _ => false
    };

    internal static CurveInterpolation EffectiveMode(ValueCurveStoredValue value, CurveInterpolation mode) =>
        value.Type is "Boolean" or "String" ? CurveInterpolation.Constant : mode;

    internal static bool IsValid(ValueCurveKeyData key) => float.IsFinite(key.Time) && IsValidValue(key.Value)
        && Enum.IsDefined(key.Interpolation) && !(key.Value.Type is ("Vector2" or "Vector3" or "Color3") && key.Interpolation == CurveInterpolation.Cubic)
        && (key.LeftTangent is not double left || double.IsFinite(left)) && (key.RightTangent is not double right || double.IsFinite(right));

    internal static ValueCurveKeyData NormalizeKey(ValueCurveKeyData key)
    {
        var mode = EffectiveMode(key.Value, key.Interpolation);
        return key with { Interpolation = mode, RightTangent = mode == CurveInterpolation.Cubic ? key.RightTangent : null };
    }

    internal static List<ValueCurveKeyData> Normalize(IEnumerable<ValueCurveKeyData> keys)
    {
        var valid = keys.Where(IsValid).Take(MaximumKeys).ToList();
        if (valid.Count == 0) return [];
        var type = valid[0].Value.Type;
        return valid.Where(key => key.Value.Type == type).OrderBy(key => key.Time).DistinctBy(key => key.Time).Select(NormalizeKey).ToList();
    }

    internal static int LowerBound(IReadOnlyList<ValueCurveKeyData> keys, double time)
    {
        var low = 0;
        var high = keys.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (keys[middle].Time < time) low = middle + 1; else high = middle;
        }
        return low;
    }

    internal static (int Before, int After) Bracket(IReadOnlyList<ValueCurveKeyData> keys, double time)
    {
        if (keys.Count == 0 || !double.IsFinite(time)) return (0, 0);
        time = Math.Clamp(time, Math.Min(0, keys[^1].Time), Math.Max(0, keys[^1].Time));
        var index = LowerBound(keys, time);
        if (index < keys.Count && keys[index].Time == time) return (index + 1, index + 1);
        return (Math.Max(index, 1), Math.Min(index + 1, keys.Count));
    }

    internal static ValueCurveStoredValue? Sample(IReadOnlyList<ValueCurveKeyData> keys, double time)
    {
        if (!double.IsFinite(time) || keys.Count == 0) return null;
        time = Math.Clamp(time, Math.Min(0, keys[^1].Time), Math.Max(0, keys[^1].Time));
        var (before, after) = Bracket(keys, time);
        var left = keys[before - 1];
        if (before == after || left.Interpolation == CurveInterpolation.Constant) return left.Value;
        var right = keys[after - 1];
        var duration = (double)right.Time - left.Time;
        var t = (time - left.Time) / duration;
        double Lerp(double a, double b) => (1 - t) * a + t * b;
        var a = left.Value;
        var b = right.Value;
        if (a.Type == "Number")
        {
            var result = left.Interpolation == CurveInterpolation.Linear ? Lerp(a.Number, b.Number) :
                (2*t*t*t-3*t*t+1)*a.Number + (t*t*t-2*t*t+t)*(left.RightTangent ?? 0)*duration
                + (-2*t*t*t+3*t*t)*b.Number + (t*t*t-t*t)*(right.LeftTangent ?? 0)*duration;
            return double.IsFinite(result) ? a with { Number = result } : null;
        }
        return a with { X = (float)Lerp(a.X,b.X), Y = (float)Lerp(a.Y,b.Y), Z = (float)Lerp(a.Z,b.Z) };
    }
}
