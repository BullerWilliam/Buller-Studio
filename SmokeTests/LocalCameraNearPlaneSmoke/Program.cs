using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var camera=new SceneNode{Type="Camera",Name="Camera"};
camera.Children.Add(new SceneNode{Type="Folder",Name="NearPlaneZ"});scene.Workspace.Children.Add(camera);
var other=new SceneNode{Type="Camera",Name="OtherCamera"};scene.ReplicatedStorage.Children.Add(other);
var clientNode=new SceneNode{Type="Script",Name="NearPlaneClient",RunContext="Client"};scene.Workspace.Children.Add(clientNode);
var watch=new GameScript{Id=clientNode.Id,Name=clientNode.Name,Source="""
local c=workspace.CurrentCamera
assert(type(c.NearPlaneZ)=="number","NearPlaneZ missing")
assert(math.abs(c.NearPlaneZ+.01)<1e-6,"desktop configured default")
assert(c:FindFirstChild("NearPlaneZ").ClassName=="Folder")
assert(math.abs(game.ReplicatedStorage.OtherCamera.NearPlaneZ+.01)<1e-6)
assert(not pcall(function() c.NearPlaneZ=-10 end))
assert(not pcall(function() c:SetProperty("NearPlaneZ",-10) end))
local function report(label) print(label..":"..string.format("%.3f",c.NearPlaneZ)) end
c:GetPropertyChangedSignal("NearPlaneZ"):Connect(function() report("CHANGE") end)
c.Changed:Connect(function(p) if p=="NearPlaneZ" then report("CHANGED") end end)
game:GetService("RunService").PreRender:Connect(function() report("FRAME") end)
print("LOCAL_CAMERA_NEARPLANE_READY")
"""};scene.Scripts.Add(watch);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);
double? sample=null;int reads=0;
Func<SceneNode,double?> provider=n=>{if(!ReferenceEquals(n,camera))throw new Exception("unexpected camera");reads++;return sample;};
typeof(LuaXRuntime).GetMethod("SetLocalNearPlaneProvider")?.Invoke(runtime,new object[]{provider});
runtime.Run(watch.Id);
if(!logs.Contains("LOCAL_CAMERA_NEARPLANE_READY"))throw new Exception(string.Join(" | ",logs));
void Step(double? near,string expected,bool changed)
{
    sample=near;logs.Clear();var before=reads;runtime.Update(.02f);
    if(reads!=before+1||logs.Count(x=>x=="FRAME:"+expected)!=1||logs.Count(x=>x=="CHANGE:"+expected)!=(changed?1:0)||logs.Count(x=>x=="CHANGED:"+expected)!=(changed?1:0))
        throw new Exception("Unexpected near plane "+expected+": "+string.Join(" | ",logs));
}
Step(.01,"-0.010",false);
Step(.125,"-0.125",true);
Step(.125,"-0.125",false);
Step(.002,"-0.002",true);
Step(null,"-0.002",false);Step(0,"-0.002",false);Step(-1,"-0.002",false);Step(double.NaN,"-0.002",false);Step(double.PositiveInfinity,"-0.002",false);
runtime.SetSimulationPaused(true);int pausedReads=reads;runtime.Update(.02f);if(reads!=pausedReads)throw new Exception("paused sample");runtime.SetSimulationPaused(false);
Step(.3,"-0.300",true);
scene.Scripts.Remove(watch);var start=new GameScript{Source="""
assert(math.abs(workspace.CurrentCamera.NearPlaneZ+.25)<1e-6,"actual startup sample")
assert(math.abs(game.ReplicatedStorage.OtherCamera.NearPlaneZ+.01)<1e-6,"inactive remains default")
print("LOCAL_CAMERA_NEARPLANE_STARTUP_OK")
"""};scene.Scripts.Add(start);sample=.25;logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_CAMERA_NEARPLANE_STARTUP_OK"))throw new Exception(string.Join(" | ",logs));
scene.Scripts.Remove(start);var reset=new GameScript{Source="""
assert(math.abs(workspace.CurrentCamera.NearPlaneZ+.01)<1e-6,"reset configured default")
print("LOCAL_CAMERA_NEARPLANE_RESET_OK")
"""};scene.Scripts.Add(reset);sample=null;logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_CAMERA_NEARPLANE_RESET_OK"))throw new Exception(string.Join(" | ",logs));
Console.WriteLine("LOCAL_CAMERA_NEARPLANE_OK");
