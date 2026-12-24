using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var frame=new SceneNode {Type="Frame",Name="Frame"};scene.Gui.Children[0].Children.Add(frame);
var script=new GameScript {Source="""
local f=game.StarterGui.ScreenGui.Frame
local blur=Instance.new("UIBlur",f)
assert(blur~=nil,"UIBlur constructor missing")
assert(blur:IsA("UIComponent") and blur:IsA("UIBase") and blur.Parent==f)
assert(blur.Strength==Enum.UIBlurStrength.Heavy and blur.Enabled==true and blur.Transparency==0 and blur.Color==Color3.new(1,1,1))
blur.Strength=Enum.UIBlurStrength.Light
blur.Color=Color3.fromRGB(20,40,60)
blur.Transparency=2;assert(blur.Transparency==1)
blur.Transparency=-1;assert(blur.Transparency==0)
blur.Transparency=.25;blur.Enabled=false
assert(blur.Strength==Enum.UIBlurStrength.Light and blur.Color==Color3.fromRGB(20,40,60) and blur.Transparency==.25 and not blur.Enabled)
assert(not pcall(function() blur.Strength="invalid" end) and not pcall(function() blur.Color="red" end) and not pcall(function() blur.Enabled=1 end) and not pcall(function() blur.Transparency=0/0 end))
local changes=0
blur:GetPropertyChangedSignal("Strength"):Connect(function(...) assert(select("#",...)==0);changes=changes+1 end)
blur.Strength=Enum.UIBlurStrength.Medium;blur.Strength=Enum.UIBlurStrength.Medium
task.wait(.1);assert(changes==1 and blur.Strength==Enum.UIBlurStrength.Medium)
local clone=blur:Clone()
assert(clone.Strength==blur.Strength and clone.Color==blur.Color and not clone.Enabled and clone.Transparency==.25)
clone:Destroy()
blur:Destroy();assert(f:FindFirstChild("UIBlur")==nil)
print("LOCAL_UI_BLUR_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(script.Id);for(int i=0;i<30;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_UI_BLUR_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_UI_BLUR_OK");
