using BullerStudio.Services;

Check([3,4,5], [0,0,0], [3,4,5,1,0,0,0,1,0,0,0,1]);
Check([3,4,5], [0,90,0], [3,4,5,0,0,1,0,1,0,-1,0,0]);
Check([3,4,5], [90,0,0], [3,4,5,1,0,0,0,0,-1,0,1,0]);
Check([3,4,5], [90,90,90], [3,4,5,1,0,0,0,0,-1,0,1,0]);
if (InstancePivotMath.TryFrame([1,2], [0,0,0], out _) ||
    InstancePivotMath.TryFrame([1,2,3], [0,float.NaN,0], out _) ||
    InstancePivotMath.TryFrame([1,float.PositiveInfinity,3], [0,0,0], out _))
    throw new Exception("Invalid frame accepted.");
Console.WriteLine("INSTANCE_PIVOT_MATH_OK");
static void Check(float[] position, float[] rotation, float[] expected)
{
    if (!InstancePivotMath.TryFrame(position,rotation,out var frame) ||
        !frame.Zip(expected).All(pair => Math.Abs(pair.First-pair.Second)<.001f))
        throw new Exception("Pivot mismatch: " + string.Join(",",frame));
}
