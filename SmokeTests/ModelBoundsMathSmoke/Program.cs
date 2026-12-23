using BullerStudio.Services;
using System.Numerics;
using Part = (System.Numerics.Vector3 Center, System.Numerics.Vector3 Size, System.Numerics.Matrix4x4 Rotation);
var yaw = RotationMath.FromDegrees([0,90,0]);
var center = new Vector3(10,20,30);
var part = (center, new Vector3(2,4,6), yaw);
Check([part], center, Matrix4x4.Identity, [10,20,30], [6,4,2]);
Check([part], center, yaw, [10,20,30], [2,4,6]);
Check([part, (new Vector3(10,20,24), new Vector3(2,4,6), yaw)], center, yaw, [10,20,27], [8,4,6]);
Check([(center,new Vector3(2,2,2),RotationMath.FromDegrees([0,45,0]))], center, Matrix4x4.Identity, [10,20,30], [MathF.Sqrt(8),2,MathF.Sqrt(8)]);
Check([], center,yaw,[10,20,30],[0,0,0]);
if (ModelBoundsMath.TryGetBounds([(center, new Vector3(float.NaN,1,1), yaw)],center,yaw,out _,out _)
    || ModelBoundsMath.TryGetBounds([part],new Vector3(float.PositiveInfinity),yaw,out _,out _)
    || ModelBoundsMath.TryGetBounds([(new Vector3(float.MaxValue,0,0), Vector3.One, yaw)],new Vector3(-float.MaxValue,0,0),yaw,out _,out _))
    throw new Exception("Nonfinite input accepted.");
if (!ModelBoundsMath.TryGetBounds([part],center,yaw,out var frame,out _) ||
    Math.Abs(frame[3]) > .001 || Math.Abs(frame[9]+1) > .001 || Math.Abs(frame[5]-1) > .001)
    throw new Exception("CFrame matrix not transposed correctly.");
Console.WriteLine("MODEL_BOUNDS_MATH_OK");
static void Check(Part[] parts, Vector3 origin, Matrix4x4 rotation, float[] expectedCenter,float[] expectedSize)
{
    if (!ModelBoundsMath.TryGetBounds(parts,origin,rotation,out var frame,out var size) ||
        !frame[..3].Zip(expectedCenter).All(pair=>Math.Abs(pair.First-pair.Second)<.001f) ||
        !size.Zip(expectedSize).All(pair=>Math.Abs(pair.First-pair.Second)<.001f))
        throw new Exception("Model box mismatch: "+string.Join(",",frame)+" size "+string.Join(",",size));
}
