using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
if (!GameProjectStore.CanParentNode(scene, new SceneNode { Type = "MarkerCurve" }, scene.Workspace))
    throw new Exception("Explorer must permit insertion into Workspace.");
var lua = new GameScript
{
    Source = """
        local curve = Instance.new("MarkerCurve", workspace)
        assert(curve.ClassName == "MarkerCurve" and curve.Length == 0)
        assert(not pcall(function() curve:GetMarkerAtIndex(1) end))
        local changed = 0
        curve:GetPropertyChangedSignal("Length"):Connect(function() changed = changed + 1 end)
        local result = curve:InsertMarkerAtTime(2, "end")
        assert(result[1] and result[2] == 1)
        result = curve:InsertMarkerAtTime(0, "start")
        assert(result[1] and result[2] == 1)
        result = curve:InsertMarkerAtTime(2, "finish")
        assert(not result[1] and result[2] == 2 and curve.Length == 2 and changed == 2)
        assert(curve:GetMarkerAtIndex(1).Time == 0 and curve:GetMarkerAtIndex(1).Value == "start")
        local copies = curve:GetMarkers()
        copies[2].Value = "changed this copy"
        assert(curve:GetMarkerAtIndex(2).Value == "finish")
        assert(not pcall(function() curve:InsertMarkerAtTime(3, string.rep("a", 65)) end))
        assert(not pcall(function() curve:InsertMarkerAtTime(3, "\n") end))
        assert(curve:RemoveMarkerAtIndex(1) == 1 and changed == 3)
        curve.Length = 12
        assert(curve.Length == 1 and curve:GetMarkerAtIndex(1).Time == 2)
        print("MARKER_CURVE_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("MARKER_CURVE_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
var json = JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions);
var restored = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
if (restored.Workspace.Children.Single(item => item.Type == "MarkerCurve").MarkerCurvePoints
    is not [{ Time: 2, Value: "finish" }]) throw new Exception("Markers did not survive project serialization.");
Console.WriteLine("MarkerCurve Lua and persistence passed.");
