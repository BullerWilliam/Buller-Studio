using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var frame = new SceneNode { Type="Frame", Name="Frame" };
frame.Children.Add(new SceneNode { Type="Folder", Name="SizeConstraint" });
project.Gui.Children[0].Children.Add(frame);
var script=new GameScript {Source="""
local f=game.StarterGui.ScreenGui.Frame
assert(f.SizeConstraint=="RelativeXY","missing SizeConstraint default")
assert(f:FindFirstChild("SizeConstraint")~=nil,"named child retained")
assert(not pcall(function() f.SizeConstraint="Invalid" end),"invalid assignment")
local observed=0
f:GetPropertyChangedSignal("SizeConstraint"):Connect(function() observed=observed+1 end)
f.SizeConstraint=Enum.SizeConstraint.RelativeXX
task.wait()
assert(f.SizeConstraint=="RelativeXX" and f:GetProperty("SizeConstraint")=="RelativeXX" and observed==1,"direct update")
local clone=f:Clone()
assert(clone.SizeConstraint=="RelativeXX","clone")
f:SetProperty("SizeConstraint",Enum.SizeConstraint.RelativeYY)
task.wait()
assert(f.SizeConstraint=="RelativeYY" and observed==2,"SetProperty")
f:SetProperty("SizeConstraint",Enum.SizeConstraint.RelativeYY)
task.wait()
assert(observed==2,"duplicate signal")
print("LOCAL_GUI_SIZE_CONSTRAINT_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(var i=0;i<20;i++)runtime.Update(.05f);
if(!logs.Contains("LOCAL_GUI_SIZE_CONSTRAINT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_SIZE_CONSTRAINT_OK");
