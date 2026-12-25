using BullerStudio.Models; using BullerStudio.Services; using System.IO;
var project=new GameProject();var video=new SceneNode{Type="VideoFrame",Name="Video",Video="missing.mp4",Volume=.25f,Looped=false,Playing=false,SoundTimePosition=0};project.Gui.Children[0].Children.Add(video);
var script=new GameScript{Source="""
local v=game.StarterGui.ScreenGui.Video
assert(v.Video=="missing.mp4" and v.Volume==.25 and v.Looped==false and v.Playing==false,"VideoFrame defaults")
v:SetProperty("Video","synthetic://unfetched")
v:SetProperty("Volume",.75)
v:SetProperty("Looped",true)
local changes=0;v:GetPropertyChangedSignal("TimePosition"):Connect(function(...) assert(select("#",...)==0);changes=changes+1 end)
v.TimePosition=12.5
assert(v.TimePosition==12.5 and v:GetProperty("TimePosition")==12.5 and changes==1)
v:SetProperty("TimePosition",12.5);assert(changes==1)
assert(not pcall(function() v.TimePosition=math.huge end))
v:SetProperty("Playing",true)
assert(v.Video=="synthetic://unfetched" and v.Volume==.75 and v.Looped and v.Playing and v:GetProperty("TimePosition")==12.5,"VideoFrame authored numeric state "..v:GetProperty("TimePosition"))
local clone=v:Clone();assert(clone.Video==v.Video and clone.Volume==.75 and clone.Looped and clone.Playing and clone.TimePosition==12.5,"VideoFrame clone")
print("LOCAL_VIDEO_FRAME_RUNTIME_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);if(!logs.Contains("LOCAL_VIDEO_FRAME_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-video-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==video.Id); if(saved.VideoTimePosition!=12.5f||!saved.Playing||!saved.Looped)throw new Exception("VideoFrame persistence lost numeric state"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_VIDEO_FRAME_RUNTIME_OK");
