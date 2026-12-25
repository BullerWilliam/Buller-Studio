using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var frame = new SceneNode { Type = "Frame", Name = "Frame" };
project.Gui.Children[0].Children.Add(frame);
var script = new GameScript { Source = """
local s=Instance.new("UIShadow", game.StarterGui.ScreenGui.Frame)
s.Name="Shadow"
assert(s.Inset==false and s.ShowBehindParent==true and s.Mode==Enum.ApplyShadowMode.Shape)
local hits={BlurRadius=0,Offset=0,Spread=0,Inset=0,ShowBehindParent=0,Mode=0}
for name in pairs(hits) do s:GetPropertyChangedSignal(name):Connect(function(...) assert(select("#",...)==0); hits[name]=hits[name]+1 end) end
local function checkHits(n) for name,v in pairs(hits) do assert(v==n,name.." signal count") end end
s.BlurRadius=UDim.new(.25,8)
s.Offset=UDim2.new(.25,5,.125,6)
s.Spread=UDim2.new(.25,7,.25,8)
s.Inset=true; s.ShowBehindParent=false; s.Mode=Enum.ApplyShadowMode.Text
for name in pairs(hits) do s[name]=s[name] end
checkHits(1)
assert(s.BlurRadius==UDim.new(.25,8) and s.Offset==UDim2.new(.25,5,.125,6) and s.Spread==UDim2.new(.25,7,.25,8))
task.wait(.05)
s.BlurRadius=UDim.new(.125,6)
s.Offset=UDim2.new(.125,4,-.25,5)
s.Spread=UDim2.new(-.125,2,.25,4)
s.Inset=false; s.ShowBehindParent=true; s.Mode=Enum.ApplyShadowMode.Shape
for name in pairs(hits) do s:SetProperty(name,s[name]) end
checkHits(2)
assert(s.BlurRadius==UDim.new(.125,6) and s.Offset==UDim2.new(.125,4,-.25,5) and s.Spread==UDim2.new(-.125,2,.25,4))
assert(not s.Inset and s.ShowBehindParent and s.Mode==Enum.ApplyShadowMode.Shape)
assert(not pcall(function() s.BlurRadius={Scale=1,Offset=0} end))
assert(not pcall(function() s.Offset={X={Scale=0,Offset=1},Y={Scale=0,Offset=2}} end))
assert(not pcall(function() s.Spread=Vector2.new() end))
assert(not pcall(function() s.Inset="true" end))
assert(not pcall(function() s.ShowBehindParent=1 end))
assert(not pcall(function() s.Mode="bad" end))
assert(not pcall(function() Enum.ApplyShadowMode.Shape="bad" end))
task.wait(.05);checkHits(2)
local c=s:Clone()
for name in pairs(hits) do assert(c[name]==s[name],name.." clone") end
print("UISHADOW_AUTHORING_OK")
""" };
project.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(script.Id);
for (var i=0;i<15;i++) runtime.Update(.025f);
if (!logs.Contains("UISHADOW_AUTHORING_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
void CheckModel(SceneNode node)
{
    if (node.ShadowInset || !node.ShadowShowBehindParent || node.ShadowMode!="Shape"
        || !node.ShadowBlurRadius.SequenceEqual(new float[]{.125f,6})
        || !node.ShadowOffsetScale.SequenceEqual(new float[]{.125f,-.25f})
        || !node.ShadowOffset.SequenceEqual(new float[]{4,5})
        || !node.ShadowSpreadScale.SequenceEqual(new float[]{-.125f,.25f})
        || !node.ShadowSpread.SequenceEqual(new float[]{2,4}))
        throw new Exception("UIShadow model lost properties");
    if (UIShadowService.ResolveBlur(node,80,40)!=11
        || UIShadowService.ResolveOffset(node,80,40)!=(14d,-5d)
        || UIShadowService.ResolveSpread(node,80,40)!=(-8d,14d))
        throw new Exception("Local UIShadow geometry regression");
}
var authored=GameProjectStore.Flatten(project).Single(n=>n.Type=="UIShadow");
CheckModel(authored);
CheckModel(GameProjectStore.CloneSubtree(authored,out _)!);
var folder=Path.Combine(Path.GetTempPath(),"buller-uishadow-"+Guid.NewGuid().ToString("N"));
project.ProjectPath=folder;
try {
    await GameProjectStore.SaveAsync(project);
    var loaded=await GameProjectStore.LoadAsync(folder);
    CheckModel(GameProjectStore.Flatten(loaded).Single(n=>n.Type=="UIShadow"));
}
finally { if (Directory.Exists(folder)) Directory.Delete(folder,true); }
Console.WriteLine("UISHADOW_DISK_ROUNDTRIP_OK");
