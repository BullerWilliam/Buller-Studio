using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var part = new SceneNode { Type = "Part", Name = "ProbePart" };
scene.Workspace.Children.Add(part);
var saved = new SceneNode { Type = "SelectionBox", Name = "HiddenBox", Visible = false, Adornee = part.Id };
part.Children.Add(saved);
var protectedModel = new SceneNode { Type = "Model", Name = "ProtectedModel" };
var humanoid = new SceneNode { Type = "Humanoid", Name = "Humanoid", Health = 100, MaxHealth = 100 };
protectedModel.Children.Add(humanoid);
scene.Workspace.Children.Add(protectedModel);
var driver = new GameScript { Source = """
    local part = workspace.ProbePart
    assert(part.HiddenBox.Visible == false and part.HiddenBox:GetProperty("Visible") == false)
    for _, className in ipairs({"SelectionBox", "SelectionSphere", "ForceField"}) do
        local node = Instance.new(className, part)
        node:SetProperty("Name", "Probe" .. className)
        assert(node.Visible == true and node:GetProperty("Visible") == true)
        local changes = 0
        node:GetPropertyChangedSignal("Visible"):Connect(function() changes = changes + 1 end)
        local child = Instance.new("Folder", node)
        child:SetProperty("Name", "Visible")
        assert(node.Visible == true and node:FindFirstChild("Visible") == child)
        node.Visible = false
        assert(node.Visible == false and node:GetProperty("Visible") == false)
        node.Visible = false
        node.Visible = "invalid"
        assert(node.Visible == false and changes == 1)
        node:SetProperty("Visible", true)
        assert(node.Visible == true and changes == 2)
        node.Visible = false
        local clone = node:Clone()
        assert(clone.Visible == false)
        clone:Destroy()
    end
    local model = workspace.ProtectedModel
    local field = Instance.new("ForceField", model)
    field.Visible = false
    model.Humanoid:TakeDamage(25)
    assert(model.Humanoid.Health == 100)
    field:Destroy()
    model.Humanoid:TakeDamage(25)
    assert(model.Humanoid.Health == 75)
    print("ADORNMENT_VISIBLE_OK")
    """ };
scene.Scripts.Add(driver);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(driver.Id);
if (!logs.Contains("ADORNMENT_VISIBLE_OK")) throw new Exception(string.Join("\n", logs));
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var nodes = restored.Workspace.Children.Single(n => n.Name == "ProbePart").Children;
foreach (var name in new[] { "HiddenBox", "ProbeSelectionBox", "ProbeSelectionSphere", "ProbeForceField" })
    if (nodes.Single(n => n.Name == name).Visible) throw new Exception(name + " failed to persist visibility.");
Console.WriteLine("Adornment Visible smoke passed.");
