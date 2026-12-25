using System.IO;
using BullerStudio.Models; using BullerStudio.Services;
var project=new GameProject();var frame=new SceneNode{Type="Frame",Name="Frame",Size=[100,100]};var c=new SceneNode{Type="UISizeConstraint",Name="Constraint",MinSize=[10,20],MaxSize=[200,300]};frame.Children.Add(c);project.Gui.Children[0].Children.Add(frame);
var script=new GameScript{Source="""
local c=game.StarterGui.ScreenGui.Frame.Constraint
assert(c.MinSize==Vector2.new(10,20) and c.MaxSize==Vector2.new(200,300),"UISize defaults")
local changes=0;c:GetPropertyChangedSignal("MinSize"):Connect(function() changes=changes+1 end)
c.MinSize=Vector2.new(40,50)
c.MaxSize=Vector2.new(120,150)
assert(c.MinSize==Vector2.new(40,50) and c:GetProperty("MaxSize")==Vector2.new(120,150),"direct UISize properties")
c.MinSize=c.MinSize;task.wait(.01);assert(changes==1,"UISize signal dedup")
local clone=c:Clone();assert(clone.MinSize==c.MinSize and clone.MaxSize==c.MaxSize,"UISize clone")
local invalid=c:Clone();invalid.MinSize=Vector2.new(-50,200);invalid.MaxSize=Vector2.new(-1,20)
assert(invalid:GetProperty("MinSize")==Vector2.new(0,200) and invalid:GetProperty("MaxSize")==Vector2.new(0,200),"UISize bounds clamped")
print("LOCAL_UI_SIZE_RUNTIME_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);if(!logs.Contains("LOCAL_UI_SIZE_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-uisize-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==c.Id); if(saved.MinSize[0]!=40||saved.MaxSize[1]!=150)throw new Exception("UISize persistence lost bounds"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_UI_SIZE_RUNTIME_OK");
