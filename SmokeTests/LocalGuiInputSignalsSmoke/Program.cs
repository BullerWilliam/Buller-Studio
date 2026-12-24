using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var frame=new SceneNode {Type="Frame",Name="Frame"};
var child=new SceneNode {Type="Frame",Name="Child"};
frame.Children.Add(new SceneNode {Type="Folder",Name="InputBegan"});
frame.Children.Add(child);
scene.Gui.Children[0].Children.Add(frame);
var lua=new GameScript {Source="""
local f=game.StarterGui.ScreenGui.Frame
assert(typeof(f.InputBegan)=="RBXScriptSignal" and typeof(f.InputChanged)=="RBXScriptSignal" and typeof(f.InputEnded)=="RBXScriptSignal","missing GUI input signals")
assert(f:FindFirstChild("InputBegan")~=nil)
local began,cancelled
local n=0
f.InputBegan:Connect(function(input,...)
 assert(select("#",...)==0 and typeof(input)=="InputObject")
 assert(input.UserInputState==Enum.UserInputState.Begin)
 if input.UserInputType==Enum.UserInputType.MouseButton2 then
  assert(input.Position==Vector3.new(10,20,0)); began=input; print("BEGAN")
 elseif input.UserInputType==Enum.UserInputType.MouseButton1 then
  cancelled=input; print("CANCEL_BEGIN")
 end
end)
local move=f.InputChanged:Connect(function(input)
 assert(input.UserInputState==Enum.UserInputState.Change)
 n=n+1
 if n==1 then assert(input.UserInputType==Enum.UserInputType.MouseMovement and input.Delta==Vector3.new(3,4,0)); print("MOVE")
 elseif n==2 then assert(input.UserInputType==Enum.UserInputType.MouseWheel and input.Position==Vector3.new(13,24,-1)); print("WHEEL") end
end)
f.InputEnded:Connect(function(input)
 if input==began then assert(input.UserInputState==Enum.UserInputState.End and input.Position==Vector3.new(100,120,0)); print("END")
 elseif input==cancelled then assert(input.UserInputState==Enum.UserInputState.Cancel); print("CANCEL") end
end)
f.Child.InputBegan:Connect(function() print("UNEXPECTED_CHILD") end)
print("READY")
task.wait(.5)
move:Disconnect()
print("DISCONNECTED")
task.wait(.5)
f:Destroy()
print("DESTROYED")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
void Host(string method,params object[] args)=>typeof(LuaXRuntime).GetMethod(method)?.Invoke(runtime,args);
void Until(string marker) { for(int i=0;i<30 && !logs.Contains(marker);i++)runtime.Update(.025f); if(!logs.Contains(marker))throw new Exception(string.Join(Environment.NewLine,logs));}
Until("READY");
Host("BeginLocalGuiMouseButton",frame.Id,"MouseButton2",double.NaN,20d);
Host("BeginLocalGuiMouseButton",frame.Id,"MouseButton2",10d,20d);
Host("BeginLocalGuiMouseButton",frame.Id,"MouseButton2",10d,20d);
Host("MoveLocalGuiMouse",frame.Id,13d,24d,0d,0d);
Host("MoveLocalGuiMouse",frame.Id,13d,24d,3d,4d);
Host("WheelLocalGuiMouse",frame.Id,-120,13d,24d);
Host("EndLocalGuiMouseButton","MouseButton2",100d,120d);
Host("EndLocalGuiMouseButton","MouseButton2",100d,120d);
Host("BeginLocalGuiMouseButton",frame.Id,"MouseButton1",30d,40d);
runtime.SetWindowFocused(false);
Until("DISCONNECTED");
Host("MoveLocalGuiMouse",frame.Id,15d,25d,2d,1d);
Until("DESTROYED");
Host("BeginLocalGuiMouseButton",frame.Id,"MouseButton2",10d,20d);
foreach(var marker in new[]{"BEGAN","MOVE","WHEEL","END","CANCEL_BEGIN","CANCEL"})
 if(logs.Count(x=>x==marker)!=1)throw new Exception(string.Join(Environment.NewLine,logs));
if(logs.Contains("UNEXPECTED_CHILD") || logs.Any(x=>x.Contains("callback:")))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_INPUT_SIGNALS_OK");
