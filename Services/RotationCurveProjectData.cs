using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class RotationCurveProjectData
{
    internal static List<RotationCurveKeyData> Normalize(IEnumerable<RotationCurveKeyData> rows)
    {
        var sampler = new RotationCurveSampler();
        var times = new HashSet<float>();
        foreach (var row in rows.Take(RotationCurveSampler.MaximumKeys))
        {
            if (times.Contains(row.Time)) continue;
            if (sampler.TryInsert(new RotationSampleKey(row.Time, new Quaternion(row.X, row.Y, row.Z, row.W),
                    row.Interpolation, row.LeftTangent, row.RightTangent), out _, out _))
                times.Add(row.Time);
        }
        return sampler.GetKeys().Select(key => new RotationCurveKeyData(key.Time, key.Rotation.X, key.Rotation.Y,
            key.Rotation.Z, key.Rotation.W, key.Interpolation, key.LeftTangent, key.RightTangent)).ToList();
    }
}
