using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var viewport=new SceneNode {Type="ViewportFrame",Name="Viewport"};
viewport.Children.Add(new SceneNode {Type="Folder",Name="Ambient"});
project.Gui.Children[0].Children.Add(viewport);
var script=new GameScript {Source="""
local v=game.StarterGui.ScreenGui.Viewport
assert(v.Ambient==Color3.fromRGB(200,200,200) and v.LightColor==Color3.fromRGB(140,140,140)
    and v.LightDirection==Vector3.new(-1,-1,-1) and v.ImageTransparency==0,"missing viewport lighting/opacity defaults")
assert(v:FindFirstChild("Ambient")~=nil)
local count=0
v:GetPropertyChangedSignal("Ambient"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
local sceneAmbient=game.Lighting.Ambient
v.Ambient=Color3.fromRGB(11,22,33)
v.Ambient=Color3.fromRGB(11,22,33)
assert(game.Lighting.Ambient==sceneAmbient and v:GetProperty("Ambient")==v.Ambient)
v:SetProperty("LightColor",Color3.fromRGB(100,50,25))
v.LightDirection=Vector3.new(2,-3,4)
v.ImageTransparency=2
assert(v.ImageTransparency==1 and v:GetProperty("LightDirection")==Vector3.new(2,-3,4))
assert(not pcall(function() v.Ambient="#ff0000" end))
assert(not pcall(function() v.LightDirection={X=1,Y=2,Z=3} end))
assert(not pcall(function() v.ImageTransparency=math.huge end))
local clone=v:Clone()
assert(clone.Ambient==v.Ambient and clone.LightColor==v.LightColor and clone.LightDirection==v.LightDirection and clone.ImageTransparency==1)
v.LightDirection=Vector3.zero
assert(v.LightDirection==Vector3.new())
v:SetProperty("ImageTransparency",.5)
assert(v.ImageTransparency==.5)
task.wait(.05)
assert(count==1)
local tween=game:GetService("TweenService"):Create(v,TweenInfo.new(.1,Enum.EasingStyle.Linear),{Ambient=Color3.fromRGB(90,80,70),ImageTransparency=0})
tween:Play()
task.wait(.2)
assert(v.Ambient==Color3.fromRGB(90,80,70) and v.ImageTransparency==0)
print("LOCAL_VIEWPORT_APPEARANCE_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<30;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_VIEWPORT_APPEARANCE_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_VIEWPORT_APPEARANCE_OK");
var normalize=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalViewportLighting")?.GetMethod("Direction")
    ??throw new Exception("Missing direction normalization.");
void Check(float[] input,double[]? expected)
{
    var result=normalize.Invoke(null,[input]) as double[];
    if(expected is null?result is not null:result is null||!result.Zip(expected,(a,b)=>Math.Abs(a-b)<1e-6).All(v=>v))
        throw new Exception("Directional light normalization mismatch.");
}
Check([3,4,0],[.6,.8,0]);
Check([float.MaxValue,float.MaxValue,0],[Math.Sqrt(.5),Math.Sqrt(.5),0]);
Check([float.Epsilon,0,0],[1,0,0]);
Check([0,0,0],null);
Check([float.NaN,0,0],null);
Console.WriteLine("LOCAL_VIEWPORT_LIGHT_DIRECTION_OK");
