using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class FloatCurveEvaluator
{
    internal const int MaximumKeys = 4096;

    internal static bool IsValid(FloatCurveKeyData key) =>
        float.IsFinite(key.Time) && float.IsFinite(key.Value) && Enum.IsDefined(key.Interpolation)
        && (key.LeftTangent is not float left || float.IsFinite(left))
        && (key.RightTangent is not float right || float.IsFinite(right));

    internal static List<FloatCurveKeyData> Normalize(IEnumerable<FloatCurveKeyData> keys) =>
        keys.Where(IsValid).Take(MaximumKeys).OrderBy(key => key.Time).DistinctBy(key => key.Time)
            .Select(ClearUnusedTangent).ToList();

    internal static (bool Added, int Index) Insert(List<FloatCurveKeyData> keys, FloatCurveKeyData key)
    {
        if (!IsValid(key)) return (false, -1);
        var index = LowerBound(keys, key.Time);
        var added = index == keys.Count || keys[index].Time != key.Time;
        if (added && keys.Count >= MaximumKeys) return (false, -1);
        if (added) keys.Insert(index, ClearUnusedTangent(key));
        else keys[index] = ClearUnusedTangent(key);
        return (added, index + 1);
    }

    internal static int Remove(List<FloatCurveKeyData> keys, int index, int count)
    {
        if (index < 1 || index > keys.Count || count < 1) return 0;
        var removal = Math.Min(count, keys.Count - index + 1);
        keys.RemoveRange(index - 1, removal);
        return removal;
    }

    internal static (int Before, int After) Bracket(IReadOnlyList<FloatCurveKeyData> keys, double time)
    {
        if (keys.Count == 0 || !double.IsFinite(time)) return (0, 0);
        var upper = LowerBound(keys, time);
        if (upper < keys.Count && keys[upper].Time == time) return (upper + 1, upper + 1);
        return (Math.Max(upper, 1), Math.Min(upper + 1, keys.Count));
    }

    internal static double? Sample(IReadOnlyList<FloatCurveKeyData> keys, double time)
    {
        var (before, after) = Bracket(keys, time);
        if (before == 0) return null;
        var left = keys[before - 1];
        if (before == after || left.Interpolation == CurveInterpolation.Constant) return left.Value;
        var right = keys[after - 1];
        var duration = (double)right.Time - left.Time;
        var t = (time - left.Time) / duration;
        if (left.Interpolation == CurveInterpolation.Linear) return left.Value + t * ((double)right.Value - left.Value);
        var t2 = t * t;
        var t3 = t2 * t;
        return (2 * t3 - 3 * t2 + 1) * left.Value + (t3 - 2 * t2 + t) * (left.RightTangent ?? 0) * duration
            + (-2 * t3 + 3 * t2) * right.Value + (t3 - t2) * (right.LeftTangent ?? 0) * duration;
    }

    private static FloatCurveKeyData ClearUnusedTangent(FloatCurveKeyData key) =>
        key.Interpolation == CurveInterpolation.Cubic ? key : key with { RightTangent = null };

    private static int LowerBound(IReadOnlyList<FloatCurveKeyData> keys, double time)
    {
        var left = 0;
        var right = keys.Count;
        while (left < right)
        {
            var middle = left + (right - left) / 2;
            if (keys[middle].Time < time) left = middle + 1;
            else right = middle;
        }
        return left;
    }
}
