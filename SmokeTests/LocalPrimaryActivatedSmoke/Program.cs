using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var button=new SceneNode {Type="TextButton",Name="Button"};
var other=new SceneNode {Type="ImageButton",Name="Other"};
button.Children.Add(new SceneNode {Type="Folder",Name="Activated"});
button.Children.Add(new SceneNode {Type="Folder",Name="MouseButton1Click"});
project.Gui.Children[0].Children.AddRange([button,other]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local b,o=g.Button,g.Other
assert(typeof(b.Activated)=="RBXScriptSignal" and typeof(b.MouseButton1Click)=="RBXScriptSignal" and b.Activated~=b.MouseButton1Click,"missing separate primary activation signals")
assert(b:FindFirstChild("Activated")~=nil and b:FindFirstChild("MouseButton1Click")~=nil)
b.Activated:Connect(function(...)
    local input,count=...
    if select("#",...)==0 then print("NON_MOUSE"); return end
    assert(select("#",...)==2 and typeof(input)=="InputObject" and input.UserInputType==Enum.UserInputType.MouseButton1 and input.UserInputState==Enum.UserInputState.End)
    assert(typeof(input.Position)=="Vector3" and type(count)=="number")
    print("ACT",input.Position.X,input.Position.Y,count)
end)
b.MouseButton1Click:Connect(function(...) assert(select("#",...)==0); print("CLICK") end)
o.MouseButton1Click:Connect(function(...) assert(select("#",...)==0); print("OTHER_CLICK") end)
print("READY")
task.wait(.2)
print("LOCAL_PRIMARY_ACTIVATED_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
var begin=typeof(LuaXRuntime).GetMethod("BeginLocalGuiPrimaryActivationPress");
var end=typeof(LuaXRuntime).GetMethod("EndLocalGuiPrimaryActivationPress");
var native=typeof(LuaXRuntime).GetMethod("InvokeLocalGuiNativeActivated");
var complete=typeof(LuaXRuntime).GetMethod("CompleteLocalGuiPrimaryRelease");
void Press(string id,double x,double y,int repeat)=>begin?.Invoke(runtime,[id,x,y,repeat]);
long Release(string? id,double x,double y)=>end?.Invoke(runtime,[id,x,y]) is long token?token:0;
void Native(string id)
{
    if(native is null)runtime.InvokeGuiActivated(id);else native.Invoke(runtime,[id]);
}
void Complete(long token)=>complete?.Invoke(runtime,[token]);
void Click(string id,double x,double y,int repeat)
{
    Press(id,x-1,y-1,repeat);
    var token=Release(id,x,y);
    Native(id);Native(id);
    Complete(token);
}
Click(button.Id,12,25,0);
Click(button.Id,13,26,1);
Click(button.Id,14,27,2);
Press(button.Id,15,28,3);var outside=Release(null,200,200);Native(button.Id);Complete(outside);
Click(button.Id,16,29,4);
Press(button.Id,18,31,5);var mismatch=Release(other.Id,20,40);Native(button.Id);Native(other.Id);Complete(mismatch);
Click(other.Id,70,80,0);
Click(button.Id,19,32,1);
Press(button.Id,20,33,2);
runtime.SetWindowFocused(false);runtime.SetWindowFocused(true);
var canceled=Release(button.Id,21,34);Native(button.Id);Complete(canceled);
Click(button.Id,22,35,3);
Press(button.Id,23,36,4);var incomplete=Release(button.Id,24,37);Complete(incomplete);
Click(button.Id,25,38,5);
Native(button.Id);
runtime.InvokeGuiActivated(button.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
var actual=logs.Where(x=>x.StartsWith("ACT\t")||x=="CLICK"||x=="OTHER_CLICK"||x=="NON_MOUSE").ToArray();
var expected=new[]{"ACT\t12\t25\t0","CLICK","ACT\t13\t26\t1","CLICK","ACT\t14\t27\t2","CLICK","ACT\t16\t29\t0","CLICK","OTHER_CLICK","ACT\t19\t32\t0","CLICK","ACT\t22\t35\t0","CLICK","ACT\t25\t38\t0","CLICK","NON_MOUSE","NON_MOUSE","CLICK"};
if(!actual.SequenceEqual(expected)||!logs.Contains("LOCAL_PRIMARY_ACTIVATED_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PRIMARY_ACTIVATED_OK");
