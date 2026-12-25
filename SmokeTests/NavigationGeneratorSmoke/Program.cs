using BullerStudio.Models;
using BullerStudio.Services;
using System.IO;

var project = new GameProject();
var source = """
local folder = Instance.new("Folder", workspace)
folder.Name = "Navigation"
local g = Instance.new("NavigationGenerator", folder)
g.Name = "Generator"
assert(g.Parent == folder and g:IsA("NavigationGenerator") and g:IsA("Instance"), "parent/class contract")
assert(g.Enabled == true and g.GenerationScope == Enum.NavigationGenerationScope.All and g.Radius == 32, "defaults")
assert(g.Position == Vector3.zero and g.WorldPosition == Vector3.zero and g.CFrame == CFrame.identity and g.WorldCFrame == CFrame.identity, "geometry defaults")
local signals = {c=0,e=0,s=0,p=0,r=0}
g:GetPropertyChangedSignal("CFrame"):Connect(function() signals.c = signals.c + 1 end)
g:GetPropertyChangedSignal("Enabled"):Connect(function() signals.e = signals.e + 1 end)
g:GetPropertyChangedSignal("GenerationScope"):Connect(function() signals.s = signals.s + 1 end)
g:GetPropertyChangedSignal("Position"):Connect(function() signals.p = signals.p + 1 end)
g:GetPropertyChangedSignal("Radius"):Connect(function() signals.r = signals.r + 1 end)
g.CFrame = CFrame.new(4, 5, 6); g.CFrame = CFrame.new(4, 5, 6)
g.Enabled = false; g.GenerationScope = Enum.NavigationGenerationScope.Include; g.Radius = 128
g.Position = Vector3.new(7, 8, 9)
assert(g.Position == Vector3.new(7,8,9) and g.WorldPosition == g.Position and g.CFrame.Position == g.Position, "typed writes")
task.wait(.01)
g.CFrame = CFrame.new(10, 11, 12); g.Enabled = true; g.GenerationScope = Enum.NavigationGenerationScope.Agent; g.Radius = 256; g.Position = Vector3.new(1,2,3)
g.CFrame = CFrame.new(10, 11, 12); g.Enabled = true; g.GenerationScope = Enum.NavigationGenerationScope.Agent; g.Radius = 256; g.Position = Vector3.new(1,2,3)
assert(signals.c == 6 and signals.e == 2 and signals.s == 2 and signals.p == 6 and signals.r == 2, "signals and dedup")
assert(not pcall(function() g.Enabled = 1 end), "invalid Enabled accepted")
assert(not pcall(function() g.GenerationScope = "Bad" end), "invalid GenerationScope accepted")
assert(not pcall(function() g.Radius = 1.5 end), "fractional Radius accepted")
assert(not pcall(function() g.Radius = -1 end), "negative Radius accepted")
assert(not pcall(function() g.CFrame = Vector3.zero end), "invalid CFrame accepted")
assert(not pcall(function() g.WorldPosition = Vector3.zero end), "WorldPosition writable")
local clone = folder:Clone(); local cg = clone.Generator
assert(cg.Enabled and cg.GenerationScope == Enum.NavigationGenerationScope.Agent and cg.Radius == 256 and cg.Position == Vector3.new(1,2,3), "clone state")
local model = Instance.new("Model", workspace); model.Name = "Spatial"
model:PivotTo(CFrame.new(20, 0, 0) * CFrame.Angles(0, math.rad(90), 0))
local spatial = Instance.new("NavigationGenerator", model); spatial.Name = "SpatialGenerator"; spatial.CFrame = CFrame.new(1, 0, 0)
assert(spatial.Position == Vector3.new(1,0,0) and spatial.CFrame.Position == spatial.Position, "CFrame/Position authoritative local state")
assert((spatial.WorldPosition - Vector3.new(20, 0, -1)).Magnitude < .001 and (spatial.WorldCFrame.Position - spatial.WorldPosition).Magnitude < .001, "spatial world composition")
local model2 = Instance.new("Model", workspace); model2.Name = "Spatial2"
model2:PivotTo(CFrame.new(30, 2, 0) * CFrame.Angles(0, -math.rad(90), 0))
spatial.Parent = model2
assert(spatial.CFrame == CFrame.new(1,0,0) and spatial.Position == Vector3.new(1,0,0), "parent change altered authoritative local values")
assert((spatial.WorldPosition - Vector3.new(30, 2, 1)).Magnitude < .001 and (spatial.WorldCFrame.Position - spatial.WorldPosition).Magnitude < .001, "reparented world composition")
model2:PivotTo(CFrame.new(40, 4, 0) * CFrame.Angles(0, -math.rad(90), 0))
assert((spatial.WorldPosition - Vector3.new(40, 4, 1)).Magnitude < .001, "world transform stale after model pivot")
spatial.Parent = model
assert(spatial.CFrame == CFrame.new(1,0,0) and (spatial.WorldPosition - Vector3.new(20, 0, -1)).Magnitude < .001, "second parent change failed")
print("NAVIGATION_GENERATOR_AUTHORING_OK")
""";
var reload = new GameScript { Source = "local g=game.Workspace.Navigation.Generator; assert(g.Radius==256 and g.Enabled and g.GenerationScope==Enum.NavigationGenerationScope.Agent and g.Position==Vector3.new(1,2,3), 'fresh reload'); print('NAVIGATION_GENERATOR_RELOAD_OK')" };
var script = new GameScript { Source = source };
project.Scripts.Add(script); GameProjectStore.EnsureProject(project);
var logs = new List<string>(); var runtime = new LuaXRuntime(project, output: logs.Add); runtime.Run(script.Id); runtime.Update(.05f); if (!logs.Contains("NAVIGATION_GENERATOR_AUTHORING_OK")) throw new Exception("authoring: " + string.Join(" | ", logs));
var authored = GameProjectStore.Flatten(project).Single(n => n.Type == "NavigationGenerator" && n.Name == "Generator");
if (authored.NavigationGenerator is not { Enabled: true, GenerationScope: "Agent", Radius: 256 } || !authored.Position.SequenceEqual([1,2,3])) throw new Exception("model sync failed");
project.Scripts.Add(reload); GameProjectStore.EnsureProject(project);
var path = Path.Combine(Path.GetTempPath(), "buller-navigation-generator-" + Guid.NewGuid().ToString("N")); project.ProjectPath = path;
try
{
    await GameProjectStore.SaveAsync(project); var loaded = await GameProjectStore.LoadAsync(path); var freshLogs = new List<string>();
    var fresh = new LuaXRuntime(loaded, output: freshLogs.Add); fresh.Run(reload.Id);
    if (!freshLogs.Contains("NAVIGATION_GENERATOR_RELOAD_OK")) throw new Exception(string.Join(" | ", freshLogs));
}
finally { if (Directory.Exists(path)) Directory.Delete(path, true); }
Console.WriteLine("NavigationGenerator smoke passed.");
