using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var camera = new SceneNode { Type="Camera", Name="Camera" };
var other = new SceneNode { Type="Camera", Name="OtherCamera" };
var viewport = new SceneNode { Type="ViewportCamera", Name="ViewportCamera" };
camera.Children.Add(new SceneNode { Type="Folder", Name="ViewportSize" });
scene.Workspace.Children.Add(camera);
scene.ReplicatedStorage.Children.Add(other);
scene.ReplicatedStorage.Children.Add(viewport);
var node = new SceneNode { Type="Script",Name="ViewportObserver",RunContext="Client" };
scene.Workspace.Children.Add(node);
var observer = new GameScript { Id=node.Id,Name=node.Name,Source="""
local c=workspace.CurrentCamera
assert(typeof(c.ViewportSize)=="Vector2","Camera.ViewportSize missing")
assert(c.ViewportSize==Vector2.new(1,1),"initial size")
assert(c:FindFirstChild("ViewportSize").ClassName=="Folder","reserved child")
assert(game.ReplicatedStorage.OtherCamera.ViewportSize==Vector2.new(1,1),"other camera default")
assert(game.ReplicatedStorage.ViewportCamera.ViewportSize==Vector2.new(1,1),"viewport camera default")
assert(not pcall(function() c.ViewportSize=Vector2.zero end),"direct write")
assert(not pcall(function() c:SetProperty("ViewportSize",Vector2.zero) end),"explicit write")
local function report(label, v) print(label..":"..v.X..","..v.Y) end
c:GetPropertyChangedSignal("ViewportSize"):Connect(function() report("CHANGE",c.ViewportSize) end)
c.Changed:Connect(function(p) if p=="ViewportSize" then report("CHANGED",c.ViewportSize) end end)
game:GetService("RunService").PreRender:Connect(function() report("FRAME",c.ViewportSize) end)
print("LOCAL_VIEWPORT_SIZE_READY")
""" };
scene.Scripts.Add(observer);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
(double Width,double Height,double Dpi)? sample=null;
int reads=0;
Func<SceneNode,(double Width,double Height,double Dpi)?> provider = n => { reads++; return ReferenceEquals(n,camera)||ReferenceEquals(n,other)?sample:null; };
typeof(LuaXRuntime).GetMethod("SetLocalViewportSizeProvider")?.Invoke(runtime,new object[]{provider});
runtime.Run(observer.Id);
if(!logs.Contains("LOCAL_VIEWPORT_SIZE_READY"))throw new Exception(string.Join(" | ",logs));
void Step((double,double,double)? value, string expected, bool changed)
{
    sample=value; logs.Clear(); int before=reads; runtime.Update(.016f);
    if(reads!=before+1||logs.Count(x=>x=="FRAME:"+expected)!=1||logs.Count(x=>x=="CHANGE:"+expected)!=(changed?1:0)||logs.Count(x=>x=="CHANGED:"+expected)!=(changed?1:0))
        throw new Exception("Unexpected viewport frame "+expected+": "+string.Join(" | ",logs)+", reads="+(reads-before));
}
Step((1600,900,2),"800,450",true);
Step((1600,900,2),"800,450",false);
Step((1200,675,1.5),"800,450",false);
Step((1200,750,1.25),"960,600",true);
Step(null,"960,600",false);
Step((0,750,1.25),"960,600",false);
Step((1200,750,0),"960,600",false);
Step((1200,double.NaN,1),"960,600",false);
Step((double.MaxValue,750,1),"960,600",false);
runtime.SetSimulationPaused(true);int pausedReads=reads;runtime.Update(.02f);
if(reads!=pausedReads)throw new Exception("Paused runtime sampled viewport.");
runtime.SetSimulationPaused(false);
Step((1000,700,1),"1000,700",true);
scene.Scripts.Remove(observer);
var start=new GameScript { Source="""
assert(workspace.CurrentCamera.ViewportSize==Vector2.new(1280,720),"startup measured size")
assert(game.ReplicatedStorage.OtherCamera.ViewportSize==Vector2.new(1,1),"inactive camera default")
print("LOCAL_CAMERA_STARTUP_OK")
""" };
scene.Scripts.Add(start);sample=(2560,1440,2);logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_CAMERA_STARTUP_OK")||logs.Any(x=>x.StartsWith("CHANGE:")||x.StartsWith("FRAME:")))throw new Exception(string.Join(" | ",logs));
scene.Scripts.Remove(start);
var reset=new GameScript {Source="""
assert(workspace.CurrentCamera.ViewportSize==Vector2.new(1,1),"reset without renderer size")
assert(game.ReplicatedStorage.OtherCamera.ViewportSize==Vector2.new(1,1))
print("LOCAL_CAMERA_RESET_OK")
"""};
scene.Scripts.Add(reset);sample=null;logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_CAMERA_RESET_OK"))throw new Exception(string.Join(" | ",logs));
Console.WriteLine("LOCAL_VIEWPORT_SIZE_OK");
