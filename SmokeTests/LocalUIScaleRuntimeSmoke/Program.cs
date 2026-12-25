using BullerStudio.Models;
using BullerStudio.Services;
using System.IO;
var project=new GameProject();
var panel=new SceneNode {Type="Frame",Name="Panel",Size=[120,80],SizeScale=[0,0]};
var scale=new SceneNode {Type="UIScale",Name="Scale"};
panel.Children.Add(scale); project.Gui.Children[0].Children.Add(panel);
var script=new GameScript {Source="""
local s=game.StarterGui.ScreenGui.Panel.Scale
assert(s.Scale==1,"UIScale default")
local changes=0
s:GetPropertyChangedSignal("Scale"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
s.Scale=2
assert(s.Scale==2 and s:GetProperty("Scale")==2 and changes==1,"direct Scale assignment")
s.Scale=2;assert(changes==1,"duplicate Scale signal")
 s:SetProperty("Scale",0)
assert(math.abs(s.Scale-.01)<.0001 and changes==2,"zero Scale was not clamped")
 s:SetProperty("Scale",math.huge)
assert(math.abs(s.Scale-.01)<.0001 and changes==2,"infinite Scale should not change state")
s:SetProperty("Scale",.5)
assert(s.Scale==.5 and changes==3,"SetProperty Scale")
local clone=s:Clone()
assert(clone.Scale==.5,"UIScale clone lost Scale")
print("LOCAL_UI_SCALE_RUNTIME_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);
if(!logs.Contains("LOCAL_UI_SCALE_RUNTIME_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-uiscale-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==scale.Id); if(Math.Abs(saved.Scale-.5f)>1e-6) throw new Exception("UIScale persistence lost Scale"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_UI_SCALE_PERSISTENCE_OK");
