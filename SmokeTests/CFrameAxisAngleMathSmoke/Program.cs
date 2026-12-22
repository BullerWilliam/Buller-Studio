using System.Numerics;
using BullerStudio.Services;

var quarterTurn = Math.PI / 2;
foreach (var scale in new[] { 2f, float.Epsilon, float.MaxValue })
{
    Assert(new Vector3(0, scale, 0), quarterTurn, [0, 0, 1, 0, 1, 0, -1, 0, 0]);
    Assert(new Vector3(0, scale, 0), -quarterTurn, [0, 0, -1, 0, 1, 0, 1, 0, 0]);
}
Assert(new Vector3(1, 2, 3), 0, [1, 0, 0, 0, 1, 0, 0, 0, 1]);
Assert(new Vector3(1, 1, 1), 2 * Math.PI / 3, [0, 0, 1, 1, 0, 0, 0, 1, 0]);
Assert(Vector3.UnitY, 1e30, [-0.9999564608959665f, 0, 0.009331468931175825f, 0, 1, 0, -0.009331468931175825f, 0, -0.9999564608959665f]);

if (CFrameAxisAngle.TryCreate(Vector3.Zero, 1, out _)
    || CFrameAxisAngle.TryCreate(new(float.NaN, 0, 1), 1, out _)
    || CFrameAxisAngle.TryCreate(Vector3.UnitX, double.PositiveInfinity, out _))
    throw new Exception("Invalid axis or angle was accepted.");
Console.WriteLine("CFrame axis-angle portable math passed.");

static void Assert(Vector3 axis, double angle, float[] expected)
{
    if (!CFrameAxisAngle.TryCreate(axis, angle, out var result) || result.Length != 12
        || result.Take(3).Any(n => n != 0))
        throw new Exception("Expected a finite zero-translation CFrame.");
    for (var i = 0; i < expected.Length; i++)
        if (!float.IsFinite(result[i + 3]) || MathF.Abs(result[i + 3] - expected[i]) > .00001f)
            throw new Exception($"Basis entry {i}: expected {expected[i]}, got {result[i + 3]}.");
}
