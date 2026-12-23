using System.Numerics;
using BullerStudio.Services;

float[] frame = [10, 20, 30, 0, -1, 0, 1, 0, 0, 0, 0, 1];
Check(frame, new(2, 3, 4), new(-3, 2, 4));
Check(frame, Vector3.UnitX, Vector3.UnitY);
Check(frame, Vector3.UnitY, -Vector3.UnitX);
Check(frame, Vector3.UnitZ, Vector3.UnitZ);
Check(frame, Vector3.Zero, Vector3.Zero);
frame[0] = -999;
Check(frame, new(2, 3, 4), new(-3, 2, 4));
float[] identity = [10, 20, 30, 1, 0, 0, 0, 1, 0, 0, 0, 1];
Check(identity, new(2, 3, 4), new(2, 3, 4));
identity[3] = 2;
if (CFrameDirection.TryToWorld(identity, new(float.MaxValue, 0, 0), out _))
    throw new Exception("Unrepresentable float32 result was accepted.");
float[] translated = [10, 20, 30, 0, -1, 0, 1, 0, 0, 0, 0, 1];
CheckPoint(translated, new(2, 3, 4), new(7, 22, 34));
CheckPoint(translated, Vector3.Zero, new(10, 20, 30));
CheckPoint(translated, Vector3.UnitZ, new(10, 20, 31));
float[] cancellation = [-float.MaxValue, 0, 0, 2, 0, 0, 0, 1, 0, 0, 0, 1];
CheckPoint(cancellation, new(float.MaxValue, 0, 0), new(float.MaxValue, 0, 0));
cancellation[0] = 0;
if (CFrameDirection.TryPointToWorld(cancellation, new(float.MaxValue, 0, 0), out _))
    throw new Exception("True final float overflow was accepted.");
float[] inverseFixture = [10, 20, 30, 0, -1, 0, 1, 0, 0, 0, 0, 1];
CheckInverse(inverseFixture, new(-3, 2, 4), false, new(2, 3, 4));
CheckInverse(inverseFixture, new(7, 22, 34), true, new(2, 3, 4));
CheckInverse(inverseFixture, Vector3.Zero, true, new(-20, 10, -30));
CheckInverse(inverseFixture, Vector3.Zero, false, Vector3.Zero);
float[] reflection = [0, 0, 0, -1, 0, 0, 0, 1, 0, 0, 0, 1];
float[] scale = [0, 0, 0, 2, 0, 0, 0, 1, 0, 0, 0, 1];
if (CFrameDirection.IsRigid(reflection) || CFrameDirection.IsRigid(scale))
    throw new Exception("Reflection or scale was accepted as an invertible rigid rotation.");
float[] overflowInverse = [-float.MaxValue, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1];
if (!CFrameDirection.IsRigid(overflowInverse)
    || CFrameDirection.TryToObjectRigid(overflowInverse, new(float.MaxValue, 0, 0), true, out _))
    throw new Exception("Expected rigid input but unrepresentable translated result.");
var halfDiagonal = MathF.Sqrt(.5f);
var matrixOrigin = new Vector3(7, -11, 13);
var matrixX = new Vector3(halfDiagonal, halfDiagonal, 0);
var matrixY = new Vector3(-.5f, .5f, halfDiagonal);
var matrixZ = new Vector3(.5f, -.5f, halfDiagonal);
if (!CFrameDirection.TryFromMatrix(matrixOrigin, matrixX, matrixY, null, out var derived)
    || !CFrameDirection.TryFromMatrix(matrixOrigin, matrixX, matrixY, matrixZ, out var supplied))
    throw new Exception("Mixed-axis CFrame.fromMatrix rejected its rigid basis.");
float[] expectedMatrix = [7, -11, 13, halfDiagonal, -.5f, .5f, halfDiagonal, .5f, -.5f, 0, halfDiagonal, halfDiagonal];
for (int i = 0; i < expectedMatrix.Length; i++)
    if (MathF.Abs(derived[i] - expectedMatrix[i]) > .00001f || supplied[i] != expectedMatrix[i])
        throw new Exception("CFrame.fromMatrix position or column layout mismatch.");
if (CFrameDirection.TryFromMatrix(matrixOrigin, matrixX, matrixX, null, out _)
    || CFrameDirection.TryFromMatrix(matrixOrigin, 2 * matrixX, matrixY, null, out _)
    || CFrameDirection.TryFromMatrix(matrixOrigin, matrixX, matrixY, -matrixZ, out _)
    || CFrameDirection.TryFromMatrix(new(float.NaN, 0, 0), matrixX, matrixY, matrixZ, out _))
    throw new Exception("CFrame.fromMatrix accepted collinear, scaled, reflected, or non-finite data.");
float[] cyclic = [7, -11, 13, 0, 0, 1, 1, 0, 0, 0, 1, 0];
float[] expectedInverse = [11, -13, -7, 0, 1, 0, 0, 0, 1, 1, 0, 0];
if (!CFrameDirection.TryInverse(cyclic, out var inverted) || !inverted.SequenceEqual(expectedInverse)
    || !CFrameDirection.TryInverse(inverted, out var restored) || !restored.SequenceEqual(cyclic))
    throw new Exception("Rigid inverse translation, basis, or involution mismatch.");
