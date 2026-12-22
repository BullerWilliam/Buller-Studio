using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local function named(class, name, parent)
        local item = Instance.new(class, parent)
        item:SetProperty("Name", name)
        return item
    end
    local source = named("Folder", "SourceTree", workspace)
    local target = named("Folder", "Target", source)
    local shared = named("Folder", "SharedTarget", workspace)
    local link = named("ObjectValue", "InteriorLink", source)
    local exterior = named("ObjectValue", "ExteriorLink", source)
    link.Value = target
    exterior.Value = shared
    local clone = source:Clone()
    clone:SetProperty("Name", "ClonedTree")
    clone:SetProperty("Parent", workspace)
    local newTarget = clone:FindFirstChild("Target")
    assert(newTarget and newTarget ~= target, "clone target identity")
    assert(clone:FindFirstChild("InteriorLink").Value == newTarget and link.Value == target, "internal remap")
    assert(clone:FindFirstChild("ExteriorLink").Value == shared and exterior.Value == shared, "external reference")
    print("OBJECT_VALUE_CLONE_OK")
    """, "OBJECT_VALUE_CLONE_OK");

var serialized = JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions);
var reloaded = JsonSerializer.Deserialize<GameProject>(serialized, GameProjectStore.JsonOptions)!;
var rawSource = Child(reloaded.Workspace, "SourceTree");
var rawClone = Child(reloaded.Workspace, "ClonedTree");
var rawShared = Child(reloaded.Workspace, "SharedTarget");
var rawSourceTarget = Child(rawSource, "Target");
var rawCloneTarget = Child(rawClone, "Target");
if (string.IsNullOrWhiteSpace(rawSourceTarget.Id) || string.IsNullOrWhiteSpace(rawCloneTarget.Id)
    || string.IsNullOrWhiteSpace(rawShared.Id) || rawSourceTarget.Id == rawCloneTarget.Id
    || Child(rawSource, "InteriorLink").ObjectValueId != rawSourceTarget.Id
    || Child(rawClone, "InteriorLink").ObjectValueId != rawCloneTarget.Id
    || Child(rawSource, "ExteriorLink").ObjectValueId != rawShared.Id
    || Child(rawClone, "ExteriorLink").ObjectValueId != rawShared.Id)
    throw new Exception("Raw saved clone target IDs were not remapped or retained as expected.");
GameProjectStore.EnsureProject(reloaded);
Run(reloaded, """
    local source = assert(workspace:FindFirstChild("SourceTree"))
    local clone = assert(workspace:FindFirstChild("ClonedTree"))
    local shared = assert(workspace:FindFirstChild("SharedTarget"))
    local oldTarget = assert(source:FindFirstChild("Target"))
    local newTarget = assert(clone:FindFirstChild("Target"))
    local oldLink = assert(source:FindFirstChild("InteriorLink"))
    local newLink = assert(clone:FindFirstChild("InteriorLink"))
    local exterior = assert(clone:FindFirstChild("ExteriorLink"))
    assert(oldTarget ~= newTarget and oldLink.Value == oldTarget and newLink.Value == newTarget, "persisted internal identities")
    assert(exterior.Value == shared and source:FindFirstChild("ExteriorLink").Value == shared, "persisted external identity")
    local clears, generic, others = 0, 0, 0
    newLink.Changed:Connect(function(...)
        assert(select("#", ...) == 1 and (...) == nil, "expected one nil argument")
        clears = clears + 1
    end)
    newLink:GetPropertyChangedSignal("Value"):Connect(function(...)
        assert(select("#", ...) == 0)
        generic = generic + 1
    end)
    oldLink.Changed:Connect(function() others = others + 1 end)
    exterior.Changed:Connect(function() others = others + 1 end)
    newTarget:Destroy()
    assert(clears == 1 and generic == 1 and others == 0, "destroy notification scope")
    assert(newLink.Value == nil and oldLink.Value == oldTarget and exterior.Value == shared, "destroy reference scope")
    print("OBJECT_VALUE_RELOAD_DESTROY_OK")
    """, "OBJECT_VALUE_RELOAD_DESTROY_OK");

static SceneNode Child(SceneNode node, string name) =>
    node.Children.Single(child => child.Name == name);

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception($"Expected {sentinel}:" + Environment.NewLine + string.Join(Environment.NewLine, logs));
}
