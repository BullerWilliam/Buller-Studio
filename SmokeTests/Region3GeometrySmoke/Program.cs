using System.Numerics;
using BullerStudio.Services;

static void Require(bool result, string label)
{
    if (!result) throw new Exception(label);
}

var region = new Region3Geometry(new(-3,-1,2), new(5,6,9));
Require(region.TryGetProperties(out var center, out var size), "properties");
Require(center == new Vector3(1,2.5f,5.5f) && size == new Vector3(8,7,7), "center/size");
Require(region.TryExpand(4, out var expanded) && expanded.Min == new Vector3(-4,-4,0) && expanded.Max == new Vector3(8,8,12), "grid floor/ceil");
Require(expanded.TryExpand(4, out var again) && expanded == again, "idempotent");
Require(region.Min == new Vector3(-3,-1,2), "immutable source");
var reversed = new Region3Geometry(region.Max, region.Min);
Require(reversed.TryGetProperties(out center, out size) && center == new Vector3(1,2.5f,5.5f) && size == new Vector3(-8,-7,-7), "negative volume");
Require(!region.TryExpand(0,out _) && !region.TryExpand(-1,out _) && !region.TryExpand(double.NaN,out _) && !region.TryExpand(double.PositiveInfinity,out _), "invalid resolution");
Require(new Region3Geometry(new(float.MaxValue,0,0), new(float.MaxValue,0,0)).TryGetProperties(out center,out size) && center.X == float.MaxValue && size.X == 0, "safe midpoint");
Require(!new Region3Geometry(new(-float.MaxValue,0,0),new(float.MaxValue,0,0)).TryGetProperties(out _,out _), "unrepresentable size");
var runtime = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../Services/LuaXRuntime.cs"));
Require(runtime.Contains("script.Globals.Set(\"Region3\", DynValue.NewTable(region3));") && runtime.Contains("runtimeTypeTags.Add(table, new LuaXTypeTag(\"Region3\"))"), "runtime wiring");
Console.WriteLine("Region3 geometry passed.");
