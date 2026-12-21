using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var lua = new GameScript
{
    Source = """
        local value = Instance.new("CFrameValue", workspace)
        assert(value:IsA("ValueBase"))
        assert(value.Value.Position.X == 0 and value.Value.LookVector.Z == -1)
        local hits = 0
        value.Changed:Connect(function(newValue)
            hits = hits + 1
            assert(newValue.Position.X == 4 and newValue.LookVector.X == -1)
        end)
        value.Value = CFrame.new(4, 5, 6, 0, 0, 1, 0, 1, 0, -1, 0, 0)
        value.Value = CFrame.new(4, 5, 6, 0, 0, 1, 0, 1, 0, -1, 0, 0)
        pcall(function() value.Value = Vector3.new(9, 9, 9) end)
        assert(value.Value.Position.X == 4 and hits == 1)
        print("CFRAME_VALUE_OK")
        """
};
project.Scripts.Add(lua);
var output = new List<string>();
new LuaXRuntime(project, output: output.Add).Run(lua.Id);
if (!output.Any(line => line.Contains("CFRAME_VALUE_OK", StringComparison.Ordinal)) || output.Any(line => line.Contains("assertion failed", StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(Environment.NewLine, output));
var saved = JsonSerializer.Serialize(project, GameProjectStore.JsonOptions);
var restored = JsonSerializer.Deserialize<GameProject>(saved, GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var value = restored.Workspace.Children.Single(node => node.Type == "CFrameValue");
if (value.CFrameValue is null || !value.CFrameValue.SequenceEqual(new float[] { 4, 5, 6, 0, 0, 1, 0, 1, 0, -1, 0, 0 }))
    throw new Exception("CFrame components did not survive the save round trip.");
Console.WriteLine("CFrameValue passed.");
