using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;

var curve = new RotationCurveSampler();
Check(curve.Sample(0, out var empty) == RotationSampleStatus.Success && empty == Quaternion.Identity, "empty identity");
Check(curve.Sample(double.NaN, out _) == RotationSampleStatus.InvalidTime, "invalid time");
var end = new Quaternion(0, 0, MathF.Sqrt(3) / 2, .5f);
Check(curve.TryInsert(new(2, end), out var added, out var index) && added && index == 1, "initial insertion");
Check(curve.TryInsert(new(0, Quaternion.Identity, CurveInterpolation.Linear), out added, out index)
    && added && index == 1, "sorted insertion");
Check(curve.Sample(1, out var middle) == RotationSampleStatus.Success
    && Vector3.Distance(Vector3.Transform(Vector3.UnitX, middle), new(.5f, MathF.Sqrt(3) / 2, 0)) < .00001f, "60-degree midpoint");
var copy = curve.GetKeys();
copy[0] = new(50, end);
Check(curve.GetKeys()[0].Time == 0, "copied keys");
Check(curve.TryInsert(new(2, Quaternion.Negate(end)), out added, out index) && !added && index == 2,
    "same-time replacement");
Check(curve.Sample(1, out var same) == RotationSampleStatus.Success
    && Vector3.Distance(Vector3.Transform(Vector3.UnitX, same), new(.5f, MathF.Sqrt(3) / 2, 0)) < .00001f,
    "quaternion sign equivalence");
Check(curve.TryInsert(new(0, Quaternion.Identity, CurveInterpolation.Constant), out _, out _)
    && curve.Sample(1, out var held) == RotationSampleStatus.Success && held == Quaternion.Identity, "constant");
Check(curve.TryInsert(new(0, Quaternion.Identity), out _, out _)
    && curve.Sample(1, out _) == RotationSampleStatus.UnsupportedCubic
    && curve.Sample(0, out var exact) == RotationSampleStatus.Success && exact == Quaternion.Identity, "cubic metadata and exact key");
Check(!curve.TryInsert(new(4, default), out _, out _)
    && !curve.TryInsert(new(4, new Quaternion(float.NaN, 0, 0, 1)), out _, out _)
    && !curve.TryInsert(new(float.PositiveInfinity, Quaternion.Identity), out _, out _), "malformed keys rejected");
var extreme = new RotationCurveSampler();
Check(extreme.TryInsert(new(0, new Quaternion(0, 0, 0, float.Epsilon)), out _, out _)
    && extreme.TryInsert(new(1, new Quaternion(0, 0, 0, float.MaxValue)), out _, out _)
    && extreme.GetKeys().All(key => key.Rotation == Quaternion.Identity), "finite normalization at both extremes");
var bounded = new RotationCurveSampler();
for (int i = 0; i < RotationCurveSampler.MaximumKeys; i++)
    Check(bounded.TryInsert(new(i, Quaternion.Identity), out _, out _), "capacity insertion");
Check(!bounded.TryInsert(new(-1, Quaternion.Identity), out _, out _)
    && bounded.TryInsert(new(0, end), out added, out index) && !added && index == 1, "bounded but replacement permitted");
var stored = RotationCurveProjectData.Normalize([
    new(2, 0, 0, 0, 2, CurveInterpolation.Cubic),
    new(1, 0, 0, 0, 0, CurveInterpolation.Linear),
    new(0, 0, 0, MathF.Sqrt(3), 1, CurveInterpolation.Linear),
    new(2, 0, 0, 1, 0, CurveInterpolation.Constant)
]);
Check(stored.Count == 2 && stored[0].Time == 0 && stored[0].Z > .8f
    && stored[1] == new RotationCurveKeyData(2, 0, 0, 0, 1, CurveInterpolation.Cubic),
    "bounded normalized sorted saved rows and stable duplicate removal");
var text = System.Text.Json.JsonSerializer.Serialize(stored);
var savedCopy = System.Text.Json.JsonSerializer.Deserialize<List<RotationCurveKeyData>>(text)!;
Check(savedCopy.SequenceEqual(stored) && !ReferenceEquals(savedCopy, stored), "JSON payload round-trip and independent list");
savedCopy[0] = new(0, 0, 0, 0, 1, CurveInterpolation.Constant);
Check(stored[0].Z > .8f, "record copy cannot mutate source");
var tangentRows = RotationCurveProjectData.Normalize([
    new(0, 0, 0, 0, 1, CurveInterpolation.Cubic, LeftTangent: -1, RightTangent: 3),
    new(1, 0, 0, 0, 1, CurveInterpolation.Linear, LeftTangent: 2, RightTangent: 9),
    new(2, 0, 0, 0, 1, CurveInterpolation.Cubic, LeftTangent: float.NaN)
]);
var tangentCopy = System.Text.Json.JsonSerializer.Deserialize<List<RotationCurveKeyData>>(
    System.Text.Json.JsonSerializer.Serialize(tangentRows))!;
Check(tangentCopy is [{ LeftTangent: -1, RightTangent: 3 }, { LeftTangent: 2, RightTangent: null }],
    "tangents round-trip, redundant right clears, nonfinite row rejected");
var oldTangent = System.Text.Json.JsonSerializer.Deserialize<RotationCurveKeyData>(
    """{"Time":0,"X":0,"Y":0,"Z":0,"W":1,"Interpolation":2}""");
Check(oldTangent.LeftTangent is null && oldTangent.RightTangent is null, "old saved keys default to unset tangents");
Console.WriteLine("RotationCurve portable phase 1 passed.");

static void Check(bool success, string scenario)
{
    if (!success) throw new Exception($"RotationCurve failed: {scenario}.");
}
