using BullerStudio.Models;
using BullerStudio.Services;

double x = .23, y = -.54, z = 1.17;
var signatures = new HashSet<string>();
foreach (var order in Enum.GetValues<CurveRotationOrder>())
{
    var m = EulerCurveRotation.Compose(x, y, z, order);
    signatures.Add(string.Join(",", m));
    if (m.Length != 12 || m.Take(3).Any(n => n != 0)) throw new Exception("Invalid CFrame origin.");
    for (var i = 0; i < 3; i++)
    {
        (double A, double B, double C) v = (i == 0 ? 1 : 0, i == 1 ? 1 : 0, i == 2 ? 1 : 0);
        foreach (var axis in order.ToString().Reverse())
        {
            var (a, b, c) = v;
            v = axis switch
            {
                'X' => (a, b * Math.Cos(x) - c * Math.Sin(x), b * Math.Sin(x) + c * Math.Cos(x)),
                'Y' => (a * Math.Cos(y) + c * Math.Sin(y), b, -a * Math.Sin(y) + c * Math.Cos(y)),
                _ => (a * Math.Cos(z) - b * Math.Sin(z), a * Math.Sin(z) + b * Math.Cos(z), c)
            };
        }
        Check(m[3 + i], v.A);
        Check(m[6 + i], v.B);
        Check(m[9 + i], v.C);
    }
}
if (signatures.Count != 6) throw new Exception("Noncommuting rotations did not distinguish all orders.");
Check(EulerCurveRotation.Compose(0, 0, Math.PI / 2, CurveRotationOrder.XYZ)[6], 1);
var quarterTurn = Math.PI / 2;
var example = EulerCurveRotation.Compose(quarterTurn, quarterTurn, quarterTurn, CurveRotationOrder.XYZ);
double[] expectedExample = [0, 0, 0, 0, 0, 1, 0, -1, 0, 1, 0, 0];
for (var index = 0; index < expectedExample.Length; index++) Check(example[index], expectedExample[index]);
if (!EulerCurveRotation.Compose(double.MaxValue, 0, 0, CurveRotationOrder.XYZ).All(float.IsFinite))
    throw new Exception("Large finite angles must produce a finite rotation.");
foreach (var order in Enum.GetValues<CurveRotationOrder>())
{
    if (!EulerCurveRotation.TryCompose(x, y, z, order, out var valid) || !valid.SequenceEqual(EulerCurveRotation.Compose(x, y, z, order)))
        throw new Exception("Invalid Euler constructor result.");
}
if (EulerCurveRotation.TryCompose(double.NaN, 0, 0, CurveRotationOrder.XYZ, out _) ||
    EulerCurveRotation.TryCompose(0, 0, 0, (CurveRotationOrder)9, out _))
    throw new Exception("Invalid angles or order accepted.");
foreach (var scale in new[] { 1.0, 1e-300, 1e300, -1.0 })
{
    if (!EulerCurveRotation.TryQuaternion(3,-4,5,0,0,scale,scale,out var q)) throw new Exception("Quaternion rejected.");
    double[] expected = [3,-4,5,0,-1,0,1,0,0,0,0,1];
    for (var index = 0; index < expected.Length; index++)
        if (q[index] != expected[index]) throw new Exception("Cardinal quaternion components must be exact for equal scaled inputs.");
}
if (EulerCurveRotation.TryQuaternion(0,0,0,0,0,0,0,out _) ||
    EulerCurveRotation.TryQuaternion(0,0,0,0,0,0,double.PositiveInfinity,out _) ||
    EulerCurveRotation.TryQuaternion(double.MaxValue,0,0,0,0,0,1,out _))
    throw new Exception("Invalid quaternion accepted.");
foreach (var order in Enum.GetValues<CurveRotationOrder>())
{
    var middle = order.ToString()[1] - 'X';
    foreach (var value in new[] { -Math.PI / 2, Math.PI / 2, Math.PI / 2 - 1e-4, -.72, 2.8 })
    {
        double[] input = [.23, -.54, 1.17];
        input[middle] = value;
        var frame = EulerCurveRotation.Compose(input[0], input[1], input[2], order);
        frame[0] = 100;
        if (!EulerCurveRotation.TryDecompose(frame, order, out var angles)) throw new Exception("Decomposition failed.");
        var reconstructed = EulerCurveRotation.Compose(angles[0], angles[1], angles[2], order);
        for (var index = 3; index < 12; index++) Check(reconstructed[index], frame[index]);
    }
}
var invalidFrame = EulerCurveRotation.Compose(0, 0, 0, CurveRotationOrder.XYZ);
invalidFrame[3] = 2;
if (EulerCurveRotation.TryDecompose(invalidFrame, CurveRotationOrder.XYZ, out _) ||
    EulerCurveRotation.TryDecompose(invalidFrame, (CurveRotationOrder)9, out _))
    throw new Exception("Invalid decomposition accepted.");
Console.WriteLine("Euler curve composition passed for all six rotation orders.");
static void Check(float actual, double expected)
{
    if (!float.IsFinite(actual) || Math.Abs(actual - expected) > 1e-6) throw new Exception($"Expected {expected}, got {actual}.");
}
