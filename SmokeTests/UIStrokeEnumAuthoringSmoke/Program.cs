using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var frame = new SceneNode { Type = "Frame", Name = "Frame" };
var stroke = new SceneNode { Type = "UIStroke", Name = "Stroke", StrokeApplyMode = "Contextual", StrokeLineJoinMode = "Round" };
frame.Children.Add(stroke);
project.Gui.Children[0].Children.Add(frame);
var script = new GameScript { Source = """
local s=game.StarterGui.ScreenGui.Frame.Stroke
assert(s.ApplyStrokeMode=="Contextual" and s.LineJoinMode=="Round","enum defaults missing")
local applies,joins=0,0
s:GetPropertyChangedSignal("ApplyStrokeMode"):Connect(function(...) assert(select("#",...)==0); applies=applies+1 end)
s:GetPropertyChangedSignal("LineJoinMode"):Connect(function(...) assert(select("#",...)==0); joins=joins+1 end)
s.ApplyStrokeMode=Enum.ApplyStrokeMode.Border; s.ApplyStrokeMode=Enum.ApplyStrokeMode.Border
s.LineJoinMode=Enum.LineJoinMode.Bevel; s.LineJoinMode=Enum.LineJoinMode.Bevel
assert(s.ApplyStrokeMode=="Border" and s.LineJoinMode=="Bevel","direct enum write did not commit")
assert(not pcall(function() s.ApplyStrokeMode="bad" end),"invalid ApplyStrokeMode accepted")
assert(not pcall(function() s.LineJoinMode=12 end),"untyped LineJoinMode accepted")
task.wait(.05)
s.ApplyStrokeMode=Enum.ApplyStrokeMode.Contextual; s.ApplyStrokeMode=Enum.ApplyStrokeMode.Contextual
s.LineJoinMode=Enum.LineJoinMode.Miter; s.LineJoinMode=Enum.LineJoinMode.Miter
assert(s.ApplyStrokeMode=="Contextual" and s.LineJoinMode=="Miter","enum write after frame did not commit")
assert(applies==2 and joins==2,"enum writes were not deduplicated after frame")
s:SetProperty("ApplyStrokeMode",Enum.ApplyStrokeMode.Contextual); s:SetProperty("LineJoinMode",Enum.LineJoinMode.Miter)
assert(applies==2 and joins==2,"equal SetProperty enum write emitted a signal")
local c=s:Clone()
assert(c.ApplyStrokeMode==s.ApplyStrokeMode and c.LineJoinMode==s.LineJoinMode,"clone lost UIStroke enums")
local fresh=Instance.new("UIStroke",game.StarterGui.ScreenGui.Frame)
fresh.Name="LuaEnumStroke"
fresh.ApplyStrokeMode=Enum.ApplyStrokeMode.Border
fresh.LineJoinMode=Enum.LineJoinMode.Bevel
task.wait(.01)
fresh.LineJoinMode=Enum.LineJoinMode.Miter
assert(fresh.ApplyStrokeMode=="Border" and fresh.LineJoinMode=="Miter")
print("UISTROKE_ENUM_AUTHORING_OK")
""" };
project.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(script.Id);
for (var i = 0; i < 15; i++) runtime.Update(.025f);
if (!logs.Contains("UISTROKE_ENUM_AUTHORING_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("UISTROKE_ENUM_AUTHORING_OK");
var clone = GameProjectStore.CloneSubtree(stroke, out _)!;
if (clone.StrokeApplyMode != "Contextual" || clone.StrokeLineJoinMode != "Miter") throw new Exception("UIStroke enum clone lost values");
var restored = System.Text.Json.JsonSerializer.Deserialize<GameProject>(System.Text.Json.JsonSerializer.Serialize(project, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var persisted = GameProjectStore.Flatten(restored).Single(n => n.Type == "UIStroke" && n.Name == "Stroke");
if (persisted.StrokeApplyMode != "Contextual" || persisted.StrokeLineJoinMode != "Miter") throw new Exception("UIStroke enum JSON persistence lost values");
Console.WriteLine("UISTROKE_ENUM_MODEL_ROUNDTRIP_OK");
var folder = Path.Combine(Path.GetTempPath(), "buller-uistroke-enum-" + Guid.NewGuid().ToString("N"));
project.ProjectPath = folder;
try
{
    await GameProjectStore.SaveAsync(project);
    var loaded = await GameProjectStore.LoadAsync(folder);
    var diskStroke = GameProjectStore.Flatten(loaded).Single(n => n.Type == "UIStroke" && n.Name == "Stroke");
    var freshDisk=GameProjectStore.Flatten(loaded).Single(n=>n.Type=="UIStroke" && n.Name=="LuaEnumStroke");
    if(freshDisk.StrokeApplyMode!="Border" || freshDisk.StrokeLineJoinMode!="Miter") throw new Exception("Lua-created stroke enum persistence lost");
    if (diskStroke.StrokeApplyMode != "Contextual" || diskStroke.StrokeLineJoinMode != "Miter") throw new Exception("UIStroke enum disk persistence lost values");
}
finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
Console.WriteLine("UISTROKE_ENUM_DISK_ROUNDTRIP_OK");
