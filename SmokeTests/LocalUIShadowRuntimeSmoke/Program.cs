using BullerStudio.Models; using BullerStudio.Services; using System.IO;
var project=new GameProject();var frame=new SceneNode{Type="Frame",Name="Frame"};var shadow=new SceneNode{Type="UIShadow",Name="Shadow"};frame.Children.Add(shadow);project.Gui.Children[0].Children.Add(frame);
var script=new GameScript{Source="""
local s=game.StarterGui.ScreenGui.Frame.Shadow
assert(s.BlurRadius==UDim.new(0,12) and s.Offset==UDim2.new(0,0,0,4),"UIShadow defaults")
local changes=0
s:GetPropertyChangedSignal("Offset"):Connect(function() changes=changes+1 end)
s.BlurRadius=UDim.new(.1,8)
s.Offset=UDim2.new(.2,3,.3,4)
s.Spread=UDim2.new(.05,2,.1,3)
assert(s.BlurRadius==UDim.new(.1,8) and s.Offset==UDim2.new(.2,3,.3,4) and s.Spread==UDim2.new(.05,2,.1,3),"direct UIShadow properties")
s.Offset=s.Offset
task.wait(.01);assert(changes==1,"UIShadow signal dedup")
local clone=s:Clone();assert(clone.BlurRadius==s.BlurRadius and clone.Offset==s.Offset and clone.Spread==s.Spread,"UIShadow clone")
print("LOCAL_UI_SHADOW_RUNTIME_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);if(!logs.Contains("LOCAL_UI_SHADOW_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-shadow-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==shadow.Id); if(saved.ShadowOffset[0]!=3||saved.ShadowSpread[1]!=3)throw new Exception("UIShadow persistence lost properties"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_UI_SHADOW_RUNTIME_OK");
