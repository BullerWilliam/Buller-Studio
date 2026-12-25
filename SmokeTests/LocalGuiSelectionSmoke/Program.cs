using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var player=new SceneNode {Type="Player",Name="LocalPlayer"};var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};var screen=new SceneNode {Type="ScreenGui",Name="Screen"};var panel=new SceneNode {Type="Frame",Name="Panel"};
var a=new SceneNode {Type="TextButton",Name="A"};var b=new SceneNode {Type="ImageButton",Name="B"};var c=new SceneNode {Type="TextBox",Name="C"};var hidden=new SceneNode {Type="TextButton",Name="Hidden",Visible=false};
a.Children.Add(new SceneNode {Type="Folder",Name="Selectable"});panel.Children.AddRange([a,b,c,hidden]);screen.Children.Add(panel);pg.Children.Add(screen);player.Children.Add(pg);scene.Players.Children.Add(player);
var script=new GameScript {Source="""
local g=game:GetService("GuiService");local p=game.Players.LocalPlayer.PlayerGui.Screen.Panel
assert(p.A.Selectable==true and p.B.Selectable==true and p.C.Selectable==true and p.Selectable==false,"missing Selectable defaults")
assert(g.SelectedObject==nil and g.GuiNavigationEnabled==true and g.AutoSelectGuiEnabled==true)
assert(not pcall(function() g.GetGuiInset=1 end) and not pcall(function() g.TopbarInset=1 end))
assert(p.A:FindFirstChild("Selectable")~=nil and p.A.SelectionOrder==0)
assert(not pcall(function() p.A.Selectable=1 end) and not pcall(function() p.A.SelectionOrder=1.5 end))
p.A.SelectionOrder=5;p.B.SelectionOrder=-1;p.C.SelectionOrder=2
local gained,lost,changed=0,0,0
p.B.SelectionGained:Connect(function(direction,...) assert(select("#",...)==0); print("BGAIN:"..direction); gained=gained+1 end)
p.B.SelectionLost:Connect(function(direction,...) assert(select("#",...)==0); print("BLOST:"..direction); lost=lost+1 end)
g:GetPropertyChangedSignal("SelectedObject"):Connect(function(...) assert(select("#",...)==0); changed=changed+1 end)
g:Select(p);assert(g.SelectedObject==p.B,"SelectionOrder ignored")
p.B.Selectable=false;assert(g.SelectedObject==p.B,"disabling selection must preserve current object")
print("SELECT_READY")
task.wait(.1)
assert(g.SelectedObject==p.A)
g.SelectedObject=p.C;assert(g.SelectedObject==p.C)
g.SelectedObject=p.C
g.GuiNavigationEnabled=false
print("NAV_DISABLED")
task.wait(.1)
assert(g.SelectedObject==p.C)
g.GuiNavigationEnabled=true;g.AutoSelectGuiEnabled=false;g.SelectedObject=nil
print("AUTO_DISABLED")
task.wait(.1)
assert(g.SelectedObject==nil)
g.AutoSelectGuiEnabled=true
print("AUTO_ENABLED")
task.wait(.1)
assert(g.SelectedObject==p.C and gained==1 and lost==1 and changed==5)
p.C.Visible=false
task.wait(.1)
assert(g.SelectedObject==nil and changed==6)
print("LOCAL_GUI_SELECTION_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);
var candidateType=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalGuiSelectionCandidate");
if(candidateType is not null)
{
    var candidates=Array.CreateInstance(candidateType,4);
    candidates.SetValue(Activator.CreateInstance(candidateType,a,10d,10d,20d,20d),0);
    candidates.SetValue(Activator.CreateInstance(candidateType,b,60d,10d,20d,20d),1);
    candidates.SetValue(Activator.CreateInstance(candidateType,c,60d,60d,20d,20d),2);
    candidates.SetValue(Activator.CreateInstance(candidateType,hidden,5d,5d,20d,20d),3);
    var host=typeof(LuaXRuntime).GetMethod("SetLocalGuiSelectionHost")!;
    var ret=host.GetParameters()[0].ParameterType.GetGenericArguments()[0];
    var body=System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.Constant(candidates),ret);
    host.Invoke(runtime,[System.Linq.Expressions.Expression.Lambda(host.GetParameters()[0].ParameterType,body).Compile()]);
}
var navigate=typeof(LuaXRuntime).GetMethod("HandleLocalGuiNavigation");
bool Nav(string key)=>navigate?.Invoke(runtime,[key]) is true;
runtime.Run(script.Id);
void Until(string ready){for(int i=0;i<30&&!logs.Contains(ready);i++)runtime.Update(.025f);if(!logs.Contains(ready))throw new Exception(string.Join(Environment.NewLine,logs));}
Until("SELECT_READY");if(!Nav("Left"))throw new Exception("Directional selection not handled.");
Until("NAV_DISABLED");if(Nav("Left"))throw new Exception("Disabled navigation consumed input.");
Until("AUTO_DISABLED");if(Nav("BackSlash"))throw new Exception("Disabled auto selection consumed input.");
Until("AUTO_ENABLED");runtime.SetGamepadAvailable(true);if(!Nav("ButtonSelect"))throw new Exception("Auto selection not handled.");
Until("LOCAL_GUI_SELECTION_OK");
if(!logs.Contains("BGAIN:None")||!logs.Contains("BLOST:Left"))throw new Exception("Selection directions mismatch.");
Console.WriteLine("LOCAL_GUI_SELECTION_OK");
