using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var local = new SceneNode { Type="Player", Name="LocalPlayer" };
var gui = new SceneNode { Type="PlayerGui", Name="PlayerGui" };
var screen = new SceneNode { Type="ScreenGui", Name="Screen" };
var front = new SceneNode { Type="TextButton", Name="Front" };
var back = new SceneNode { Type="Frame", Name="Back" };
var hidden = new SceneNode { Type="Frame", Name="Hidden", Visible=false };
var layout = new SceneNode { Type="UIListLayout", Name="Layout" };
var collision = new SceneNode { Type="Folder", Name="GetGuiObjectsAtPosition" };
var other = new SceneNode { Type="Frame", Name="Other" };
project.Gui.Children[0].Children.Add(other);
screen.Children.AddRange([front,back,hidden,layout]);
gui.Children.AddRange([screen,collision]);
local.Children.Add(gui);
project.Players.Children.Add(local);
var script=new GameScript { Source="""
local g=game.Players.LocalPlayer.PlayerGui
assert(type(g.GetGuiObjectsAtPosition)=="function","missing local GUI hit API")
local result=g:GetGuiObjectsAtPosition(50,60)
assert(#result==2 and result[1]==g.Screen.Front and result[2]==g.Screen.Back)
result[1]=nil
assert(#g:GetGuiObjectsAtPosition(50,60)==2)
assert(#g:GetGuiObjectsAtPosition(-1,60)==0)
assert(not pcall(function() g:GetGuiObjectsAtPosition("50",60) end))
assert(not pcall(function() g:GetGuiObjectsAtPosition(0/0,60) end))
assert(not pcall(function() g:GetGuiObjectsAtPosition(50,60,0) end))
g.Screen.Front:Destroy()
assert(#g:GetGuiObjectsAtPosition(50,60)==1 and g:GetGuiObjectsAtPosition(50,60)[1]==g.Screen.Back)
print("LOCAL_GUI_HIT_TEST_OK")
""" };
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project, output: logs.Add);
var calls=0;
Func<double,double,IReadOnlyList<SceneNode>> provider=(x,y)=>
{
    calls++;
    if(x!=50 || y!=60) throw new Exception("Unexpected local GUI hit coordinates.");
    return [front,front,layout,screen,other,hidden,back];
};
typeof(LuaXRuntime).GetMethod("SetLocalGuiHitTest")?.Invoke(runtime,[provider]);
runtime.Run(script.Id);
if(!logs.Contains("LOCAL_GUI_HIT_TEST_OK") || calls!=4) throw new Exception(string.Join(Environment.NewLine,logs)+$" (provider calls {calls})");
Console.WriteLine("LOCAL_GUI_HIT_TEST_OK");
