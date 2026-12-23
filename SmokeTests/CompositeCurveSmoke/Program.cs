using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;
var scene = new GameProject();
var lua = new GameScript { Source = """
    local c = Instance.new("CompositeValueCurve", workspace)
    assert(c.CurveType == Enum.CompositeValueCurveType.ColorRGB)
    local empty = c:GetValueAtTime(0)
    assert(empty.R == 0 and empty.G == 0 and empty.B == 0 and #c:GetChildren() == 0)
    local rgb = c:GetComponentCurves()
    assert(#rgb == 3 and rgb[1].Name == "R" and rgb[2].Name == "G")
    rgb[2]:InsertKey(FloatCurveKey.new(0, 0.5, Enum.KeyInterpolationMode.Linear))
    assert(math.abs(c:GetValueAtTime(0).G - .5) < .001)
    assert(c:GetComponentCurves()[2] == rgb[2])
    c.CurveType = Enum.CompositeValueCurveType.Vector3
    assert(c.CurveType == Enum.CompositeValueCurveType.Vector3)
    local xyz = c:GetComponentCurves()
    assert(#xyz == 3 and xyz[1].Name == "X")
    xyz[1]:InsertKey(FloatCurveKey.new(0, 2, Enum.KeyInterpolationMode.Linear))
    local value = c:GetValueAtTime(0)
    assert(value.X == 2 and value.Y == 0 and value.Z == 0)
    local clone = c:Clone()
    assert(clone.CurveType == Enum.CompositeValueCurveType.Vector3 and clone:GetValueAtTime(0).X == 2)
    print("COMPOSITE_CURVE_OK")
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("COMPOSITE_CURVE_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
if (!restored.Workspace.Children.Any(node => node.Type == "CompositeValueCurve" && node.CompositeCurveType == CompositeCurveType.Vector3)) throw new Exception("Roundtrip");
