using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;
var scene = new GameProject();
var lua = new GameScript { Source = """
    local clip = Instance.new("CurveAnimation", workspace)
    assert(clip:IsA("AnimationClip") and clip.Length == 0)
    clip:SetProperty("Loop", true)
    clip:SetProperty("Priority", Enum.AnimationPriority.Action)
    local folder = Instance.new("Folder", clip)
    folder:SetProperty("Name", "Length")
    assert(clip.Length == 0 and clip:FindFirstChild("Length") == folder)
    local part = Instance.new("Part")
    part:SetProperty("Parent", folder)
    assert(part.Parent == nil)
    local detached = Instance.new("CurveAnimation")
    local branch = Instance.new("Folder", detached)
    part:SetProperty("Parent", branch)
    assert(part.Parent == nil)
    local marker = Instance.new("MarkerCurve", clip)
    marker:InsertMarkerAtTime(3, "end")
    assert(clip.Length == 3)
    clip.Length = 12
    assert(clip.Length == 3)
    local copy = clip:Clone()
    assert(copy.Length == 3)
    marker:RemoveMarkerAtIndex(1)
    assert(clip.Length == 0 and copy.Length == 3)
    print("CURVE_ANIMATION_OK")
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("CURVE_ANIMATION_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
if (!restored.Workspace.Children.Any(node => node.Type == "CurveAnimation" && node.KeyframeSequenceLooped && node.KeyframeSequencePriority == "Action")) throw new Exception("Roundtrip");
