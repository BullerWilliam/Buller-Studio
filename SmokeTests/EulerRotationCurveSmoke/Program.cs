using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local curve = Instance.new("EulerRotationCurve", workspace)
        assert(curve.RotationOrder == Enum.RotationOrder.XYZ)
        local empty = curve:GetRotationAtTime(2)
        local function vector(v, x, y, z)
            return math.abs(v.X - x) < 0.00001 and math.abs(v.Y - y) < 0.00001 and math.abs(v.Z - z) < 0.00001
        end
        assert(typeof(empty) == "CFrame" and vector(empty.Position, 0, 0, 0))
        assert(vector(empty.RightVector, 1, 0, 0) and vector(empty.UpVector, 0, 1, 0) and vector(empty.LookVector, 0, 0, -1))
        assert(#curve:GetChildren() == 0, "sampling does not create axes")
        local z = curve:Z()
        z:InsertKey(FloatCurveKey.new(0, math.pi / 2))
        local sparseAngles = curve:GetAnglesAtTime(0)
        assert(sparseAngles[1] == nil and sparseAngles[2] == nil and math.abs(sparseAngles[3] - math.pi / 2) < 0.00001)
        local sparseRotation = curve:GetRotationAtTime(0)
        assert(vector(sparseRotation.Position, 0, 0, 0) and vector(sparseRotation.RightVector, 0, 1, 0))
        assert(vector(sparseRotation.UpVector, -1, 0, 0) and vector(sparseRotation.LookVector, 0, 0, -1))
        assert(#curve:GetChildren() == 1, "sparse rotations do not create missing axes")
        local x = curve:X()
        x:InsertKey(FloatCurveKey.new(0, math.pi / 2))
        local angles = curve:GetAnglesAtTime(0)
        assert(math.abs(angles[1] - math.pi / 2) < 0.00001 and angles[2] == nil and angles[3] ~= nil)
        assert(curve:X() == x and x.Parent == curve)
        local rotation = curve:GetRotationAtTime(0)
        assert(math.abs(rotation.RightVector.Z - 1) < 0.00001)
        local events = 0
        curve:GetPropertyChangedSignal("RotationOrder"):Connect(function() events = events + 1 end)
        curve.RotationOrder = Enum.RotationOrder.ZYX
        local changed = curve:GetRotationAtTime(0)
        assert(typeof(changed) == "CFrame" and math.abs(changed.RightVector.Y - 1) < 0.00001)
        curve.RotationOrder = Enum.RotationOrder.ZYX
        curve.RotationOrder = Enum.KeyInterpolationMode.Cubic
        assert(events == 1 and curve.RotationOrder == Enum.RotationOrder.ZYX and Enum.RotationOrder.ZYX.Value == 5)
        curve:SetProperty("RotationOrder", Enum.RotationOrder.ZXY)
        assert(events == 2 and curve.RotationOrder == Enum.RotationOrder.ZXY)
        print("EULER_CURVE_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("EULER_CURVE_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
var json = JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions);
var restored = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var curve = restored.Workspace.Children.Single(item => item.Type == "EulerRotationCurve");
if (curve.EulerCurveOrder != CurveRotationOrder.ZXY || curve.Children.Count != 2
    || curve.Children.Any(axis => axis.FloatCurveKeys is not { Count: 1 }))
    throw new Exception("Euler order or axes were not saved.");
Console.WriteLine("EulerRotationCurve Lua and persistence passed.");
