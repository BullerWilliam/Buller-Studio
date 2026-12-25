using BullerStudio.Models;
using BullerStudio.Services;
using System.IO;

var project = new GameProject();
var script = new GameScript { Source = """
local p = Instance.new("Part", workspace)
local m = Instance.new("NavigationModifier", p)
assert(m.Parent == p and m:IsA("NavigationModifier") and m:IsA("Instance"), "parent/class contract")
local detached = Instance.new("NavigationModifier", workspace)
assert(detached.Parent == nil, "invalid Workspace parent accepted")
local duplicate = Instance.new("NavigationModifier", p)
assert(duplicate.Parent == nil, "duplicate child accepted")
assert(m.ClearanceScale == 1 and m.Label == "" and m.Mode == Enum.NavigationModifierMode.Obstacle, "defaults")
local labelSignals, modeSignals, scaleSignals = 0, 0, 0
m:GetPropertyChangedSignal("Label"):Connect(function() labelSignals = labelSignals + 1 end)
m:GetPropertyChangedSignal("Mode"):Connect(function() modeSignals = modeSignals + 1 end)
m:GetPropertyChangedSignal("ClearanceScale"):Connect(function() scaleSignals = scaleSignals + 1 end)
m.Label = "Wall"; m.Label = "Wall"
m:SetProperty("label", "Wall")
m.Mode = Enum.NavigationModifierMode.Excluded; m.ClearanceScale = 1.5
assert(m:GetProperty("Label") == "Wall" and m:GetProperty("Mode") == Enum.NavigationModifierMode.Excluded and m:GetProperty("ClearanceScale") == 1.5, "reads")
assert(labelSignals == 1 and modeSignals == 1 and scaleSignals == 1, "duplicate signals")
assert(not pcall(function() m.Label = 4 end), "invalid Label accepted")
assert(not pcall(function() m.ClearanceScale = -1 end), "negative scale accepted")
assert(not pcall(function() m.ClearanceScale = "bad" end), "non-number scale accepted")
assert(not pcall(function() m.Mode = "Bad" end), "invalid mode accepted")
task.wait(.01)
assert(labelSignals == 1 and modeSignals == 1 and scaleSignals == 1, "signals changed after wait")
local clone = m:Clone()
assert(clone.ClearanceScale == 1.5 and clone.Label == "Wall" and clone.Mode == Enum.NavigationModifierMode.Excluded, "clone")
print("NAVIGATION_MODIFIER_AUTHORING_OK")
""" };
project.Scripts.Add(script);
GameProjectStore.EnsureProject(project);
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(script.Id);
runtime.Update(.05f);
if (!logs.Contains("NAVIGATION_MODIFIER_AUTHORING_OK")) throw new Exception(string.Join(" | ", logs));
var authored = GameProjectStore.Flatten(project).Single(n => n.Type == "NavigationModifier");
if (authored.NavigationModifier is not { ClearanceScale: 1.5f, Label: "Wall", Mode: "Excluded" }) throw new Exception("model sync failed");
var folder = Path.Combine(Path.GetTempPath(), "buller-navigation-modifier-" + Guid.NewGuid().ToString("N"));
project.ProjectPath = folder;
try
{
    await GameProjectStore.SaveAsync(project);
    var loaded = await GameProjectStore.LoadAsync(folder);
    var saved = GameProjectStore.Flatten(loaded).Single(n => n.Type == "NavigationModifier");
    if (saved.NavigationModifier is not { ClearanceScale: 1.5f, Label: "Wall", Mode: "Excluded" }) throw new Exception("disk persistence failed");
}
finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
Console.WriteLine("NavigationModifier smoke passed.");
