using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;
var project=new GameProject();var frame=new SceneNode{Type="Frame",Name="Frame"};var grid=new SceneNode{Type="UIGridLayout",Name="Grid"};frame.Children.Add(grid);project.Gui.Children[0].Children.Add(frame);
var script=new GameScript{Source="""
local g=game.StarterGui.ScreenGui.Frame.Grid
assert(g.FillDirection=="Horizontal" and g.FillDirectionMaxCells==0)
local hits={CellSize=0,CellPadding=0,FillDirection=0,FillDirectionMaxCells=0}
for name in pairs(hits) do g:GetPropertyChangedSignal(name):Connect(function() hits[name]=hits[name]+1 end) end
g.CellSize=UDim2.new(.2,12,.3,13);g.CellPadding=UDim2.new(.1,2,.2,3);g.FillDirection="Vertical";g.FillDirectionMaxCells=4
assert(g:GetProperty("CellSize")==UDim2.new(.2,12,.3,13) and g:GetProperty("CellPadding")==UDim2.new(.1,2,.2,3) and g:GetProperty("FillDirection")=="Vertical" and g:GetProperty("FillDirectionMaxCells")==4)
task.wait(.01)
g.CellPadding=UDim2.new(.15,5,.25,6);g.FillDirectionMaxCells=5;g.CellSize=g.CellSize;g.FillDirection=g.FillDirection;g.CellPadding=g.CellPadding;g.FillDirectionMaxCells=5
assert(not pcall(function() g.CellPadding={X={Scale=0,Offset=1},Y={Scale=0,Offset=1}} end))
assert(not pcall(function() g.FillDirectionMaxCells=1.5 end));assert(not pcall(function() g.FillDirectionMaxCells="bad" end))
assert(g:GetProperty("CellPadding")==UDim2.new(.15,5,.25,6) and g:GetProperty("FillDirectionMaxCells")==5)
task.wait(.01);assert(hits.CellPadding==2 and hits.FillDirectionMaxCells==2 and hits.CellSize==1 and hits.FillDirection==1,"grid signals")
local clone=g:Clone();assert(clone.CellPadding==g.CellPadding and clone.CellSize==g.CellSize and clone.FillDirection=="Vertical" and clone.FillDirectionMaxCells==5)
print("LOCAL_UI_GRID_AUTHORING_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);for(var i=0;i<6;i++)runtime.Update(.05f);if(!logs.Contains("LOCAL_UI_GRID_AUTHORING_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-uigrid-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==grid.Id); if(saved.FillDirectionMaxCells!=5||saved.FillDirection!="Vertical"||Math.Abs(saved.CellPaddingScale[0]-.15f)>.001||Math.Abs(saved.CellSizeScale[0]-.2f)>.001)throw new Exception("UIGrid persistence lost fields"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_UI_GRID_AUTHORING_OK");
