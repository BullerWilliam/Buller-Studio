using System.Numerics;
using BullerStudio.Services;

static void Check(bool success) { if (!success) throw new Exception("Axis/face geometry"); }
foreach (var (name,unit) in new[]{("X",Vector3.UnitX),("Y",Vector3.UnitY),("Z",Vector3.UnitZ)})
    Check(AxisFaceGeometry.TryAxis(name,out var actual) && actual==unit);
foreach (var (name,unit) in new[]{("Right",Vector3.UnitX),("Top",Vector3.UnitY),("Back",Vector3.UnitZ),("Left",-Vector3.UnitX),("Bottom",-Vector3.UnitY),("Front",-Vector3.UnitZ)})
    Check(AxisFaceGeometry.TryFace(name,out var actual) && actual==unit);
Check(!AxisFaceGeometry.TryAxis("Right",out _) && !AxisFaceGeometry.TryFace("X",out _));
Check(AxisFaceGeometry.TryMask([],true,out var empty) && empty==0);
Check(AxisFaceGeometry.TryMask(["X","Left","Bottom","Back"],true,out var all) && all==7);
Check(AxisFaceGeometry.TryMask(["Right","Bottom","Front","Front"],false,out var faces) && faces==49);
Check(!AxisFaceGeometry.TryMask(["X"],false,out _));
Check(!AxisFaceGeometry.TryMask(["x"],true,out _));
Check(!AxisFaceGeometry.TryMask(Enumerable.Repeat("X",7),true,out _));
Check(AxisFaceGeometry.TryMask(Enumerable.Repeat("Left",7),false,out var duplicates) && duplicates==8);
Console.WriteLine("AXIS_FACE_GEOMETRY_OK");
