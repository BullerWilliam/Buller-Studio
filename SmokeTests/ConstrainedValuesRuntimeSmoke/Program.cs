using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var script = new GameScript { Source = """
    local value = Instance.new("IntConstrainedValue", game.ReplicatedStorage)
    value.Name = "ClampedCounter"
    value.MinValue = -5
    value.MaxValue = 15
    local count = 0
    value.Changed:Connect(function(actual)
        assert(type(actual) == "number")
        count = count+1
    end)
    value.Value = 64
    assert(value.Value == 15)
    value.MaxValue = 12
    assert(value.Value == 12 and value.ConstrainedValue == 12)
    value.Value = 6.5
    assert(value.Value == 12 and count == 2 and value:IsA("ValueBase"))
    local fraction = Instance.new("DoubleConstrainedValue", game.ReplicatedStorage)
    fraction.Name = "ClampedFraction"
    fraction.MaxValue = 3.75
    fraction.ConstrainedValue = 2.5
    assert(fraction.Value == 2.5 and fraction.MaxValue == 3.75)
    print("CONSTRAINED_VALUES_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
if (!logs.SequenceEqual(["CONSTRAINED_VALUES_OK", $"{script.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var counter = restored.ReplicatedStorage.Children.Single(node => node.Name == "ClampedCounter");
var fraction = restored.ReplicatedStorage.Children.Single(node => node.Name == "ClampedFraction");
if (counter.MinValue != -5 || counter.MaxValue != 12 || counter.NumberValue != 12 || fraction.MaxValue != 3.75 || fraction.NumberValue != 2.5)
    throw new Exception("Constrained values did not survive project serialization.");
Console.WriteLine("Constrained values runtime and persistence passed.");
