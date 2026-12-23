using BullerStudio.Services;
static void Check(bool success) { if (!success) throw new Exception("PhysicalProperties normalization"); }
Check(PhysicalPropertiesMath.TryNormalize([2,.4,.6,3,7,.25],out var values));
Check(values.SequenceEqual(new float[]{2,.4f,.6f,3,7,.25f}));
Check(PhysicalPropertiesMath.TryNormalize([2,.4,.6],out var defaults));
Check(defaults.SequenceEqual(new float[]{2,.4f,.6f,1,1,.5f}));
Check(PhysicalPropertiesMath.TryNormalize([2,.4,.6,4,5],out var weights));
Check(weights.SequenceEqual(new float[]{2,.4f,.6f,4,5,.5f}));
Check(PhysicalPropertiesMath.TryNormalize([-1,4,3,-1,200,2],out var limits));
Check(limits.SequenceEqual(new float[]{.0001f,2,1,0,100,1}));
Check(PhysicalPropertiesMath.TryNormalize([double.MaxValue,-double.MaxValue,0],out var huge));
Check(huge.SequenceEqual(new float[]{100,0,0,1,1,.5f}));
Check(!PhysicalPropertiesMath.TryNormalize([1,double.NaN,2],out _));
Check(!PhysicalPropertiesMath.TryNormalize([1,2,double.PositiveInfinity],out _));
Check(!PhysicalPropertiesMath.TryNormalize([1,2],out _));
Check(!PhysicalPropertiesMath.TryNormalize([1,2,3,4],out _));
Console.WriteLine("PHYSICAL_PROPERTIES_MATH_OK");
