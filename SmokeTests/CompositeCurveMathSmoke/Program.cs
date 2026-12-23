using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;
string[][] names = [["R","G","B"],["H","S","V"],["Min","Max"],["MinX","MaxX","MinY","MaxY"],["Scale","Offset"],["ScaleX","OffsetX","ScaleY","OffsetY"],["X","Y"],["X","Y","Z"]];
foreach (var type in Enum.GetValues<CompositeCurveType>())
{
    if (!CompositeCurveData.Names(type).SequenceEqual(names[(int)type])) throw new Exception("component order");
    var node = new SceneNode { Type = "CompositeValueCurve", CompositeCurveType = type };
    var curve = new SceneNode { Type = "FloatCurve", Name = names[(int)type][1], FloatCurveKeys = [new(0,0,CurveInterpolation.Linear), new(2,4,CurveInterpolation.Linear)] };
    node.Children.Add(curve);
    var restored = JsonSerializer.Deserialize<SceneNode>(JsonSerializer.Serialize(node))!;
    if (restored.CompositeCurveType != type) throw new Exception("type persistence");
    var samples = CompositeCurveData.Sample(restored.CompositeCurveType, name => restored.Children.FirstOrDefault(c => c.Name == name), 1);
    if (samples.Length != names[(int)type].Length || samples[1] != 2 || samples.Where((_, i) => i != 1).Any(v => v != 0)) throw new Exception("sampling");
}
Console.WriteLine("COMPOSITE_CURVE_DATA_OK");