CheckPoint(inverted, new(11, -9, 16), new(2, 3, 4));
Check(inverted, new(4, 2, 3), new(2, 3, 4));
float[] huge = [float.MaxValue, float.MaxValue, 0, halfDiagonal, -halfDiagonal, 0, halfDiagonal, halfDiagonal, 0, 0, 0, 1];
if (CFrameDirection.TryInverse(huge, out _) || CFrameDirection.TryInverse(reflection, out _)
    || CFrameDirection.TryInverse(scale, out _) || CFrameDirection.TryInverse([], out _))
    throw new Exception("Invalid or unrepresentable rigid inverse was accepted.");
float[] localFrame = [2, 3, 4, 0, -1, 0, 1, 0, 0, 0, 0, 1];
float[] expectedComposed = [11, -9, 16, 0, 0, 1, 0, -1, 0, 1, 0, 0];
if (!CFrameDirection.TryCompose(cyclic, localFrame, false, out var composed) || !composed.SequenceEqual(expectedComposed)
    || !CFrameDirection.TryCompose(cyclic, composed, true, out var relative) || !relative.SequenceEqual(localFrame))
    throw new Exception("Mixed-axis CFrame world/object composition mismatch.");
if (!CFrameDirection.TryCompose(huge, huge, true, out var hugeRelative) || hugeRelative.Take(3).Any(x => x != 0))
    throw new Exception("Relative translation should cancel before converting to float.");
float[] maxOrigin = [float.MaxValue, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1];
if (CFrameDirection.TryCompose(maxOrigin, maxOrigin, false, out _)
    || CFrameDirection.TryCompose(maxOrigin, overflowInverse, true, out _)
    || CFrameDirection.TryCompose(reflection, localFrame, false, out _)
    || CFrameDirection.TryCompose(localFrame, scale, true, out _)
    || CFrameDirection.TryCompose([], localFrame, false, out _))
    throw new Exception("Invalid or unrepresentable CFrame composition was accepted.");
var nearScale = 1f + 4e-6f;
float[] nearRigid = [0, 0, 0, nearScale, 0, 0, 0, nearScale, 0, 0, 0, nearScale];
if (!CFrameDirection.IsRigid(nearRigid)
    || CFrameDirection.TryCompose(nearRigid, nearRigid, false, out var nonRigidWorld) || nonRigidWorld.Length != 0
    || CFrameDirection.TryCompose(nearRigid, nearRigid, true, out var nonRigidObject) || nonRigidObject.Length != 0)
    throw new Exception("Near-rigid inputs must not produce an out-of-tolerance frame.");

var lookOrigin = new Vector3(3, 5, 7);
CheckLook(lookOrigin, new(3, 5, 6), Vector3.UnitY, true, -Vector3.UnitZ);
CheckLook(lookOrigin, Vector3.UnitX, Vector3.UnitY, false, Vector3.UnitX);
CheckLook(lookOrigin, new(0, 1, 0), Vector3.UnitY, false, Vector3.UnitY);
CheckLook(new(-float.MaxValue, 0, 0), new(float.MaxValue, 0, 0), Vector3.UnitY, true, Vector3.UnitX);
CheckLook(lookOrigin, new(1e-30f, 0, 0), Vector3.UnitY, false, Vector3.UnitX);
CheckLook(lookOrigin, new(1, 2, 3), Vector3.UnitZ, false, Vector3.Normalize(new Vector3(1, 2, 3)));
if (!CFrameDirection.TryLook(lookOrigin, -Vector3.UnitZ, Vector3.UnitX, false, out var roll)
    || new Vector3(roll[4], roll[7], roll[10]) != Vector3.UnitX)
    throw new Exception("Custom up did not control roll.");
if (CFrameDirection.TryLook(lookOrigin, lookOrigin, Vector3.UnitY, true, out _)
    || CFrameDirection.TryLook(lookOrigin, Vector3.Zero, Vector3.UnitY, false, out _)
    || CFrameDirection.TryLook(lookOrigin, Vector3.UnitX, Vector3.Zero, false, out _)
    || CFrameDirection.TryLook(lookOrigin, new(float.NaN, 0, 0), Vector3.UnitY, false, out _))
    throw new Exception("Invalid look arguments accepted.");

Console.WriteLine("CFrame world-direction and look constructor math passed.");

static void CheckLook(Vector3 origin, Vector3 direction, Vector3 up, bool target, Vector3 expected)
{
    if (!CFrameDirection.TryLook(origin, direction, up, target, out var result)
        || !CFrameDirection.IsRigid(result)
        || new Vector3(result[0], result[1], result[2]) != origin
        || Vector3.Distance(new Vector3(-result[5], -result[8], -result[11]), expected) > 1e-5f)
        throw new Exception($"Look frame did not face {expected}.");
}

static void Check(float[] frame, Vector3 local, Vector3 expected)
{
    if (!CFrameDirection.TryToWorld(frame, local, out var actual) || actual != expected)
        throw new Exception($"Expected {expected}, got {actual}.");
}

static void CheckPoint(float[] frame, Vector3 local, Vector3 expected)
{
    if (!CFrameDirection.TryPointToWorld(frame, local, out var actual) || actual != expected)
        throw new Exception($"Expected point {expected}, got {actual}.");
}

static void CheckInverse(float[] frame, Vector3 world, bool point, Vector3 expected)
{
    if (!CFrameDirection.IsRigid(frame) || !CFrameDirection.TryToObjectRigid(frame, world, point, out var actual)
        || actual != expected)
        throw new Exception($"Expected inverse {expected} for {world}.");
}
