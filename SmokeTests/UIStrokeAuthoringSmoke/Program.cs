using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var frame = new SceneNode { Type = "Frame", Name = "Frame" };
var stroke = new SceneNode { Type = "UIStroke", Name = "Stroke", StrokeColor = "#102030", StrokeThickness = 2, Transparency = .25f };
frame.Children.Add(stroke);
project.Gui.Children[0].Children.Add(frame);
var script = new GameScript { Source = """
local s=game.StarterGui.ScreenGui.Frame.Stroke
assert(s.Color==Color3.fromRGB(16,32,48) and s.Thickness==2 and s.Transparency==.25,"typed defaults missing")
local colors,thicknesses,transparencies=0,0,0
s:GetPropertyChangedSignal("Color"):Connect(function(...) assert(select("#",...)==0); colors=colors+1 end)
s:GetPropertyChangedSignal("Thickness"):Connect(function(...) assert(select("#",...)==0); thicknesses=thicknesses+1 end)
s:GetPropertyChangedSignal("Transparency"):Connect(function(...) assert(select("#",...)==0); transparencies=transparencies+1 end)
s.Color=Color3.fromRGB(1,2,3); s.Color=Color3.fromRGB(1,2,3)
s.Thickness=4; s.Thickness=4
s.Transparency=2; s.Transparency=2
assert(s.Color==Color3.fromRGB(1,2,3) and s.Thickness==4 and s.Transparency==1,"direct typed write did not commit")
assert(not pcall(function() s.Color="#FFFFFF" end),"untyped Color accepted")
assert(not pcall(function() s.Thickness=Color3.new() end),"untyped Thickness accepted")
assert(not pcall(function() s.Transparency="bad" end),"untyped Transparency accepted")
local c=s:Clone()
assert(c.Color==s.Color and c.Thickness==4 and c.Transparency==1,"clone lost UIStroke model values")
task.wait(.05)
s.Color=Color3.fromRGB(9,8,7); s.Color=Color3.fromRGB(9,8,7)
s.Thickness=4.0000005
assert(s.Thickness~=4,"tiny thickness change was suppressed")
s.Thickness=4.0000005
s.Thickness=6; s.Thickness=6
s.Transparency=.5; s.Transparency=.5
assert(s.Color==Color3.fromRGB(9,8,7) and s.Thickness==6 and s.Transparency==.5,"direct write after frame did not commit")
assert(colors==2 and thicknesses==3 and transparencies==2,"duplicate UIStroke signals were not deduplicated after frame")
s:SetProperty("Color",Color3.fromRGB(9,8,7)); s:SetProperty("Thickness",6); s:SetProperty("Transparency",.5)
assert(colors==2 and thicknesses==3 and transparencies==2,"equal SetProperty write emitted a signal")
local fresh=Instance.new("UIStroke",game.StarterGui.ScreenGui.Frame)
fresh.Name="LuaStroke"
fresh.Color=Color3.fromRGB(21,42,63); fresh.Thickness=3; fresh.Transparency=.375
task.wait(.01)
fresh.Color=Color3.fromRGB(30,60,90); fresh.Thickness=3.5; fresh.Transparency=.625
assert(fresh.Color==Color3.fromRGB(30,60,90) and fresh.Thickness==3.5 and fresh.Transparency==.625)
print("UISTROKE_AUTHORING_OK")
""" };
project.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(script.Id);
for (var i = 0; i < 15; i++) runtime.Update(.025f);
if (!logs.Contains("UISTROKE_AUTHORING_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("UISTROKE_AUTHORING_OK");
var clone = GameProjectStore.CloneSubtree(stroke, out _)!;
if (clone.StrokeColor != "#090807" || clone.StrokeThickness != 6 || clone.Transparency != .5f)
    throw new Exception("UIStroke clone lost model values");
var restored = System.Text.Json.JsonSerializer.Deserialize<GameProject>(
    System.Text.Json.JsonSerializer.Serialize(project, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var persisted = GameProjectStore.Flatten(restored).Single(n => n.Type == "UIStroke" && n.Name == "Stroke");
if (persisted.StrokeColor != "#090807" || persisted.StrokeThickness != 6 || persisted.Transparency != .5f)
    throw new Exception("UIStroke persistence lost model values");
Console.WriteLine("UISTROKE_MODEL_ROUNDTRIP_OK");
var folder = Path.Combine(Path.GetTempPath(), "buller-uistroke-" + Guid.NewGuid().ToString("N"));
project.ProjectPath = folder;
try
{
    await GameProjectStore.SaveAsync(project);
    var loaded = await GameProjectStore.LoadAsync(folder);
    var diskStroke = GameProjectStore.Flatten(loaded).Single(n => n.Type == "UIStroke" && n.Name == "Stroke");
    var created=GameProjectStore.Flatten(loaded).Single(n=>n.Type=="UIStroke" && n.Name=="LuaStroke");
    if(created.StrokeColor!="#1E3C5A" || created.StrokeThickness!=3.5f || created.Transparency!=.625f)
        throw new Exception("Lua-created UIStroke disk save/reload lost model values");
    if (diskStroke.StrokeColor != "#090807" || diskStroke.StrokeThickness != 6 || diskStroke.Transparency != .5f)
        throw new Exception("UIStroke disk save/reload lost model values");
}
finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
Console.WriteLine("UISTROKE_DISK_ROUNDTRIP_OK");
