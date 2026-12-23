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
CheckDecomposition([20, -7, 3, 0, 0, 1, 1, 0, 0, 0, 1, 0],
    Vector3.One / MathF.Sqrt(3), 2 * Math.PI / 3);
CheckDecomposition([0, 0, 0, 0, 0, -1, 0, 1, 0, 1, 0, 0], -Vector3.UnitY, Math.PI / 2);
CheckDecomposition([0, 0, 0, -1, 0, 0, 0, 1, 0, 0, 0, -1], Vector3.UnitY, Math.PI);
CheckDecomposition([8, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1], Vector3.UnitX, 0);
CheckDecomposition([0, 0, 0, 1, -1e-20f, 0, 1e-20f, 1, 0, 0, 0, 1], Vector3.UnitZ, 1e-20);
if (CFrameAxisAngle.TryDecompose([], out _, out _)
    || CFrameAxisAngle.TryDecompose([0, 0, 0, 2, 0, 0, 0, 1, 0, 0, 0, 1], out _, out _)
    || CFrameAxisAngle.TryDecompose([0, 0, 0, -1, 0, 0, 0, 1, 0, 0, 0, 1], out _, out _)
    || CFrameAxisAngle.TryDecompose([0, 0, 0, 1, 0, 0, 0, 1, 0, 0, float.NaN, 1], out _, out _))
    throw new Exception("Invalid CFrame basis was accepted.");

foreach (var scale in new[] { float.Epsilon, 1f, float.MaxValue })
{
    CheckBetween(new(scale, 0, 0), new(0, scale, 0), Vector3.UnitX, Vector3.UnitY, Math.PI / 2);
    CheckBetween(new(scale, 0, 0), new(-scale, 0, 0), Vector3.UnitX, -Vector3.UnitX, Math.PI);
    CheckBetween(new(scale, 0, 0), new(scale, 0, 0), Vector3.UnitX, Vector3.UnitX, 0);
}
CheckBetween(new(1, 2, 3), new(-3, 5, 1), Vector3.Normalize(new(1, 2, 3)), Vector3.Normalize(new(-3, 5, 1)),
    Math.Acos(10 / Math.Sqrt(14 * 35)));
CheckBetween(Vector3.UnitX, new(-1, 0.000001f, 0), Vector3.UnitX, new(-1, 0.000001f, 0), Math.PI - 0.000001);
if (CFrameAxisAngle.TryBetween(Vector3.Zero, Vector3.UnitY, out _)
    || CFrameAxisAngle.TryBetween(Vector3.UnitX, new(float.PositiveInfinity, 0, 0), out _))
    throw new Exception("Invalid vector accepted.");

static void CheckBetween(Vector3 from, Vector3 to, Vector3 unitFrom, Vector3 unitTo, double angle)
{
    if (!CFrameAxisAngle.TryBetween(from, to, out var result) || !CFrameDirection.IsRigid(result)
        || result.Take(3).Any(n => n != 0)
        || !CFrameDirection.TryToWorld(result, unitFrom, out var rotated)
        || Vector3.Distance(rotated, unitTo) > 1e-5f
        || !CFrameAxisAngle.TryDecompose(result, out _, out var actualAngle)
        || Math.Abs(angle - actualAngle) > 1e-5)
        throw new Exception("Invalid shortest rotation between vectors.");
}

foreach (var angle in new[] { 0, 1e-20, Math.PI / 2, Math.PI - 1e-6, Math.PI })
{
    CFrameAxisAngle.TryCreate(Vector3.UnitX, angle, out var relative);
    CFrameAxisAngle.TryCreate(Vector3.UnitZ, .73, out var reference);
    if (!CFrameDirection.TryCompose(reference, relative, false, out var target)) throw new Exception("Compose failed.");
    reference[0] = float.MaxValue;
    target[0] = -float.MaxValue;
    if (!CFrameAxisAngle.TryAngleBetween(reference, target, out var actual)
        || Math.Abs(actual - angle) > 1e-7
        || !CFrameAxisAngle.TryAngleBetween(target, reference, out var reverse)
        || Math.Abs(reverse - actual) > 1e-12
        || !CFrameAxisAngle.TryAngleBetween(reference, reference, out var same) || same != 0)
        throw new Exception($"Invalid comparative angle: {angle}, {actual}");
}
if (CFrameAxisAngle.TryAngleBetween([], [], out _)) throw new Exception("Invalid rotation accepted.");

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

static void CheckDecomposition(float[] input, Vector3 expectedAxis, double expectedRadians)
{
    if (!CFrameAxisAngle.TryDecompose(input, out var axis, out var radians)
        || Math.Abs(radians - expectedRadians) > Math.Abs(expectedRadians) * 1e-6
        || !double.IsFinite(radians) || !float.IsFinite(axis.Length())
        || Vector3.Distance(axis, expectedAxis) > 1e-6
        || !CFrameAxisAngle.TryCreate(axis, radians, out var reconstructed))
        throw new Exception($"Invalid decomposition: axis {axis}, angle {radians}");
    for (var i = 3; i < 12; i++)
        if (Math.Abs(input[i] - reconstructed[i]) > 1e-6)
            throw new Exception($"Reconstructed basis entry {i} is inconsistent.");
}
