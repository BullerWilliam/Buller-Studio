using BullerStudio.Models;
using BullerStudio.Services;
using System.IO;

var project=new GameProject();
var lua=new GameScript {Source="""
local frame=Instance.new("Frame",game.StarterGui.ScreenGui)
frame.Name="AspectFrame"
local a=Instance.new("UIAspectRatioConstraint",frame)
assert(a and a:IsA("UIConstraint"),"constraint hierarchy")
assert(Enum.AspectType and Enum.DominantAxis,"missing aspect enums")
assert(a.AspectRatio==1 and a.AspectType==Enum.AspectType.FitWithinMaxSize and a.DominantAxis==Enum.DominantAxis.Width,"defaults")
local changes=0
a:GetPropertyChangedSignal("AspectRatio"):Connect(function(...) if select("#",...)~=0 then error("signal arity") end; changes=changes+1 end)
a.AspectRatio=2.5
assert(a.AspectRatio==2.5 and a:GetProperty("AspectRatio")==2.5 and changes==1,"immediate live ratio")
a.AspectRatio=2.5;assert(changes==1,"dedup")
a.AspectType=Enum.AspectType.ScaleWithParentSize
a:SetProperty("DominantAxis",Enum.DominantAxis.Height)
assert(a.AspectType==Enum.AspectType.ScaleWithParentSize and a.DominantAxis==Enum.DominantAxis.Height)
assert(not pcall(function() a.AspectRatio=-1 end) and a.AspectRatio==2.5,"invalid ratio")
assert(not pcall(function() a.AspectType="invalid" end) and a.AspectType==Enum.AspectType.ScaleWithParentSize,"invalid type")
local clone=frame:Clone()
local ac=clone:FindFirstChildOfClass("UIAspectRatioConstraint")
assert(ac and ac.AspectRatio==2.5 and ac.AspectType==Enum.AspectType.ScaleWithParentSize and ac.DominantAxis==Enum.DominantAxis.Height,"cloned values")
clone:Destroy()
print("ASPECT_RUNTIME_OK")
"""};
project.Scripts.Add(lua);var logs=new List<string>();new LuaXRuntime(project,output:logs.Add).Run(lua.Id);
if(!logs.Contains("ASPECT_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var path=Path.Combine(Path.GetTempPath(),"buller-aspect-"+Guid.NewGuid().ToString("N"));project.ProjectPath=path;
try {
 await GameProjectStore.SaveAsync(project);var loaded=await GameProjectStore.LoadAsync(path);
 var a=GameProjectStore.Flatten(loaded).First(n=>n.Type=="UIAspectRatioConstraint");
 if(a.AspectRatio!=2.5f||a.AspectType!="ScaleWithParentSize"||a.DominantAxis!="Height")throw new Exception("constraint save/reload");
} finally {if(Directory.Exists(path))Directory.Delete(path,true);}
Console.WriteLine("ASPECT_RUNTIME_OK");
