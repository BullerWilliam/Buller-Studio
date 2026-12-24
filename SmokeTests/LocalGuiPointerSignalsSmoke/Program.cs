using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var frame=new SceneNode {Type="Frame",Name="Frame"};
frame.Children.Add(new SceneNode {Type="Folder",Name="MouseMoved"});
scene.Gui.Children[0].Children.Add(frame);
var lua=new GameScript {Source="""
local f=game.StarterGui.ScreenGui.Frame
assert(typeof(f.MouseMoved)=="RBXScriptSignal","missing GUI MouseMoved signal")
assert(f:FindFirstChild("MouseMoved")~=nil)
local enter=f.MouseEnter:Connect(function(x,y,...)
    assert(x==10 and y==20 and select("#",...)==0)
    print("GUI_ENTER_POSITION_OK")
end)
local leave=f.MouseLeave:Connect(function(x,y,...)
    assert(x==-1 and y==5 and select("#",...)==0)
    print("GUI_LEAVE_POSITION_OK")
end)
local forward=f.MouseWheelForward:Connect(function(x,y,...)
    assert(x==15 and y==25 and select("#",...)==0)
    print("GUI_WHEEL_FORWARD_OK")
end)
local backward=f.MouseWheelBackward:Connect(function(x,y,...)
    assert(x==16 and y==26 and select("#",...)==0)
    print("GUI_WHEEL_BACKWARD_OK")
end)
local count=0
local old
local move=f.MouseMoved:Connect(function(x,y,...)
    assert(select("#",...)==0)
    count=count+1
    assert(x==10+count and y==20+count)
    old:Disconnect()
    print("GUI_MOVE_POSITION_OK")
end)
old=f.MouseMoved:Connect(function() error("STALE_POINTER_CALLBACK") end)
print("POINTER_READY")
task.wait(.1)
assert(count==2 and not old.Connected)
f:Destroy()
assert(not enter.Connected and not leave.Connected and not move.Connected and not forward.Connected and not backward.Connected)
print("GUI_POINTER_DESTROY_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if(!logs.Contains("POINTER_READY"))throw new Exception(string.Join(Environment.NewLine,logs));
void Hover(bool entered,double x,double y)=>typeof(LuaXRuntime).GetMethod("InvokeGuiHover")?.Invoke(runtime,[frame.Id,entered,x,y]);
void Move(double x,double y)=>typeof(LuaXRuntime).GetMethod("InvokeGuiMouseMoved")?.Invoke(runtime,[frame.Id,x,y]);
Hover(true,10,20);
Move(double.NaN,20);
Move(11,21);
Move(12,22);
void Wheel(int delta,double x,double y)=>typeof(LuaXRuntime).GetMethod("InvokeGuiMouseWheel")?.Invoke(runtime,[frame.Id,delta,x,y]);
Wheel(0,0,0);
Wheel(120,15,25);
Wheel(-120,16,26);
Hover(false,-1,5);
for(int i=0;i<8;i++)runtime.Update(.025f);
Move(13,23);
if(logs.Count(x=>x=="GUI_MOVE_POSITION_OK")!=2 || logs.Count(x=>x=="GUI_ENTER_POSITION_OK")!=1
    || logs.Count(x=>x=="GUI_LEAVE_POSITION_OK")!=1 || !logs.Contains("GUI_POINTER_DESTROY_OK")
    || logs.Count(x=>x=="GUI_WHEEL_FORWARD_OK")!=1 || logs.Count(x=>x=="GUI_WHEEL_BACKWARD_OK")!=1
    || logs.Any(x=>x.Contains("STALE_POINTER_CALLBACK") || x.Contains("assertion failed")))
    throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_POINTER_SIGNALS_OK");
var resetFrame=new SceneNode {Type="Frame",Name="ResetFrame"};
scene.Gui.Children[0].Children.Add(resetFrame);
runtime.RegisterExternalSubtree(resetFrame);
lua.Source="""
game.StarterGui.ScreenGui.ResetFrame.MouseMoved:Connect(function(x,y)
    assert(x==1 and y==2)
    print("GUI_POINTER_RESET_DELIVERY")
end)
""";
logs.Clear();
runtime.Run(lua.Id);
typeof(LuaXRuntime).GetMethod("InvokeGuiMouseMoved")?.Invoke(runtime,[resetFrame.Id,1d,2d]);
if(logs.Count(x=>x=="GUI_POINTER_RESET_DELIVERY")!=1)throw new Exception(string.Join(Environment.NewLine,logs));
logs.Clear();
runtime.RunAll();
typeof(LuaXRuntime).GetMethod("InvokeGuiMouseMoved")?.Invoke(runtime,[resetFrame.Id,1d,2d]);
if(logs.Count(x=>x=="GUI_POINTER_RESET_DELIVERY")!=1)throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_POINTER_RESET_OK");
