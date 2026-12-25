using System.IO;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local binding = Instance.new("AnimationBinding", workspace)
    local target = Instance.new("Folder", workspace)
    local slotChanges, targetChanges = 0, 0
    binding:GetPropertyChangedSignal("SlotName"):Connect(function() slotChanges = slotChanges + 1 end)
    binding:GetPropertyChangedSignal("Target"):Connect(function() targetChanges = targetChanges + 1 end)
    assert(binding:IsA("AnimationBinding") and binding:IsA("Instance"), "official IsA hierarchy")
    assert(binding.Parent==workspace,"workspace parent")
    assert(binding.SlotName == "" and binding.Target == nil, "defaults")
    binding.SlotName = "UpperBody"
    assert(binding.SlotName == "UpperBody" and slotChanges == 1, "direct SlotName")
    binding.SlotName = "UpperBody"
    assert(slotChanges == 1, "identical SlotName dedup")
    binding:SetProperty("Target", target)
    assert(binding.Target == target and targetChanges == 1, "SetProperty Target")
    binding.Target = target
    assert(targetChanges == 1, "identical Target dedup")
    local ok = pcall(function() binding:SetProperty("SlotName", 7) end)
    assert(not ok and binding.SlotName == "UpperBody", "SlotName strict type")
    ok = pcall(function() binding.Target = "bad" end)
    assert(not ok and binding.Target == target, "Target strict reference")
    target:Destroy()
    assert(binding.Target == nil and targetChanges == 2, "destroy clears target and signals")
    local reserved = Instance.new("AnimationBinding", workspace)
    reserved:SetProperty("Target", workspace)
    workspace:Destroy()
    assert(reserved.Target == workspace, "failed reserved destroy retains target")
    print("ANIMATION_BINDING_EXACT_OK")
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["ANIMATION_BINDING_EXACT_OK", $"{lua.Name} finished."]))
    throw new Exception("AnimationBinding smoke failed:" + Environment.NewLine + string.Join(Environment.NewLine, logs));

var cloneProject = new GameProject();
var source = new SceneNode { Type = "Folder", Name = "Source" };
var outsideTarget = new SceneNode { Type = "Folder", Name = "Outside" };
var outsideBinding = new SceneNode { Type = "AnimationBinding", Name = "OutsideBinding", AnimationBinding = new AnimationBindingData { SlotName = "External", TargetId = outsideTarget.Id } };
var childTarget = new SceneNode { Type = "Folder", Name = "Target" };
var childBinding = new SceneNode { Type = "AnimationBinding", Name = "Binding", AnimationBinding = new AnimationBindingData { SlotName = "Head", TargetId = childTarget.Id } };
source.Children.Add(childTarget); source.Children.Add(childBinding); source.Children.Add(outsideBinding); cloneProject.Workspace.Children.Add(source); cloneProject.Workspace.Children.Add(outsideTarget);
var clone = GameProjectStore.CloneSubtree(source, out var ids) ?? throw new Exception("clone failed");
var clonedBinding = clone.Children.Single(n => n.Name == "Binding");
if (clonedBinding.AnimationBinding?.TargetId != clone.Children.Single(n => n.Name == "Target").Id || ids[childTarget.Id] != clonedBinding.AnimationBinding.TargetId)
    throw new Exception("AnimationBinding clone remap failed");
var clonedOutsideBinding = clone.Children.Single(n => n.Name == "OutsideBinding");
if (clonedOutsideBinding.AnimationBinding?.TargetId != outsideTarget.Id) throw new Exception("AnimationBinding external reference changed");

var persisted = new GameProject();
var persistedTarget = new SceneNode { Type = "Folder", Name = "PersistedTarget" };
var persistedBinding = new SceneNode { Type = "AnimationBinding", Name = "Binding", AnimationBinding = new AnimationBindingData { SlotName = "Head", TargetId = persistedTarget.Id } };
persisted.Workspace.Children.Add(persistedTarget); persisted.Workspace.Children.Add(persistedBinding);
GameProjectStore.EnsureProject(persisted);
var folder = Path.Combine(Path.GetTempPath(), "buller-animation-binding-" + Guid.NewGuid().ToString("N"));
persisted.ProjectPath = folder;
await GameProjectStore.SaveAsync(persisted);
var reload = await GameProjectStore.LoadAsync(folder);
var reloaded = reload.Workspace.Children.Single(n => n.Type == "AnimationBinding");
if (reloaded.AnimationBinding?.TargetId != reload.Workspace.Children.Single(n => n.Name == "PersistedTarget").Id) throw new Exception("AnimationBinding reload failed");
var reloadScript=new GameScript { Source="""
assert(workspace.Binding.SlotName=="Head" and workspace.Binding.Target==workspace.PersistedTarget,"live saved reference")
local parent=Instance.new("Folder",workspace)
local binding=Instance.new("AnimationBinding",parent); binding.SlotName="Gone"; assert(binding.Parent==parent,"folder parent"); parent:Destroy()
local ok=pcall(function() binding.SlotName="dead" end)
assert(not ok or binding.SlotName~="dead","stale binding setter mutated data")
print("ANIMATION_BINDING_RELOAD_RUNTIME_OK")
""" };
reload.Scripts.Add(reloadScript);var reloadLogs=new List<string>();new LuaXRuntime(reload,output:reloadLogs.Add).Run(reloadScript.Id);
if (!reloadLogs.Contains("ANIMATION_BINDING_RELOAD_RUNTIME_OK")) throw new Exception(string.Join(Environment.NewLine,reloadLogs));
reloaded.AnimationBinding.TargetId = "missing"; GameProjectStore.EnsureProject(reload);
if (reloaded.AnimationBinding.TargetId is not null) throw new Exception("AnimationBinding stale reload cleanup failed");
Directory.Delete(folder, true);
Console.WriteLine("ANIMATION_BINDING_JSON_CLONE_OK");
