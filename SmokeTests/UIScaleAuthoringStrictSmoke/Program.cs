using System.IO;
using BullerStudio.Models; using BullerStudio.Services;
var project=new GameProject();var frame=new SceneNode{Type="Frame",Name="Frame"};project.Gui.Children[0].Children.Add(frame);
var script=new GameScript{Source="""
local s=Instance.new("UIScale");s.Name="Scale";s.Parent=game.StarterGui.ScreenGui.Frame
local hits=0;s:GetPropertyChangedSignal("Scale"):Connect(function(...) assert(select("#",...)==0);hits=hits+1 end)
assert(s.Scale==1 and not pcall(function() s.Scale="bad" end),"UIScale invalid write accepted")
s.Scale=2;s.Scale=2;assert(s.Scale==2,"UIScale write failed");task.wait(.05);s.Scale=.5;s.Scale=.5;assert(s.Scale==.5 and hits==2,"UIScale after-frame dedup failed");s.Scale=math.huge;assert(s.Scale==.5 and hits==2,"nonfinite should preserve state");assert(not pcall(function() s:SetProperty("Scale","bad") end))
local c=s:Clone();assert(c.Scale==.5,"UIScale clone failed");print("UISCALE_STRICT_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);for(var i=0;i<15;i++)runtime.Update(.025f);if(!logs.Contains("UISCALE_STRICT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));Console.WriteLine("UISCALE_STRICT_OK");
var scale=GameProjectStore.Flatten(project).Single(n=>n.Type=="UIScale");var restored=System.Text.Json.JsonSerializer.Deserialize<GameProject>(System.Text.Json.JsonSerializer.Serialize(project,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);if(GameProjectStore.Flatten(restored).Single(n=>n.Type=="UIScale").Scale!=.5f)throw new Exception("UIScale JSON failed");var folder=Path.Combine(Path.GetTempPath(),"buller-uiscale-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;try{await GameProjectStore.SaveAsync(project);var loaded=await GameProjectStore.LoadAsync(folder);if(GameProjectStore.Flatten(loaded).Single(n=>n.Type=="UIScale").Scale!=.5f)throw new Exception("UIScale disk failed");}finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}Console.WriteLine("UISCALE_DISK_OK");
