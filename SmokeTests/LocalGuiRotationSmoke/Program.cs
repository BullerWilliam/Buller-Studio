using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var player=new SceneNode {Type="Player",Name="LocalPlayer"};
var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};
var screen=new SceneNode {Type="ScreenGui",Name="Screen"};
var parent=new SceneNode {Type="Frame",Name="Panel",Rotation=[0,0,350]};
var child=new SceneNode {Type="TextButton",Name="Child",Rotation=[0,0,35]};
child.Children.Add(new SceneNode {Type="Folder",Name="Rotation"});
parent.Children.Add(child);
screen.Children.Add(parent);
pg.Children.Add(screen);
player.Children.Add(pg);
scene.Players.Children.Add(player);
var script=new GameScript {Source="""
local g=game.Players.LocalPlayer.PlayerGui.Screen
local p=g.Panel
local c=p.Child
assert(type(p.Rotation)=="number","missing numeric GuiObject.Rotation")
assert(p.Rotation==350 and c.Rotation==35 and c.AbsoluteRotation==385)
assert(c:GetProperty("Rotation")==35 and c:GetProperty("AbsoluteRotation")==385)
assert(c:FindFirstChild("Rotation")~=nil and c.Rotation==35)
assert(not pcall(function() c.AbsoluteRotation=0 end))
assert(not pcall(function() c:SetProperty("AbsoluteRotation",0) end))
assert(not pcall(function() c.Rotation=0/0 end))
local changes=0
c:GetPropertyChangedSignal("Rotation"):Connect(function() changes=changes+1 end)
c.Rotation=40
c.Rotation=40
assert(c.Rotation==40 and c.AbsoluteRotation==390)
task.wait()
assert(changes==1)
c:SetProperty("Rotation",Vector3.new(0,0,-30))
assert(c.Rotation==-30 and c.AbsoluteRotation==320)
task.wait()
assert(changes==2)
local t=game:GetService("TweenService"):Create(c,TweenInfo.new(.2,Enum.EasingStyle.Linear),{Rotation=90})
assert(t~=nil)
t:Play()
task.wait(.35)
assert(c.Rotation==90 and c.AbsoluteRotation==440)
local part=Instance.new("Part",workspace)
assert(typeof(part.Rotation)=="Vector3")
c.Visible=false
assert(c.AbsoluteRotation==0)
print("LOCAL_GUI_ROTATION_OK")
"""};
scene.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.SetLocalGuiGeometryProvider(node=>[0,0,100,100,node==child?parent.Rotation[2]+child.Rotation[2]:node==parent?parent.Rotation[2]:0]);
runtime.Run(script.Id);
for(int i=0;i<50;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_GUI_ROTATION_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_ROTATION_OK");
