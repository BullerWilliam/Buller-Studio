using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local curve = Instance.new("Vector3Curve", workspace)
        assert(curve.ClassName == "Vector3Curve" and curve.Parent == workspace)
        local empty = curve:GetValueAtTime(1)
        assert(empty[1] == nil and empty[2] == nil and empty[3] == nil)
        assert(#curve:GetChildren() == 0, "sampling does not create axes")
        local x = curve:X()
        assert(x == curve:X() and x.Parent == curve and x.Name == "X" and x.ClassName == "FloatCurve")
        local z = curve:Z()
        x:SetKeys({
            FloatCurveKey.new(0, 3, Enum.KeyInterpolationMode.Linear),
            FloatCurveKey.new(2, 7, Enum.KeyInterpolationMode.Linear)
        })
        z:InsertKey(FloatCurveKey.new(1, 11))
        local sparse = curve:GetValueAtTime(1)
        assert(sparse[1] == 5 and sparse[2] == nil and sparse[3] == 11)
        assert(#curve:GetChildren() == 2, "missing Y stays missing")
        local y = Instance.new("FloatCurve", curve)
        y.Name = "Y"
        assert(curve:Y() == y, "existing matching child is reused")
        local duplicate = Instance.new("FloatCurve", curve)
        duplicate.Name = "Y"
        duplicate:InsertKey(FloatCurveKey.new(1, 99))
        y:InsertKey(FloatCurveKey.new(1, 13))
        assert(curve:GetValueAtTime(1)[2] == 13, "first matching axis wins")
        y:Destroy()
        assert(curve:Y() == duplicate and curve:GetValueAtTime(1)[2] == 99)
        local copy = curve:Clone()
        assert(copy:X() ~= x and copy:GetValueAtTime(1)[3] == 11, "clone copies axis data")
        local emptyAxis = Instance.new("Vector3Curve")
        assert(emptyAxis:Y().Parent == emptyAxis and emptyAxis:GetValueAtTime(1)[2] == nil)
        local movedCurve = Instance.new("Vector3Curve", workspace)
        movedCurve.Name = "ReparentCurve"
        local original = movedCurve:X()
        original:InsertKey(FloatCurveKey.new(0, 27))
        original.Parent = workspace
        assert(movedCurve:GetValueAtTime(0)[1] == nil, "old axis is excluded as soon as its raw Parent points away")
        local replacement = movedCurve:X()
        assert(replacement ~= original and replacement.Parent == movedCurve and replacement.Length == 0)
        assert(original.Parent == workspace and original:GetValueAtTime(0) == 27)
        local sparseClone = movedCurve:Clone()
        assert(#sparseClone:GetChildren() == 1, "clone preserves only the existing empty X")
        local clonedX = sparseClone:FindFirstChild("X")
        assert(clonedX and clonedX ~= replacement and clonedX.Parent == sparseClone and clonedX.Length == 0)
        assert(sparseClone:FindFirstChild("Y") == nil and sparseClone:FindFirstChild("Z") == nil)
        local clonedSample = sparseClone:GetValueAtTime(0)
        assert(clonedSample[1] == nil and clonedSample[2] == nil and clonedSample[3] == nil)
        assert(#sparseClone:GetChildren() == 1, "sampling a sparse clone does not materialize missing axes")
        print("VECTOR3_CURVE_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("VECTOR3_CURVE_OK") || logs.Any(line => line.Contains(" callback: ", StringComparison.Ordinal)))
    throw new Exception(string.Join(Environment.NewLine, logs));
var json = JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions);
var restored = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var curve = restored.Workspace.Children.Single(item => item.Name == "Vector3Curve" && item.Type == "Vector3Curve");
if (curve.Children.Count != 3 || curve.Children.Single(x => x.Name == "X").FloatCurveKeys is not { Count: 2 }
    || curve.Children.Single(x => x.Name == "Y").FloatCurveKeys is not [{ Value: 99 }]
    || curve.Children.Single(x => x.Name == "Z").FloatCurveKeys is not [{ Value: 11 }])
    throw new Exception("Saved Vector3Curve axes did not round-trip.");
var movedCurve = restored.Workspace.Children.Single(item => item.Name == "ReparentCurve" && item.Type == "Vector3Curve");
if (movedCurve.Children is not [{ Name: "X", Type: "FloatCurve", FloatCurveKeys: null or { Count: 0 } }]
    || restored.Workspace.Children.Single(item => item.Name == "X" && item.Type == "FloatCurve").FloatCurveKeys
        is not [{ Time: 0, Value: 27 }])
    throw new Exception("Deferred axis reparent did not preserve the old keys and both final parents.");
Console.WriteLine("Vector3Curve Lua, axes, and persistence passed.");
