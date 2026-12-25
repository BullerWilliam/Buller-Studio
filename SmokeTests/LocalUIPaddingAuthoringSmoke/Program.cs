using System.IO; using BullerStudio.Models; using BullerStudio.Services;
var project=new GameProject();var frame=new SceneNode{Type="Frame",Name="Frame"};var pad=new SceneNode{Type="UIPadding",Name="Padding"};frame.Children.Add(pad);project.Gui.Children[0].Children.Add(frame);
var script=new GameScript{Source="""
local p=game.StarterGui.ScreenGui.Frame.Padding
assert(p.PaddingLeft==UDim.new(0,0))
local hits={PaddingLeft=0,PaddingTop=0,PaddingRight=0,PaddingBottom=0}
for name in pairs(hits) do p:GetPropertyChangedSignal(name):Connect(function() hits[name]=hits[name]+1 end) end
p.PaddingLeft=UDim.new(.1,5);p.PaddingTop=UDim.new(.2,6);p.PaddingRight=UDim.new(.3,7);p.PaddingBottom=UDim.new(.4,8)
assert(p:GetProperty("PaddingLeft")==UDim.new(.1,5) and p:GetProperty("PaddingTop")==UDim.new(.2,6) and p.PaddingRight==UDim.new(.3,7) and p.PaddingBottom==UDim.new(.4,8))
task.wait(.01);p.PaddingLeft=UDim.new(.15,9);p.PaddingLeft=p.PaddingLeft;p.PaddingTop=p.PaddingTop
assert(not pcall(function()p.PaddingLeft="bad"end));assert(not pcall(function()p.PaddingBottom={Scale=0,Offset=1}end))
assert(p:GetProperty("PaddingLeft")==UDim.new(.15,9));task.wait(.01);assert(hits.PaddingLeft==2 and hits.PaddingTop==1 and hits.PaddingRight==1 and hits.PaddingBottom==1)
local copy=p:Clone();assert(copy.PaddingLeft==p.PaddingLeft and copy.PaddingBottom==p.PaddingBottom)
print("LOCAL_UI_PADDING_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);for(var i=0;i<6;i++)runtime.Update(.05f);if(!logs.Contains("LOCAL_UI_PADDING_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-uipadding-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==pad.Id); if(Math.Abs(saved.PaddingLeft[0]-.15f)>.001||saved.PaddingLeft[1]!=9||saved.PaddingBottom[1]!=8)throw new Exception("UIPadding persistence lost properties"); } finally { if(Directory.Exists(folder))Directory.Delete(folder,true); } Console.WriteLine("LOCAL_UI_PADDING_OK");
