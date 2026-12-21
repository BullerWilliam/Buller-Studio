using System.Numerics;
using BullerStudio.Services;

var ray = new RayGeometry(new Vector3(1, 2, 3), new Vector3(0, 0, 4));
var point = new Vector3(4, 6, 9);
if (ray.Unit.Direction != Vector3.UnitZ || ray.Unit.Origin != ray.Origin
    || ray.ClosestPoint(point) != new Vector3(1, 2, 9) || ray.Distance(point) != 5)
    throw new Exception("Ray normalization, projection, or distance failed.");
var behind = new Vector3(1, 2, -2);
if (ray.ClosestPoint(behind) != ray.Origin || ray.Distance(behind) != 5)
    throw new Exception("Ray projected behind its origin.");
var degenerate = new RayGeometry(ray.Origin, Vector3.Zero);
if (degenerate.Unit != degenerate || degenerate.ClosestPoint(behind) != ray.Origin || degenerate.Distance(behind) != 5)
    throw new Exception("Zero direction did not behave as a point.");
var extreme = new RayGeometry(new Vector3(-float.MaxValue, 0, 0), new Vector3(float.MaxValue, 0, 0));
if (extreme.Unit.Direction != Vector3.UnitX || extreme.ClosestPoint(new Vector3(float.MaxValue, 0, 0)).X != float.MaxValue)
    throw new Exception("Ray operations overflowed with finite inputs.");
Console.WriteLine("Ray geometry passed.");
