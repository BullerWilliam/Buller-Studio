using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Workspace.Gravity = 0;
var sensor = new SceneNode { Type = "Part", Name = "Sensor", Anchored = true, CanCollide = false, Size = [2,2,2] };
var probe = new SceneNode { Type = "Part", Name = "Probe", Anchored = false, CanCollide = false, Position = [-3,0,0], Size = [1,1,1], Velocity = [20,0,0] };
var tweenProbe = new SceneNode { Type = "Part", Name = "TweenProbe", Anchored = true, CanCollide = false, Position = [0,20,0] };
var expiring = new SceneNode { Type = "Part", Name = "Expiring", Anchored = true, CanCollide = false, Position = [0,30,0] };
scene.Workspace.Children.AddRange([sensor, probe, tweenProbe, expiring]);
var script = new GameScript { Source = """
local run = game:GetService("RunService")
run.PreAnimation:Connect(function(dt) assert(dt == .125); print("PHASE_PRE_ANIMATION") end)
run.Stepped:Connect(function(t,dt) assert(dt == .125); print("PHASE_STEPPED") end)
run.PreSimulation:Connect(function(dt) assert(dt == .125); print("PHASE_PRE") end)
run.PostSimulation:Connect(function(dt) assert(dt == .125); print("PHASE_POST",workspace.TweenProbe.Position.X) end)
run.Heartbeat:Connect(function(dt) assert(dt == .125); print("PHASE_HEARTBEAT") end)
run.PreRender:Connect(function(dt) assert(dt == .125); print("PHASE_PRE_RENDER") end)
run.RenderStepped:Connect(function(dt) assert(dt == .125); print("PHASE_RENDER") end)
workspace.Sensor.Touched:Connect(function(hit) if hit==workspace.Probe then print("TOUCH_START") end end)
workspace.Sensor.TouchEnded:Connect(function(hit) if hit==workspace.Probe then print("TOUCH_END") end end)
local tween=game:GetService("TweenService"):Create(workspace.TweenProbe,TweenInfo.new(.25,Enum.EasingStyle.Linear,Enum.EasingDirection.In),{Position=Vector3.new(10,20,0)})
tween.Completed:Connect(function(state) assert(state=="Completed");print("TWEEN_DONE") end)
tween:Play()
game:GetService("Debris"):AddItem(workspace.Expiring,.25)
task.delay(.25,function() print("DELAY_DONE") end)
task.spawn(function() local elapsed=task.wait(.25); assert(elapsed>=.25); print("WAIT_DONE") end)
print("READY")
""" };
scene.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(script.Id);
var physics = new PhysicsSimulationService(scene, node =>
{
    runtime.SynchronizeExternalProperty(node, "Position");
    runtime.SynchronizeExternalProperty(node, "Velocity");
});
var combined = typeof(LuaXRuntime).GetMethod("UpdateAfterPhysicsWithContacts", [typeof(float)]);
void FinishHostFrame()
{
    if (combined is not null) combined.Invoke(runtime, [.125f]);
    else
    {
        runtime.UpdateTouched(.125f);
        runtime.UpdateAfterPhysics(.125f);
    }
}
void Frame()
{
    runtime.UpdateBeforePhysics(.125f);
    physics.Step(.125f);
    FinishHostFrame();
}
void AssertPhases(IEnumerable<string> expected)
{
    var actual = logs.Where(s => s.StartsWith("PHASE_", StringComparison.Ordinal)).ToArray();
    if (!actual.SequenceEqual(expected))
        throw new Exception("PlayerWindow phase sequence mismatch: " + string.Join(" | ", actual) + "; all logs: " + string.Join(" | ", logs));
}
string[] first = ["PHASE_PRE_ANIMATION","PHASE_STEPPED","PHASE_PRE","PHASE_POST\t5","PHASE_HEARTBEAT","PHASE_PRE_RENDER","PHASE_RENDER"];
string[] second = ["PHASE_PRE_ANIMATION","PHASE_STEPPED","PHASE_PRE","PHASE_POST\t10","PHASE_HEARTBEAT","PHASE_PRE_RENDER","PHASE_RENDER"];
Frame();
AssertPhases(first);
if (logs.Count(s=>s=="TOUCH_START") != 1 || logs.Contains("TOUCH_END") || logs.Contains("DELAY_DONE") || logs.Contains("WAIT_DONE") || logs.Contains("TWEEN_DONE"))
    throw new Exception("First host frame advanced timers early or missed contact: " + string.Join(" | ", logs));
if (!scene.Workspace.Children.Contains(expiring) || Math.Abs(tweenProbe.Position[0]-5)>.001f)
    throw new Exception("First host frame advanced debris or tween incorrectly.");
runtime.SetSimulationPaused(true);
var count = logs.Count;
runtime.UpdateBeforePhysics(.125f);
if (combined is not null) FinishHostFrame();
if (logs.Count != count || !scene.Workspace.Children.Contains(expiring) || Math.Abs(tweenProbe.Position[0]-5)>.001f)
    throw new Exception("Paused host frame advanced runtime work.");
runtime.SetSimulationPaused(false);
Frame();
AssertPhases(first.Concat(second));
foreach (var marker in new[]{"TOUCH_START","TOUCH_END","DELAY_DONE","WAIT_DONE","TWEEN_DONE"})
    if (logs.Count(s=>s==marker)!=1) throw new Exception("Expected exactly one " + marker + ": " + string.Join(" | ",logs));
if (scene.Workspace.Children.Contains(expiring) || Math.Abs(tweenProbe.Position[0]-10)>.001f)
    throw new Exception("Second host frame did not complete debris and tween.");
if (logs.Any(s=>s.Contains("callback:", StringComparison.Ordinal)||s.Contains("assertion failed",StringComparison.Ordinal)))
    throw new Exception(string.Join(" | ",logs));
var touch = logs.IndexOf("TOUCH_START");
if (touch < logs.IndexOf("PHASE_POST\t5") || touch > logs.IndexOf("PHASE_HEARTBEAT"))
    throw new Exception("Contact was not processed between PostSimulation and Heartbeat.");
Console.WriteLine("PLAYER_FRAME_ONCE_OK");
