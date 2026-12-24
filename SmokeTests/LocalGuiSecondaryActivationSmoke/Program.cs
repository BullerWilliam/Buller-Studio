using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var text=new SceneNode {Type="TextButton",Name="Text"};
var image=new SceneNode {Type="ImageButton",Name="Image"};
text.Children.Add(new SceneNode {Type="Folder",Name="SecondaryActivated"});
scene.Gui.Children[0].Children.AddRange([text,image]);
var lua=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local t,i=g.Text,g.Image
assert(typeof(t.MouseButton2Down)=="RBXScriptSignal" and typeof(t.MouseButton2Up)=="RBXScriptSignal" and typeof(t.MouseButton2Click)=="RBXScriptSignal" and typeof(t.SecondaryActivated)=="RBXScriptSignal","missing GUI secondary signals")
assert(t:FindFirstChild("SecondaryActivated")~=nil)
t.MouseButton2Down:Connect(function(x,y,...) assert(select("#",...)==0); print("DOWN",x,y) end)
t.MouseButton2Up:Connect(function(x,y,...) assert(select("#",...)==0); print("UP",x,y) end)
t.MouseButton2Click:Connect(function(...) assert(select("#",...)==0); print("CLICK") end)
t.SecondaryActivated:Connect(function(input,...)
 assert(select("#",...)==0 and typeof(input)=="InputObject")
 assert(input.UserInputType==Enum.UserInputType.MouseButton2 and input.UserInputState==Enum.UserInputState.End)
 assert(input.Position==Vector3.new(12,22,0)); print("SECONDARY")
end)
i.MouseButton2Up:Connect(function(x,y) print("IMAGE_UP",x,y) end)
i.MouseButton2Down:Connect(function(x,y) print("IMAGE_DOWN",x,y) end)
i.MouseButton2Click:Connect(function() print("IMAGE_CLICK") end)
i.SecondaryActivated:Connect(function(input) assert(input.Position==Vector3.new(51,61,0)); print("IMAGE_SECONDARY") end)
t.Activated:Connect(function() print("UNEXPECTED_PRIMARY_CLICK") end)
print("READY")
task.wait(.2)
t.Interactable=false
print("DISABLED")
task.wait(.2)
t.Interactable=true
print("REENABLED")
task.wait(.2)
t:Destroy()
print("DESTROYED")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
void Host(string method,params object?[] args)=>typeof(LuaXRuntime).GetMethod(method)?.Invoke(runtime,args);
void Until(string marker) { for(int i=0;i<20 && !logs.Contains(marker);i++)runtime.Update(.025f); if(!logs.Contains(marker))throw new Exception(string.Join(Environment.NewLine,logs));}
Until("READY");
Host("BeginLocalGuiSecondaryPress",text.Id,10d,20d);
Host("BeginLocalGuiSecondaryPress",text.Id,10d,20d);
Host("EndLocalGuiSecondaryPress",text.Id,12d,22d);
Host("BeginLocalGuiSecondaryPress",text.Id,30d,40d);
Host("EndLocalGuiSecondaryPress",image.Id,50d,60d);
Host("BeginLocalGuiSecondaryPress",image.Id,50d,60d);
Host("EndLocalGuiSecondaryPress",image.Id,51d,61d);
Host("BeginLocalGuiSecondaryPress",text.Id,70d,80d);
runtime.SetWindowFocused(false);
Host("EndLocalGuiSecondaryPress",text.Id,75d,85d);
Host("BeginLocalGuiSecondaryPress",text.Id,double.NaN,90d);
Host("BeginLocalGuiSecondaryPress",text.Id,90d,100d);
Until("DISABLED");
Host("BeginLocalGuiSecondaryPress",text.Id,10d,20d);
Host("EndLocalGuiSecondaryPress",text.Id,12d,22d);
Until("REENABLED");
Host("EndLocalGuiSecondaryPress",text.Id,95d,105d);
Until("DESTROYED");
Host("BeginLocalGuiSecondaryPress",text.Id,10d,20d);
Host("EndLocalGuiSecondaryPress",text.Id,12d,22d);
foreach(var marker in new[]{"DOWN\t10\t20","DOWN\t30\t40","DOWN\t70\t80","DOWN\t90\t100","UP\t12\t22","UP\t75\t85","UP\t95\t105","IMAGE_UP\t50\t60","IMAGE_DOWN\t50\t60","IMAGE_UP\t51\t61","IMAGE_CLICK","IMAGE_SECONDARY","CLICK","SECONDARY"})
 if(logs.Count(x=>x==marker)!=1)throw new Exception(string.Join(Environment.NewLine,logs));
if(logs.Any(x=>x.Contains("UNEXPECTED_")||x.Contains("callback:")) || logs.Count(x=>x.StartsWith("DOWN\t"))!=4 || logs.Count(x=>x.StartsWith("UP\t"))!=3)throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_SECONDARY_ACTIVATION_OK");
