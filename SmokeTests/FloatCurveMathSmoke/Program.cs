using BullerStudio.Models;
using BullerStudio.Services;

var keys = FloatCurveEvaluator.Normalize([
    new(4, 20, CurveInterpolation.Linear),
    new(0, 0, CurveInterpolation.Constant),
    new(2, 10, CurveInterpolation.Linear),
    new(2, 40, CurveInterpolation.Linear),
    new(float.NaN, 0, CurveInterpolation.Cubic)
]);
Check(keys.Count == 3 && keys[1].Value == 10, "stable normalization");
Check(FloatCurveEvaluator.Bracket([], 0) == (0, 0)
    && FloatCurveEvaluator.Bracket(keys, -1) == (1, 1)
    && FloatCurveEvaluator.Bracket(keys, 2) == (2, 2)
    && FloatCurveEvaluator.Bracket(keys, 3) == (2, 3)
    && FloatCurveEvaluator.Bracket(keys, 8) == (3, 3), "one-based brackets");
Check(FloatCurveEvaluator.Sample(keys, 1) == 0 && FloatCurveEvaluator.Sample(keys, 3) == 15
    && FloatCurveEvaluator.Sample(keys, -1) == 0 && FloatCurveEvaluator.Sample(keys, 8) == 20
    && FloatCurveEvaluator.Sample([], 6) is null && FloatCurveEvaluator.Sample(keys, double.NaN) is null, "sampling rules");
Check(FloatCurveEvaluator.Insert(keys, new(2, 12, CurveInterpolation.Linear)) == (false, 2)
    && FloatCurveEvaluator.Insert(keys, new(3, 16, CurveInterpolation.Linear)) == (true, 3)
    && FloatCurveEvaluator.Remove(keys, 3, 8) == 2, "mutation");
Check(FloatCurveEvaluator.Sample([new(0, 0, CurveInterpolation.Cubic, RightTangent: 8),
    new(2, 4, CurveInterpolation.Linear, LeftTangent: 0)], 1) == 4, "scaled cubic Hermite tangents");
Check(FloatCurveEvaluator.Sample([new(0, 0, CurveInterpolation.Cubic), new(1, 1, CurveInterpolation.Cubic)], .25) == .15625,
    "default cubic zero tangents");
var full = FloatCurveEvaluator.Normalize(Enumerable.Range(0, FloatCurveEvaluator.MaximumKeys + 1)
    .Select(i => new FloatCurveKeyData(i, 0, CurveInterpolation.Linear, RightTangent: 12)));
Check(full.Count == FloatCurveEvaluator.MaximumKeys && full[0].RightTangent is null
    && FloatCurveEvaluator.Insert(full, new(-1, 0, CurveInterpolation.Linear)) == (false, -1),
    "bounded key count and unused tangent");
var repeated = Enumerable.Repeat(
    new FloatCurveKeyData(2, 9, CurveInterpolation.Cubic), FloatCurveEvaluator.MaximumKeys)
    .Append(new FloatCurveKeyData(0, 10, CurveInterpolation.Linear));
var recovered = FloatCurveEvaluator.Normalize(repeated);
Check(recovered.Count == 1 && recovered[0].Time == 2, "valid candidate rows are bounded before deduplication");
Console.WriteLine("FloatCurve math passed.");

static void Check(bool success, string scenario)
{
    if (!success) throw new Exception($"FloatCurve failed: {scenario}.");
}
