using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var frame = new SceneNode { Type = "Frame", Name = "Frame" };
project.Gui.Children[0].Children.Add(frame);
var script = new GameScript { Source = """
local frame=game.StarterGui.ScreenGui.Frame
local g=Instance.new("UIGradient");g.Name="Gradient";g.Parent=frame
local hits={Type=0,TileMode=0}
for name in pairs(hits) do g:GetPropertyChangedSignal(name):Connect(function()hits[name]=hits[name]+1 end) end
g.Type=Enum.GradientType.Radial;g.TileMode=Enum.GradientTileMode.Repeat
assert(g.Type=="Radial" and g.TileMode=="Repeat","initial modes")
assert(g:GetProperty("Type")=="Radial" and g:GetProperty("TileMode")=="Repeat","GetProperty mode reads")
assert(rawget(g,"Type")==nil and rawget(g,"TileMode")==nil,"direct writes left raw table shadows")
task.wait(.01)
g.Type=Enum.GradientType.Conical;g.TileMode=Enum.GradientTileMode.Mirror
assert(g:GetProperty("Type")=="Conical" and g:GetProperty("TileMode")=="Mirror","after-frame modes")
assert(rawget(g,"Type")==nil and rawget(g,"TileMode")==nil,"after-frame writes left raw table shadows")
task.wait(.01);assert(hits.Type==2 and hits.TileMode==2,"after-frame direct mode signals")
g:SetProperty("Type",Enum.GradientType.Elliptical);g:SetProperty("TileMode",Enum.GradientTileMode.Clamp)
assert(g.Type=="Elliptical" and g.TileMode=="Clamp" and g:GetProperty("Type")=="Elliptical" and g:GetProperty("TileMode")=="Clamp","instance SetProperty dispatch")
assert(rawget(g,"Type")==nil and rawget(g,"TileMode")==nil,"instance SetProperty left raw table shadows")
SetProperty(g,"Type",Enum.GradientType.Linear);SetProperty(g,"TileMode",Enum.GradientTileMode.Repeat)
assert(g.Type=="Linear" and g.TileMode=="Repeat" and g:GetProperty("Type")=="Linear" and g:GetProperty("TileMode")=="Repeat","global SetProperty dispatch")
assert(rawget(g,"Type")==nil and rawget(g,"TileMode")==nil,"global SetProperty left raw table shadows")
task.wait(.01);assert(hits.Type==4 and hits.TileMode==4,"changed path signals")
g.Type=g.Type;g.TileMode=g.TileMode;g:SetProperty("Type",g.Type);g:SetProperty("TileMode",g.TileMode);SetProperty(g,"Type",g.Type);SetProperty(g,"TileMode",g.TileMode)
assert(not pcall(function()g.Type="Invalid" end),"invalid type accepted")
assert(not pcall(function()g.TileMode=3 end),"invalid tile mode accepted")
assert(not pcall(function()g:SetProperty("Type","Invalid") end),"invalid SetProperty Type accepted")
assert(not pcall(function()g:SetProperty("TileMode",3) end),"invalid SetProperty TileMode accepted")
assert(not pcall(function()SetProperty(g,"Type","Invalid") end),"invalid global SetProperty Type accepted")
assert(not pcall(function()SetProperty(g,"TileMode",3) end),"invalid global SetProperty TileMode accepted")
task.wait(.01)
assert(hits.Type==4 and hits.TileMode==4,"equal writes signaled")
local copy=g:Clone();copy.Name="GradientCopy";copy.Parent=frame
assert(copy.Type=="Linear" and copy.TileMode=="Repeat" and rawget(copy,"Type")==nil and rawget(copy,"TileMode")==nil,"Lua-created clone modes")
print("UIGRADIENT_MODES_AUTHORING_OK")
""" };
project.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(script.Id);
for (var i = 0; i < 6; i++) runtime.Update(.05f);
if (!logs.Contains("UIGRADIENT_MODES_AUTHORING_OK")) throw new Exception(string.Join("\n", logs));

var nodes = GameProjectStore.Flatten(project).Where(n => n.Type == "UIGradient").ToDictionary(n => n.Name);
Validate(nodes["Gradient"]); Validate(nodes["GradientCopy"]);
var folder = Path.Combine(Path.GetTempPath(), "uigradient-modes-" + Guid.NewGuid().ToString("N"));
project.ProjectPath = folder;
try
{
    await GameProjectStore.SaveAsync(project);
    var loaded = await GameProjectStore.LoadAsync(folder);
    var reloaded = GameProjectStore.Flatten(loaded).Where(n => n.Type == "UIGradient").ToDictionary(n => n.Name);
    Validate(reloaded["Gradient"]); Validate(reloaded["GradientCopy"]);
    Console.WriteLine("UIGRADIENT_MODES_DISK_OK");
}
finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }

static void Validate(SceneNode node)
{
    if (node.GradientType != "Linear" || node.GradientTileMode != "Repeat")
        throw new Exception($"Gradient mode persistence mismatch: {node.GradientType}/{node.GradientTileMode}");
}
