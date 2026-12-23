using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var lua = new GameScript { Source = """
local clip = Instance.new("KeyframeSequence", workspace)
clip.Name = "PreAnimationClip"
clip.Loop = true
Instance.new("Keyframe", clip)
local ending = Instance.new("Keyframe", clip)
ending.Time = 3
local model = Instance.new("Model", workspace)
local controller = Instance.new("AnimationController", model)
local animator = Instance.new("Animator", controller)
local animation = Instance.new("Animation", workspace)
animation.AnimationId = "PreAnimationClip"
local track = animator:LoadAnimation(animation)
track:Play()
local run = game:GetService("RunService")
assert(typeof(run.PreAnimation) == "RBXScriptSignal", "PreAnimation signal missing")
local preAnimationCount = 0
local connection
connection = run.PreAnimation:Connect(function(dt, ...)
    assert(select("#", ...) == 0 and math.abs(dt - .125) < .000001)
    preAnimationCount = preAnimationCount + 1
    assert(math.abs(track.TimePosition - (preAnimationCount - 1) * .25) < .000001)
    track:AdjustSpeed(2)
    print("PREANIMATION", preAnimationCount)
    if preAnimationCount == 2 then
        connection:Disconnect()
        track:AdjustSpeed(3)
    end
end)
local frames = 0
run.PreSimulation:Connect(function(dt)
    frames = frames + 1
    assert(math.abs(dt - .125) < .000001)
    local expected = frames == 1 and .25 or frames == 2 and .625 or 1
    assert(math.abs(track.TimePosition - expected) < .000001, "animation did not advance before PreSimulation")
    assert(preAnimationCount == math.min(frames, 2))
    print("PRESIMULATION", frames)
end)
run.PostSimulation:Connect(function(dt)
    print("POSTSIMULATION", frames)
    if frames == 3 then
        assert(not connection.Connected)
        print("PREANIMATION_RUNTIME_OK")
    end
end)
""" };
project.Scripts.Add(lua);
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(lua.Id);
runtime.Update(.125f);
runtime.SetSimulationPaused(true);
runtime.Update(.125f);
runtime.UpdateBeforePhysics(.125f);
runtime.UpdateAfterPhysics(.125f);
runtime.SetSimulationPaused(false);
runtime.Update(.125f);
runtime.Update(.125f);
string[] expected = ["PREANIMATION\t1", "PRESIMULATION\t1", "POSTSIMULATION\t1", "PREANIMATION\t2", "PRESIMULATION\t2", "POSTSIMULATION\t2", "PRESIMULATION\t3", "POSTSIMULATION\t3", "PREANIMATION_RUNTIME_OK"];
var actual = logs.Where(s => s.StartsWith("PREANIMATION", StringComparison.Ordinal) || s.StartsWith("PRESIMULATION", StringComparison.Ordinal) || s.StartsWith("POSTSIMULATION", StringComparison.Ordinal)).ToArray();
if (!actual.SequenceEqual(expected) || logs.Any(s => s.Contains("assertion failed", StringComparison.Ordinal) || s.Contains("callback:", StringComparison.Ordinal)))
    throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("PREANIMATION_RUNTIME_OK");
