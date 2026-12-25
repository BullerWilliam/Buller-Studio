using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

await MainAsync();
return;

async Task MainAsync()
{

var scene = new GameProject();
var sequence = new SceneNode { Type = "KeyframeSequence", Name = "WalkClip" };
var model = new SceneNode { Type = "Model", Name = "Actor" };
var controller = new SceneNode { Type = "AnimationController", Name = "Controller" };
var animator = new SceneNode { Type = "Animator", Name = "Animator" };
controller.Children.Add(animator); model.Children.Add(controller);
var animation = new SceneNode { Type = "Animation", Name = "Walk", AnimationId = "" };
scene.Workspace.Children.AddRange([sequence, model, animation]);
var script = new GameScript { Source = """
    local sequence = workspace.WalkClip
    sequence.Loop = true
    sequence.Priority = Enum.AnimationPriority.Action
    local start = Instance.new("Keyframe", sequence)
    start.Time = 0
    local finish = Instance.new("Keyframe", sequence)
    finish.Time = 1
    local animation = workspace.Walk
    local changed = 0
    animation:GetPropertyChangedSignal("AnimationId"):Connect(function(...) assert(select("#",...)==0);changed = changed + 1 end)
    animation.AnimationId = "WalkClip"
    assert(changed == 1 and animation.AnimationId == "WalkClip" and animation:GetProperty("AnimationId") == "WalkClip")
    animation.AnimationId="WalkClip";assert(changed==1)
    assert(not pcall(function() animation.AnimationId=42 end))
    local animator = workspace.Actor.Controller.Animator
    local track = animator:LoadAnimation(animation)
    assert(track.Length == 1 and track.Looped and track.Priority == Enum.AnimationPriority.Action)
    track:Play(0)
    task.wait(.25)
    assert(track.IsPlaying and track.TimePosition > 0 and animator:GetTrackByAnimationId("WalkClip") == track)
    track:Stop()
    assert(not track.IsPlaying)
    print("ANIMATION_INSTANCE_LIFECYCLE_OK")
    """ };
scene.Scripts.Add(script);
var output = new List<string>();
var runtime = new LuaXRuntime(scene, output: output.Add);
runtime.Run(script.Id);
for (var i = 0; i < 40; i++) runtime.Update(.05f);
if (!output.Contains("ANIMATION_INSTANCE_LIFECYCLE_OK")) throw new Exception(string.Join(" | ", output));
if(animation.AnimationId!="WalkClip")throw new Exception("AnimationId did not update live model.");
var clone = GameProjectStore.CloneSubtree(animation, out _)!;
if (clone.AnimationId != "WalkClip" || clone.Type != "Animation") throw new Exception("Animation clone lost AnimationId.");
var loaded = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(loaded);
if (loaded.Workspace.Children.Single(n => n.Name == "Walk").AnimationId != "WalkClip") throw new Exception("Animation JSON load lost AnimationId.");
var savePath = Path.Combine(Path.GetTempPath(), "buller-animation-" + Guid.NewGuid().ToString("N"));
scene.ProjectPath = savePath;
try
{
    await GameProjectStore.SaveAsync(scene);
    var diskLoaded = await GameProjectStore.LoadAsync(savePath);
    if (diskLoaded.Workspace.Children.Single(n => n.Name == "Walk").AnimationId != "WalkClip") throw new Exception("Animation SaveAsync/LoadAsync lost AnimationId.");
}
finally
{
    if (Directory.Exists(savePath)) Directory.Delete(savePath, true);
}
Console.WriteLine("Animation instance lifecycle smoke passed.");

}
