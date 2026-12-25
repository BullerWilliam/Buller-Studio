using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var script = new GameScript { Source = """
local mesh = Instance.new("MeshPart", workspace)
local target = Instance.new("Bone", mesh)
local driver = Instance.new("Bone", mesh)
target.Name = "Target"; driver.Name = "Driver"
local behavior = Instance.new("FollowRotationBoneBehavior", target)
local detached = Instance.new("FollowRotationBoneBehavior", workspace)
assert(detached.Parent == nil, "invalid Workspace parent accepted")
assert(behavior.Parent == target and behavior:IsA("FollowRotationBoneBehavior") and behavior:IsA("Instance"), "parent/class")
assert(behavior.CounterRotate == false and behavior.Weight == .5 and behavior.Driver == nil, "defaults")
local counterSignals, driverSignals, weightSignals = 0, 0, 0
behavior:GetPropertyChangedSignal("CounterRotate"):Connect(function() counterSignals = counterSignals + 1 end)
behavior:GetPropertyChangedSignal("Driver"):Connect(function() driverSignals = driverSignals + 1 end)
behavior:GetPropertyChangedSignal("Weight"):Connect(function() weightSignals = weightSignals + 1 end)
behavior.CounterRotate = true; behavior.CounterRotate = true
behavior:SetProperty("weight", .75); behavior.Driver = driver; behavior.Driver = driver
assert(behavior:GetProperty("CounterRotate") == true and behavior:GetProperty("Weight") == .75 and behavior:GetProperty("Driver") == driver, "reads")
assert(counterSignals == 1 and driverSignals == 1 and weightSignals == 1, "signals")
assert(not pcall(function() behavior.CounterRotate = 1 end), "invalid boolean accepted")
assert(not pcall(function() behavior.Weight = 2 end), "invalid weight accepted")
assert(not pcall(function() behavior.Driver = "bad" end), "invalid driver accepted")
local clone = mesh:Clone(); local clonedBehavior = clone:FindFirstChild("FollowRotationBoneBehavior", true)
assert(clonedBehavior and clonedBehavior.Driver == clone:FindFirstChild(driver.Name, true), "clone reference")
task.wait(.01); assert(counterSignals == 1 and driverSignals == 1 and weightSignals == 1, "signals after wait")
behavior.CounterRotate = false; behavior.CounterRotate = false
behavior.Weight = .25; behavior.Weight = .25
behavior.Driver = nil; behavior.Driver = nil
assert(counterSignals == 2 and driverSignals == 2 and weightSignals == 2, "second writes after wait")
behavior.CounterRotate = true; behavior.Weight = .75; behavior.Driver = driver
assert(counterSignals == 3 and driverSignals == 3 and weightSignals == 3, "restore after wait")
print("FOLLOW_ROTATION_BONE_AUTHORING_OK")
""" };
project.Scripts.Add(script);
GameProjectStore.EnsureProject(project);
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(script.Id); runtime.Update(.05f);
if (!logs.Contains("FOLLOW_ROTATION_BONE_AUTHORING_OK")) throw new Exception(string.Join(" | ", logs));
var authored = GameProjectStore.Flatten(project).Single(n => n.Type == "FollowRotationBoneBehavior");
if (authored.FollowRotationBoneBehavior is not { CounterRotate: true, Weight: .75f } || string.IsNullOrEmpty(authored.FollowRotationBoneBehavior.DriverId)) throw new Exception("model sync failed");
var folder = Path.Combine(Path.GetTempPath(), "buller-follow-rotation-" + Guid.NewGuid().ToString("N"));
project.ProjectPath = folder;
try
{
    await GameProjectStore.SaveAsync(project);
    var loaded = await GameProjectStore.LoadAsync(folder);
    var loadedBehavior = GameProjectStore.Flatten(loaded).Single(n => n.Type == "FollowRotationBoneBehavior");
    if (loadedBehavior.FollowRotationBoneBehavior is not { CounterRotate: true, Weight: .75f } || string.IsNullOrEmpty(loadedBehavior.FollowRotationBoneBehavior.DriverId)) throw new Exception("disk persistence failed");
    var destroy = new GameScript { Source = """
local mesh=workspace.MeshPart; local behavior=mesh.Target.FollowRotationBoneBehavior; local driver=mesh.Driver
assert(behavior.Driver==driver,"reloaded driver reference")
local signals=0
behavior:GetPropertyChangedSignal("Driver"):Connect(function() signals=signals+1 end)
driver:Destroy(); assert(behavior.Driver==nil,"destroyed driver reference retained")
assert(signals==1,"destroy signal")
print("FOLLOW_ROTATION_BONE_DESTROY_OK")
""" };
    loaded.Scripts.Add(destroy);
    var reloadLogs = new List<string>();
    var reloadRuntime = new LuaXRuntime(loaded, output: reloadLogs.Add);
    reloadRuntime.Run(destroy.Id); reloadRuntime.Update(.05f);
    if (!reloadLogs.Contains("FOLLOW_ROTATION_BONE_DESTROY_OK")) throw new Exception(string.Join(" | ", reloadLogs));
    await GameProjectStore.SaveAsync(loaded);
    var final = await GameProjectStore.LoadAsync(folder);
    if (GameProjectStore.Flatten(final).Single(n => n.Type == "FollowRotationBoneBehavior").FollowRotationBoneBehavior is not { DriverId: "" }) throw new Exception("destroyed driver persisted");
    var finalBehavior = GameProjectStore.Flatten(final).Single(n => n.Type == "FollowRotationBoneBehavior");
    finalBehavior.FollowRotationBoneBehavior!.DriverId = Guid.NewGuid().ToString();
    GameProjectStore.EnsureProject(final);
    if (finalBehavior.FollowRotationBoneBehavior.DriverId != "") throw new Exception("invalid saved DriverId not cleaned");
}
finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
Console.WriteLine("FollowRotationBoneBehavior smoke passed (authoring only; no bone solver).");
