using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var lua = new GameScript
{
    Source = """
        local value = Instance.new("RayValue", workspace)
        assert(value:IsA("ValueBase"))
        local zero = Vector3.new(0, 0, 0)
        assert(value.Value.Origin == zero and value.Value.Direction == zero, "default ray")
        assert(value.Value.Unit.Direction == zero, "zero unit ray")
        local hits, propertyHits, callbackDirection = 0, 0, 0
        value.Changed:Connect(function(newValue)
            hits = hits + 1
            assert(typeof(newValue) == "Ray", "Changed receives a typed Ray")
            callbackDirection = newValue.Direction.Z
        end)
        value:GetPropertyChangedSignal("Value"):Connect(function(...)
            assert(select("#", ...) == 0, "property signal takes no arguments")
            propertyHits = propertyHits + 1
        end)
        local ray = Ray.new(Vector3.new(1, 2, 3), Vector3.new(0, 0, 4))
        local point = Vector3.new(4, 6, 9)
        assert(ray.Unit.Direction.Z == 1 and ray.Unit.Origin.X == 1)
        assert(ray:ClosestPoint(point).Z == 9 and ray:Distance(point) == 5)
        assert(ray:ClosestPoint(Vector3.new(1, 2, -2)).Z == 3)
        value.Value = ray
        assert(value.Value.Direction.Z == 4 and hits == 1 and propertyHits == 1 and callbackDirection == 4, "direct write and signals")
        value.Value = Ray.new(Vector3.new(1, 2, 3), Vector3.new(0, 0, 4))
        value:SetProperty("Value", Ray.new(Vector3.new(1, 2, 3), Vector3.new(0, 0, 4)))
        pcall(function() value.Value = Vector3.new(9, 9, 9) end)
        pcall(function() value.Value = nil end)
        pcall(function() value:SetProperty("Value", {}) end)
        pcall(function() value:SetProperty("Value", nil) end)
        assert(value.Value.Origin.X == 1 and value.Value.Direction.Z == 4, "invalid writes preserve ray")
        assert(hits == 1 and propertyHits == 1, "equal and invalid writes must not fire signals")
        value:SetProperty("Value", Ray.new(Vector3.new(6, 5, 4), Vector3.new(1, 2, 3)))
        assert(value.Value.Origin.X == 6 and value.Value.Direction.Z == 3, "explicit write parity")
        assert(hits == 2 and propertyHits == 2 and callbackDirection == 3, "explicit write emits exactly once")
        print("RAY_VALUE_OK")
        """
};
project.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(project, output: logs.Add).Run(lua.Id);
if (!logs.Any(line => line == "RAY_VALUE_OK") || logs.Any(line => line.Contains("assertion failed", StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(Environment.NewLine, logs));
var json = JsonSerializer.Serialize(project, GameProjectStore.JsonOptions);
var restored = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var value = restored.Workspace.Children.Single(node => node.Type == "RayValue");
if (value.RayValue is null || !value.RayValue.SequenceEqual(new float[] { 6, 5, 4, 1, 2, 3 }))
    throw new Exception("Ray components did not survive the save round trip.");
Console.WriteLine("RayValue passed.");
