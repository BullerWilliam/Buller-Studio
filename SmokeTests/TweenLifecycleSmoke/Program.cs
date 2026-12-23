using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var part = new SceneNode { Type = "Part", Name = "TweenProbe", Position = [0,2,0], Anchored = true };
scene.Workspace.Children.Add(part);
var stateModule = new SceneNode { Type = "ModuleScript", Name = "TweenState" };
scene.ReplicatedStorage.Children.Add(stateModule);
scene.Scripts.Add(new GameScript { Id = stateModule.Id, Name = stateModule.Name, Source = "return {}" });
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
GameScript Run(string source)
{
    var prefix = "local state = require(game.ReplicatedStorage.TweenState); local probeTween = state.tween; ";
    var script = new GameScript { Source = prefix + source };
    scene.Scripts.Add(script);
    runtime.Run(script.Id);
    return script;
}
void Near(float expected)
{
    if (Math.Abs(part.Position[0]-expected) > .001f) throw new Exception("Expected position " + expected + ", got " + part.Position[0] + ": " + string.Join(" | ",logs));
}
var owner = Run("""
    local ts = game:GetService("TweenService")
    local part = workspace.TweenProbe
    probeTween = ts:Create(part,TweenInfo.new(.25,Enum.EasingStyle.Linear,Enum.EasingDirection.In),{Position=Vector3.new(10,2,0)})
    assert(typeof(probeTween)=="Tween" and probeTween.PlaybackState=="Begin")
    state.tween = probeTween
    probeTween.Completed:Connect(function(state) print("TWEEN_COMPLETE",state) end)
    probeTween:Play()
    print("TWEEN_READY")
    """);
if (!logs.Contains("TWEEN_READY")) throw new Exception(string.Join(" | ",logs));
runtime.Update(.125f);
Near(5);
Run("probeTween:Pause(); assert(probeTween.PlaybackState=='Paused')");
runtime.Update(.125f);
Near(5);
if (logs.Any(line=>line.StartsWith("TWEEN_COMPLETE",StringComparison.Ordinal))) throw new Exception("Pause fired Completed.");
Run("probeTween:Play()");
runtime.Update(.125f);
Near(10);
if (logs.Count(line=>line=="TWEEN_COMPLETE\tCompleted") != 1) throw new Exception(string.Join(" | ",logs));
Run("workspace.TweenProbe:SetProperty('Position',Vector3.new(0,2,0)); probeTween:Play()");
runtime.Update(.125f);
Near(5);
runtime.Update(.125f);
Near(10);
if (logs.Count(line=>line=="TWEEN_COMPLETE\tCompleted") != 2) throw new Exception("Completed replay did not fire again: " + string.Join(" | ",logs));
Run("workspace.TweenProbe:SetProperty('Position',Vector3.new(0,2,0)); probeTween:Play()");
runtime.Update(.125f);
Run("probeTween:Cancel(); assert(probeTween.PlaybackState=='Cancelled')");
runtime.Update(.125f);
Near(5);
if (logs.Count(line=>line=="TWEEN_COMPLETE\tCancelled") != 1) throw new Exception(string.Join(" | ",logs));
Run("probeTween:Play()");
runtime.Update(.125f);
Near(7.5f);
runtime.Update(.125f);
Near(10);
if (logs.Count(line=>line=="TWEEN_COMPLETE\tCompleted") != 3 || logs.Any(line=>line.Contains("assertion failed",StringComparison.OrdinalIgnoreCase))) throw new Exception(string.Join(" | ",logs));
scene.Scripts.Remove(owner);
Run("""
    workspace.TweenProbe:SetProperty("Position",Vector3.new(0,2,0))
    probeTween:Play()
    assert(probeTween.PlaybackState=="Completed")
    print("RETIRED_OWNER_REJECTED")
    """);
runtime.Update(.25f);
Near(0);
Run("""
    local part = Instance.new("Part",workspace)
    local tween = game:GetService("TweenService"):Create(part,TweenInfo.new(.25),{Position=Vector3.new(10,2,0)})
    assert(tween.PlaybackState=="Begin")
    part:Destroy()
    tween:Play()
    assert(tween.PlaybackState=="Begin")
    print("DESTROYED_TARGET_REJECTED")
    """);
runtime.Update(.25f);
if (!logs.Contains("RETIRED_OWNER_REJECTED") || !logs.Contains("DESTROYED_TARGET_REJECTED") || logs.Count(line=>line=="TWEEN_COMPLETE\tCompleted") != 3 || logs.Any(line=>line.Contains("assertion failed",StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(" | ",logs));
Console.WriteLine("Tween pause, resume, completion, cancellation, replay and inactive guards passed.");
