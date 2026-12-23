using BullerStudio.Services;
static void Check(bool success) { if (!success) throw new Exception("Rect geometry"); }
Check(RectGeometry.TryCreate([-12,-7,4,10],out var bounds));
Check(bounds.SequenceEqual(new float[]{-12,-7,4,10}));
Check(RectGeometry.Width(bounds)==16 && RectGeometry.Height(bounds)==17);
Check(RectGeometry.TryCreate([0,0,0,0],out var zero) && RectGeometry.Width(zero)==0);
Check(!RectGeometry.TryCreate([0,0,1,double.PositiveInfinity],out _));
Check(!RectGeometry.TryCreate([0,0,1,double.MaxValue],out _));
Check(!RectGeometry.TryCreate([0,1],out _));
Check(RectGeometry.TryCreate([-4e30,0,4e30,1],out var wide) && RectGeometry.Width(wide)>1e6);
Check(ComponentEquality.Equal(bounds,new float[]{-12,-7,4,10}) && !ComponentEquality.Equal(bounds,new float[]{-11,-7,4,10}));
Check(RectGeometry.TryCreate([4,3,1,2],out var legacy) && RectGeometry.Width(legacy)==0 && RectGeometry.Height(legacy)==0);
Console.WriteLine("RECT_GEOMETRY_OK");
