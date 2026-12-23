using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local detached = Instance.new("Folder", nil)
    assert(detached and detached.Parent==nil and not detached:IsDescendantOf(game), "explicit nil parent")
    local noArgument = Instance.new("Folder")
    assert(noArgument.Parent == nil)
    assert(workspace.CurrentCamera == nil)
    local cameraDependent = Instance.new("BlurEffect", workspace.CurrentCamera)
    assert(cameraDependent and cameraDependent.Parent==nil)
    local invalidTable = Instance.new("Folder", {})
    local invalidString = Instance.new("Folder", "no-id")
    local forged = Instance.new("Folder", {Id=workspace.Id})
    local legacyId = Instance.new("Folder", workspace.Id)
    assert(invalidTable.Parent==nil and invalidString.Parent==nil and forged.Parent==nil and legacyId.Parent==nil)
    local dead = Instance.new("Folder", workspace)
    dead:Destroy()
    assert(Instance.new("Folder", dead).Parent==nil)
    local invalidRoot = Instance.new("Part", game.Lighting)
    assert(invalidRoot.Parent==nil)
    detached.Name="DetachedRoot"
    local child = Instance.new("Part", detached)
    assert(child.Parent == detached and not child:IsDescendantOf(game))
    local copy = detached:Clone()
    assert(copy.Parent == nil and copy:FindFirstChildOfClass("Part") ~= child)
    copy:SetProperty("Name", "DetachedCopy")
    copy:SetProperty("Parent", workspace)
    assert(copy.Parent == workspace and copy:FindFirstChildOfClass("Part"):IsDescendantOf(game))
    detached:SetProperty("Parent", game.ReplicatedStorage)
    assert(detached.Parent == game.ReplicatedStorage)
    detached:SetProperty("Parent", child)
    assert(detached.Parent == game.ReplicatedStorage)
    child:SetProperty("Parent", nil)
    assert(child.Parent==nil and detached:FindFirstChildOfClass("Part")==nil)
    child:SetProperty("Parent", detached)
    assert(child.Parent==detached and detached:FindFirstChildOfClass("Part")==child)
    print("DETACHED_CONSTRUCTOR_OK")
    """, "DETACHED_CONSTRUCTOR_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local original=game.ReplicatedStorage.DetachedRoot
    local clone=workspace.DetachedCopy
    assert(original and clone and original:FindFirstChildOfClass("Part") ~= clone:FindFirstChildOfClass("Part"))
    assert(original:FindFirstChildOfClass("Part").Parent==original)
    print("DETACHED_RELOAD_OK")
    """, "DETACHED_RELOAD_OK");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception(string.Join(Environment.NewLine, logs));
    Console.WriteLine(sentinel);
}
