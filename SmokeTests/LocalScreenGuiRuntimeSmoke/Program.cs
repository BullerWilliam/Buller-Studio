using BullerStudio.Models; using BullerStudio.Services; using System.IO;
var project=new GameProject();var screen=project.Gui.Children[0];screen.DisplayOrder=1;screen.ResetOnSpawn=true;
var script=new GameScript{Source="""
local g=game.StarterGui.ScreenGui
assert(g.DisplayOrder==1 and g.ResetOnSpawn==true,"ScreenGui defaults")
local d,r=0,0
g:GetPropertyChangedSignal("DisplayOrder"):Connect(function(...) assert(select("#",...)==0);d=d+1 end)
g:GetPropertyChangedSignal("ResetOnSpawn"):Connect(function(...) assert(select("#",...)==0);r=r+1 end)
g.DisplayOrder=7
g.DisplayOrder=7
g.ResetOnSpawn=false
g.ResetOnSpawn=false
assert(d==1 and r==1,"ScreenGui signal dedup")
assert(g.DisplayOrder==7 and g:GetProperty("DisplayOrder")==7 and g.ResetOnSpawn==false,"direct ScreenGui authoring")
assert(not pcall(function() g.DisplayOrder=1.5 end) and not pcall(function() g.ResetOnSpawn=1 end) and d==1 and r==1)
local clone=g:Clone();assert(clone.DisplayOrder==7 and not clone.ResetOnSpawn,"ScreenGui clone")
print("LOCAL_SCREEN_GUI_RUNTIME_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);if(!logs.Contains("LOCAL_SCREEN_GUI_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-screen-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==screen.Id); if(saved.DisplayOrder!=7||saved.ResetOnSpawn)throw new Exception("ScreenGui persistence lost properties"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_SCREEN_GUI_RUNTIME_OK");
