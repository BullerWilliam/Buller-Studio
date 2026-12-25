using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var button=new SceneNode {Type="TextButton",Name="Button"};
var frame=new SceneNode {Type="Frame",Name="Frame"};
button.Children.Add(new SceneNode {Type="Folder",Name="Interactable"});
scene.Gui.Children[0].Children.AddRange([button,frame]);
var lua=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local b,f=g.Button,g.Frame
assert(b.Interactable==true and f.Interactable==true,"missing GuiObject.Interactable")
assert(b.Active==true and f.Active==false,"missing GuiObject.Active defaults")
b:GetPropertyChangedSignal("Active"):Connect(function(...) assert(select("#",...)==0); print("ACTIVE",b.Active) end)
b.Active=true
assert(b.Active==true)
b.Active=false
assert(b.Active==false)
assert(b.GuiState==Enum.GuiState.Idle)
assert(not pcall(function() b.GuiState=Enum.GuiState.Press end))
assert(not pcall(function() b.Interactable=0 end))
assert(not pcall(function() b.Active=0 end))
assert(b:FindFirstChild("Interactable")~=nil)
b:GetPropertyChangedSignal("GuiState"):Connect(function(...) assert(select("#",...)==0); print("STATE",b.GuiState) end)
b:GetPropertyChangedSignal("Interactable"):Connect(function(...) assert(select("#",...)==0); print("INTERACTABLE",b.Interactable) end)
b.Activated:Connect(function()print("ACTIVATED") end)
b.MouseButton1Click:Connect(function()print("BUTTON_CLICK") end)
b.MouseButton1Down:Connect(function()print("BUTTON_DOWN") end)
print("GSTATE_READY")
task.wait(.1)
assert(b.GuiState==Enum.GuiState.Press and f.GuiState==Enum.GuiState.Hover)
b.Interactable=false
b.Interactable=false
assert(not b.Interactable and b.GuiState==Enum.GuiState.NonInteractable)
assert(b:GetProperty("GuiState")==Enum.GuiState.NonInteractable)
f:SetProperty("Interactable",false)
f.Active=true
assert(f.Active==true)
assert(f.GuiState==Enum.GuiState.NonInteractable)
print("GSTATE_DISABLED")
task.wait(.1)
assert(b.GuiState==Enum.GuiState.NonInteractable)
b.Interactable=true
assert(b.GuiState==Enum.GuiState.Idle)
print("GSTATE_ENABLED")
task.wait(.1)
assert(b.GuiState==Enum.GuiState.Hover and f.GuiState==Enum.GuiState.NonInteractable)
print("LOCAL_GUI_INTERACTION_STATE_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
void Sample(params (SceneNode,string)[] states)=>typeof(LuaXRuntime).GetMethod("UpdateLocalGuiStateSamples")?.Invoke(runtime,[states]);
void Tick()=>runtime.Update(.025f);
void Until(string marker)
{
    for(int i=0;i<10 && !logs.Contains(marker);i++)Tick();
    if(!logs.Contains(marker))throw new Exception(string.Join(Environment.NewLine,logs));
}
Until("GSTATE_READY");
Sample((button,"Hover"),(frame,"Hover"));Tick();
Sample((button,"Hover"),(frame,"Hover"));Tick();
Sample((button,"Press"),(frame,"Hover"));Tick();
runtime.InvokeGuiActivated(button.Id);
runtime.InvokeGuiMouseButton(button.Id,"MouseButton1Down");
Until("GSTATE_DISABLED");
Sample((button,"Press"),(frame,"Hover"));Tick();
runtime.InvokeGuiActivated(button.Id);
runtime.InvokeGuiMouseButton(button.Id,"MouseButton1Down");
Until("GSTATE_ENABLED");
Sample((button,"Hover"),(frame,"Hover"));Tick();
runtime.InvokeGuiActivated(button.Id);
Until("BUTTON_CLICK");
if(logs.Contains("ACTIVATED")) throw new Exception("GuiObject.Active=false incorrectly fired Activated");
runtime.BeginLocalGuiPrimaryActivationPress(button.Id,0,0,1);
var nativeToken=runtime.EndLocalGuiPrimaryActivationPress(button.Id,0,0);
runtime.InvokeLocalGuiNativeActivated(button.Id);
runtime.CompleteLocalGuiPrimaryRelease(nativeToken);
if(logs.Contains("ACTIVATED")) throw new Exception("Inactive native release incorrectly fired Activated");
button.GuiActive=true;
runtime.BeginLocalGuiPrimaryActivationPress(button.Id,0,0,1);
var activeToken=runtime.EndLocalGuiPrimaryActivationPress(button.Id,0,0);
runtime.InvokeLocalGuiNativeActivated(button.Id);
runtime.CompleteLocalGuiPrimaryRelease(activeToken);

runtime.InvokeGuiActivated(button.Id);
runtime.InvokeGuiMouseButton(button.Id,"MouseButton1Down");
Until("LOCAL_GUI_INTERACTION_STATE_OK");
if(!logs.Where(x=>x.StartsWith("STATE\t")).SequenceEqual(new[]{"STATE\tHover","STATE\tPress","STATE\tNonInteractable","STATE\tIdle","STATE\tHover"})
    || logs.Count(x=>x=="BUTTON_CLICK")!=5 || logs.Count(x=>x=="ACTIVATED")!=2 || logs.Count(x=>x=="BUTTON_DOWN")!=4
    || logs.Count(x=>x=="INTERACTABLE\tfalse")!=1 || logs.Count(x=>x=="INTERACTABLE\ttrue")!=1
    || logs.Count(x=>x=="ACTIVE\ttrue")!=0 || logs.Count(x=>x=="ACTIVE\tfalse")!=1)
    throw new Exception(string.Join(Environment.NewLine,logs));
var savedProperty=typeof(SceneNode).GetProperty("GuiInteractable");
if(savedProperty?.GetValue(frame) is not false || GameProjectStore.CloneSubtree(frame,out _) is not { } clone || savedProperty.GetValue(clone) is not false || typeof(SceneNode).GetProperty("GuiActive")?.GetValue(clone) is not true)
    throw new Exception("Authored interactability was not retained by clone.");
var savePath=Path.Combine(Path.GetTempPath(), "buller-gui-active-" + Guid.NewGuid().ToString("N"));
scene.ProjectPath=savePath;
await GameProjectStore.SaveAsync(scene);
var loaded=await GameProjectStore.LoadAsync(savePath);
var loadedFrame=GameProjectStore.Flatten(loaded).Single(node=>node.Name=="Frame");
if(loadedFrame.GuiActive is not true || loadedFrame.GuiInteractable) throw new Exception("GuiObject.Active did not survive Save/Load.");
Directory.Delete(savePath,true);
Console.WriteLine("LOCAL_GUI_INTERACTION_STATE_OK");
logs.Clear();
lua.Source="""
local g=game.StarterGui.ScreenGui
assert(g.Button.GuiState==Enum.GuiState.Idle)
assert(not g.Frame.Interactable and g.Frame.GuiState==Enum.GuiState.NonInteractable)
print("LOCAL_GUI_INTERACTION_RESET_OK")
""";
runtime.RunAll();
if(!logs.Contains("LOCAL_GUI_INTERACTION_RESET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_INTERACTION_RESET_OK");
