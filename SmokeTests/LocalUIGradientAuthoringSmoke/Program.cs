using System.IO;using BullerStudio.Models;using BullerStudio.Services;
var project=new GameProject();var f=new SceneNode{Type="Frame",Name="Frame"};var g=new SceneNode{Type="UIGradient",Name="Gradient"};f.Children.Add(g);project.Gui.Children[0].Children.Add(f);
var script=new GameScript{Source="""
local g=game.StarterGui.ScreenGui.Frame.Gradient
local hits={Rotation=0,Offset=0,Color=0,Transparency=0};for name in pairs(hits) do g:GetPropertyChangedSignal(name):Connect(function()hits[name]=hits[name]+1 end) end
local colors=ColorSequence.new({ColorSequenceKeypoint.new(0,Color3.new(1,0,0)),ColorSequenceKeypoint.new(.5,Color3.new(0,1,0)),ColorSequenceKeypoint.new(1,Color3.new(0,0,1))})
local numbers=NumberSequence.new({NumberSequenceKeypoint.new(0,.25),NumberSequenceKeypoint.new(.5,.5),NumberSequenceKeypoint.new(1,.75)})
g.Rotation=45;g.Offset=Vector2.new(.2,-.3);g.Color=colors;g.Transparency=numbers
assert(g:GetProperty("Rotation")==45,"rotation "..tostring(g:GetProperty("Rotation")))
assert(g:GetProperty("Offset")==Vector2.new(.2,-.3),"offset "..tostring(g:GetProperty("Offset")))
local kp=g:GetProperty("Color").Keypoints;assert(#kp==3,"color count "..#kp)
assert(kp[2].Value==Color3.new(0,1,0),"middle color "..tostring(kp[2].Value))
assert(g:GetProperty("Transparency").Keypoints[3].Value==.75,"transparency end "..tostring(g:GetProperty("Transparency").Keypoints[3].Value))
task.wait(.01);g.Rotation=g.Rotation;g.Offset=g.Offset;g.Color=colors;g.Transparency=numbers
assert(g.Color.Keypoints[1].Value==Color3.new(1,0,0) and g.Color.Keypoints[3].Value==Color3.new(0,0,1),"persisted after update")
g.StartColor=Color3.new(1,1,0);assert(#g.Color.Keypoints==3 and g.Color.Keypoints[2].Value==Color3.new(0,1,0) and g.Color.Keypoints[1].Value==Color3.new(1,1,0),"alias preserved middle")
assert(not pcall(function()g.Transparency=.5 end),"invalid transparency accepted");assert(not pcall(function()g.Color=Color3.new(0,0,0)end),"invalid color accepted");assert(not pcall(function()g.Offset={X=1,Y=1}end),"invalid vector accepted")
task.wait(.01);assert(hits.Rotation==1 and hits.Offset==1 and hits.Color==2 and hits.Transparency==1,"gradient signals")
local copy=g:Clone();assert(copy.Rotation==45 and copy.Offset==g.Offset and copy.Color.Keypoints[2].Value==Color3.new(0,1,0) and copy.Transparency.Keypoints[3].Value==.75,"clone fields")
print("LOCAL_UI_GRADIENT_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);for(var i=0;i<6;i++)runtime.Update(.05f);if(!logs.Contains("LOCAL_UI_GRADIENT_OK"))throw new Exception(string.Join("\n",logs));
void Validate(SceneNode n){if(n.ColorSequence.Count!=3||n.ColorSequence[0].Value!="#FFFF00"||n.ColorSequence[1].Value!="#00FF00"||n.ColorSequence[2].Value!="#0000FF"||n.TransparencySequence.Count!=3||n.TransparencySequence[2].Value!=.75f||n.GradientRotation!=45)throw new Exception("Gradient model/sequence persistence mismatch");}
Validate(g);var folder=Path.Combine(Path.GetTempPath(),"uigrad-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;try{await GameProjectStore.SaveAsync(project);var loaded=await GameProjectStore.LoadAsync(folder);Validate(GameProjectStore.Flatten(loaded).Single(n=>n.Id==g.Id));}finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}Console.WriteLine("LOCAL_UI_GRADIENT_OK");
