using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var button=new SceneNode {Type="TextButton",Name="Button"};
var other=new SceneNode {Type="ImageButton",Name="Other"};
project.Gui.Children[0].Children.AddRange([button,other]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local b,o=g.Button,g.Other
b.MouseButton1Down:Connect(function(x,y,...)
    assert(select("#",...)==0 and type(x)=="number" and type(y)=="number","missing native MouseButton1Down coordinates")
    print("DOWN",x,y)
end)
b.MouseButton1Up:Connect(function(x,y,...)
    assert(select("#",...)==0 and type(x)=="number" and type(y)=="number","missing native MouseButton1Up coordinates")
    print("UP",x,y)
end)
o.MouseButton1Up:Connect(function(x,y) print("OTHER_UP",x,y) end)
b.MouseButton1Click:Connect(function(...) assert(select("#",...)==0); print("CLICK") end)
print("READY")
task.wait(.1)
b.Interactable=false
print("DISABLED")
task.wait(.1)
b.Interactable=true
print("ENABLED")
task.wait(.2)
print("LOCAL_PRIMARY_MOUSE_COORDINATES_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
var begin=typeof(LuaXRuntime).GetMethod("BeginLocalGuiPrimaryPress");
var end=typeof(LuaXRuntime).GetMethod("EndLocalGuiPrimaryPress");
void Down(string id,double x,double y)
{
    if(begin is null)runtime.InvokeGuiMouseButton(id,"MouseButton1Down");
    else begin.Invoke(runtime,[id,x,y]);
}
void Up(string? id,double x,double y)
{
    if(end is null)runtime.InvokeGuiMouseButton(id??button.Id,"MouseButton1Up");
    else end.Invoke(runtime,[id,x,y]);
}
Down(button.Id,12,25);
Down(button.Id,12,25);
Up(null,120,130);
Up(other.Id,44,55);
Down(button.Id,double.NaN,10);
Down(button.Id,20,30);
for(int i=0;i<5;i++)runtime.Update(.025f);
Up(button.Id,21,31);
Down(button.Id,21,31);
for(int i=0;i<5;i++)runtime.Update(.025f);
Down(button.Id,30,40);
runtime.SetWindowFocused(false);
runtime.SetWindowFocused(true);
Up(null,50,60);
Down(button.Id,60,70);
Up(button.Id,61,71);
runtime.InvokeGuiActivated(button.Id);
for(int i=0;i<12;i++)runtime.Update(.025f);
var actual=logs.Where(x=>x.StartsWith("DOWN\t")||x.StartsWith("UP\t")||x.StartsWith("OTHER_UP\t")||x=="CLICK").ToArray();
var expected=new[]{"DOWN\t12\t25","UP\t120\t130","OTHER_UP\t44\t55","DOWN\t20\t30","DOWN\t30\t40","DOWN\t60\t70","UP\t61\t71","CLICK"};
if(!actual.SequenceEqual(expected)||!logs.Contains("LOCAL_PRIMARY_MOUSE_COORDINATES_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PRIMARY_MOUSE_COORDINATES_OK");
