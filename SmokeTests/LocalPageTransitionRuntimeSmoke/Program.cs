using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var parent=new SceneNode {Type="Frame",Name="Panel"};
var layout=new SceneNode {Type="UIPageLayout",Name="Pages",Animated=true,TweenTime=1};
var first=new SceneNode {Type="Frame",Name="First",LayoutOrder=1};
var second=new SceneNode {Type="Frame",Name="Second",LayoutOrder=2};
parent.Children.AddRange([layout,first,second]);
var other=new SceneNode {Type="Frame",Name="Other"};
var layout2=new SceneNode {Type="UIPageLayout",Name="Pages2",Animated=true,TweenTime=1};
var otherFirst=new SceneNode {Type="Frame",Name="OtherFirst",LayoutOrder=1};
var otherSecond=new SceneNode {Type="Frame",Name="OtherSecond",LayoutOrder=2};
other.Children.AddRange([layout2,otherFirst,otherSecond]);
scene.Gui.Children[0].Children.AddRange([parent,other]);
layout.TweenTime=float.NaN;layout.EasingStyle="Bogus";layout.EasingDirection="Bogus";GameProjectStore.EnsureProject(scene);if(layout.TweenTime!=1)throw new Exception("Malformed TweenTime was not normalized.");
var script=new GameScript {Source="""
local p=game.StarterGui.ScreenGui.Panel.Pages
assert(typeof(p.Stopped)=="RBXScriptSignal")
assert(p.Animated==true and p.TweenTime==1)
assert(p.EasingStyle==Enum.EasingStyle.Cubic and p.EasingDirection==Enum.EasingDirection.Out)
local styleChanges,dirChanges=0,0
p:GetPropertyChangedSignal("EasingStyle"):Connect(function(...) assert(select("#",...)==0); styleChanges=styleChanges+1 end)
p:GetPropertyChangedSignal("EasingDirection"):Connect(function(...) assert(select("#",...)==0); dirChanges=dirChanges+1 end)
p.EasingStyle=Enum.EasingStyle.Quad; assert(p.EasingStyle==Enum.EasingStyle.Quad and p:GetProperty("EasingStyle")==Enum.EasingStyle.Quad)
p.EasingStyle=Enum.EasingStyle.Quad; assert(styleChanges==1)
p:SetProperty("EasingDirection",Enum.EasingDirection.In); assert(p.EasingDirection==Enum.EasingDirection.In and dirChanges==1)
assert(not pcall(function() p.EasingStyle="Bogus" end) and p.EasingStyle==Enum.EasingStyle.Quad)
assert(not pcall(function() p.EasingDirection=42 end) and p.EasingDirection==Enum.EasingDirection.In)
local clone=p:Clone();assert(clone.EasingStyle==Enum.EasingStyle.Quad and clone.EasingDirection==Enum.EasingDirection.In);clone:Destroy()
local changes=0
p:GetPropertyChangedSignal("TweenTime"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
p.TweenTime=.5; assert(p.TweenTime==.5 and p:GetProperty("TweenTime")==.5)
p.TweenTime=.5;assert(changes==1)
assert(not pcall(function() p.TweenTime=-1 end) and p.TweenTime==.5)
assert(not pcall(function() p.Animated=3 end) and p.Animated==true)
p:SetProperty("TweenTime",1);assert(changes==2 and p.TweenTime==1)
p.Stopped:Connect(function(page,...) assert(select("#",...)==0); print("STOP:"..page.Name) end)
local q=game.StarterGui.ScreenGui.Other.Pages2
q.Stopped:Connect(function(page,...) assert(select("#",...)==0); print("OTHER:"..page.Name) end)
print("READY")
"""};
var next=new GameScript {Source="game.StarterGui.ScreenGui.Panel.Pages:Next()"};
var next2=new GameScript {Source="game.StarterGui.ScreenGui.Other.Pages2:Next()"};
var cancel=new GameScript {Source="game.StarterGui.ScreenGui.Panel.Pages.Animated=false"};
var previous=new GameScript {Source="game.StarterGui.ScreenGui.Panel.Pages:Previous()"};
var instant=new GameScript {Source="""
local p=game.StarterGui.ScreenGui.Panel.Pages
p.Animated=false
assert(p.Animated==false)
p:Next()
"""};
scene.Scripts.AddRange([script,next,next2,previous,instant,cancel]);
var logs=new List<string>();var progress=new List<double>();var runtime=new LuaXRuntime(scene,propertyChanged:(node,name,value)=>{if(node==layout&&name=="PageTransitionProgress")progress.Add(value.Number);},output:logs.Add);runtime.Run(script.Id);if(!logs.Contains("READY"))throw new Exception(string.Join(Environment.NewLine,logs));
runtime.Run(next.Id);runtime.Update(.1f);if(progress.Count==0||logs.Any(x=>x=="STOP:Second")||!layout.LocalPageTransitionActive||layout.LocalPageTransitionProgress<=0)throw new Exception("Transition completed too early.");
for(var i=0;i<9;i++)runtime.Update(.1f);if(logs.Count(x=>x=="STOP:Second")!=1||layout.LocalPageTransitionActive)throw new Exception(string.Join(Environment.NewLine,logs));
runtime.Run(previous.Id);runtime.Run(next.Id);for(var i=0;i<10;i++)runtime.Update(.1f);if(logs.Count(x=>x=="STOP:Second")!=2)throw new Exception("Canceled transition completed.");
runtime.Run(previous.Id);runtime.Run(next2.Id);if(!layout.LocalPageTransitionActive||!layout2.LocalPageTransitionActive)throw new Exception("two active transitions required");runtime.Run(cancel.Id);if(layout.LocalPageTransitionActive||!layout2.LocalPageTransitionActive)throw new Exception("cancellation was not immediate and local");for(var i=0;i<10;i++)runtime.Update(.1f);if(logs.Count(x=>x=="STOP:Second")!=2||logs.Count(x=>x=="OTHER:OtherSecond")!=1)throw new Exception("Per-layout cancellation affected another layout.");
runtime.Run(instant.Id);for(var i=0;i<12;i++)runtime.Update(.1f);if(logs.Count(x=>x=="STOP:First")!=0||logs.Count(x=>x=="STOP:Second")!=2)throw new Exception(string.Join(Environment.NewLine,logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-page-transition-"+Guid.NewGuid().ToString("N"));scene.ProjectPath=folder;
try{await GameProjectStore.SaveAsync(scene);var loaded=await GameProjectStore.LoadAsync(folder);var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==layout.Id);if(saved.Animated||saved.TweenTime!=1||saved.EasingStyle!="Quad"||saved.EasingDirection!="In"||saved.LocalPageTransitionActive)throw new Exception("page properties save/reload");}
finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
Console.WriteLine("LOCAL_PAGE_TRANSITION_RUNTIME_OK");
