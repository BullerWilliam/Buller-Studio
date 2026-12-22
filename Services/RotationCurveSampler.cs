using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal readonly record struct RotationSampleKey(float Time, Quaternion Rotation, CurveInterpolation Interpolation = CurveInterpolation.Cubic,
    float? LeftTangent = null, float? RightTangent = null);
internal enum RotationSampleStatus { Success, InvalidTime, UnsupportedCubic }

internal sealed class RotationCurveSampler
{
    internal const int MaximumKeys = 4096;
    private readonly List<RotationSampleKey> keys = [];

    internal RotationSampleKey[] GetKeys() => keys.ToArray();

    internal bool TryInsert(RotationSampleKey key, out bool added, out int index)
    {
        added = false;
        index = 0;
        if (!float.IsFinite(key.Time) || !Enum.IsDefined(key.Interpolation)
            || key.LeftTangent is float left && !float.IsFinite(left)
            || key.RightTangent is float right && !float.IsFinite(right)
            || !TryNormalize(key.Rotation, out var normalized)) return false;
        int offset = LowerBound(key.Time);
        bool insert = offset == keys.Count || keys[offset].Time != key.Time;
        if (insert && keys.Count == MaximumKeys) return false;
        key = key with { Rotation = normalized, RightTangent = key.Interpolation == CurveInterpolation.Cubic ? key.RightTangent : null };
        if (insert) keys.Insert(offset, key);
        else keys[offset] = key;
        added = insert;
        index = offset + 1;
        return true;
    }

    internal RotationSampleStatus Sample(double time, out Quaternion value)
    {
        value = Quaternion.Identity;
        if (!double.IsFinite(time)) return RotationSampleStatus.InvalidTime;
        if (keys.Count == 0) return RotationSampleStatus.Success;
        int index = LowerBound(time);
        if (index == 0) value = keys[0].Rotation;
        else if (index == keys.Count) value = keys[^1].Rotation;
        else if (keys[index].Time == time) value = keys[index].Rotation;
        else
        {
            var left = keys[index - 1];
            var right = keys[index];
            if (left.Interpolation == CurveInterpolation.Cubic) return RotationSampleStatus.UnsupportedCubic;
            if (left.Interpolation == CurveInterpolation.Constant) value = left.Rotation;
            else
            {
                var alpha = (float)((time - left.Time) / ((double)right.Time - left.Time));
                var sampled = Quaternion.Slerp(left.Rotation, right.Rotation, alpha);
                if (!TryNormalize(sampled, out value)) return RotationSampleStatus.InvalidTime;
            }
        }
        return RotationSampleStatus.Success;
    }

    private int LowerBound(double time)
    {
        int start = 0, end = keys.Count;
        while (start < end)
        {
            int middle = start + (end - start) / 2;
            if (keys[middle].Time < time) start = middle + 1;
            else end = middle;
        }
        return start;
    }

    private static bool TryNormalize(Quaternion rotation, out Quaternion result)
    {
        result = Quaternion.Identity;
        double scale = Math.Max(Math.Abs((double)rotation.X), Math.Max(Math.Abs((double)rotation.Y),
            Math.Max(Math.Abs((double)rotation.Z), Math.Abs((double)rotation.W))));
        if (!double.IsFinite(scale) || scale == 0) return false;
        double x = rotation.X / scale, y = rotation.Y / scale, z = rotation.Z / scale, w = rotation.W / scale;
        double length = Math.Sqrt(x * x + y * y + z * z + w * w);
        result = new Quaternion((float)(x / length), (float)(y / length), (float)(z / length), (float)(w / length));
        return true;
    }
}
