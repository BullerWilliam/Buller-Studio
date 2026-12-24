using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var player=new SceneNode {Type="Player",Name="LocalPlayer"};var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};var screen=new SceneNode {Type="ScreenGui",Name="Screen"};var left=new SceneNode {Type="Frame",Name="Left"};var right=new SceneNode {Type="Frame",Name="Right"};
var a=new SceneNode {Type="TextButton",Name="A"};var b=new SceneNode {Type="TextButton",Name="B"};var c=new SceneNode {Type="TextButton",Name="C"};
left.Children.AddRange([a,b]);right.Children.Add(c);screen.Children.AddRange([left,right]);pg.Children.Add(screen);player.Children.Add(pg);scene.Players.Children.Add(player);
a.Children.Add(new SceneNode {Type="Folder",Name="SelectionChanged"});screen.Children.Add(new SceneNode {Type="Folder",Name="SelectionChanged"});
var script=new GameScript {Source="""
local g=game:GetService("GuiService");local s=game.Players.LocalPlayer.PlayerGui.Screen
local l,r=s.Left,s.Right
local a,b,c=l.A,l.B,r.C
assert(a.SelectionChanged~=a:FindFirstChild("SelectionChanged"),"missing GuiBase2d.SelectionChanged")
assert(s.SelectionChanged~=s:FindFirstChild("SelectionChanged"),"screen SelectionChanged not reserved")
local history={}
local function watch(node,id)
 node.SelectionChanged:Connect(function(own,old,new,...)
  assert(select("#",...)==0)
  assert(own==(node==new))
  table.insert(history,id..":"..(old and old.Name or "-")..":"..(new and new.Name or "-"))
 end)
end
watch(a,"a");watch(b,"b");watch(c,"c");watch(l,"l");watch(r,"r");watch(s,"s")
local function check(want)
 table.sort(history);table.sort(want)
 assert(#history==#want,"event count mismatch: "..table.concat(history,","))
 for i=1,#want do assert(history[i]==want[i],table.concat(history,",")) end
 history={}
end
g.SelectedObject=a;g.SelectedObject=a
task.wait(.1);check({"a:-:A","l:-:A","s:-:A"})
print("RIGHT");task.wait(.1);assert(g.SelectedObject==b)
check({"a:A:B","b:A:B","l:A:B","s:A:B"})
g.SelectedObject=c
task.wait(.1);check({"b:B:C","c:B:C","l:B:C","r:B:C","s:B:C"})
g.SelectedObject=nil
task.wait(.1);check({"c:C:-","r:C:-","s:C:-"})
g.SelectedObject=l
task.wait(.1);check({"l:-:Left","s:-:Left"})
g.SelectedObject=b
task.wait(.1);check({"b:Left:B","l:Left:B","s:Left:B"})
b.Visible=false
print("HIDE");task.wait(.1);check({"b:B:-","l:B:-","s:B:-"})
g.SelectedObject=a
task.wait(.1);check({"a:-:A","l:-:A","s:-:A"})
a:Destroy()
assert(g.SelectedObject==nil)
task.wait(.1);check({"l:A:-","s:A:-"})
print("LOCAL_GUI_SELECTION_CHANGED_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.SetLocalGuiSelectionHost(()=>[new(a,10,10,20,20),new(b,55,10,20,20),new(c,100,10,20,20),new(left,0,0,100,60)]);
runtime.Run(script.Id);
void Until(string ready){for(int i=0;i<60&&!logs.Contains(ready);i++)runtime.Update(.025f);if(!logs.Contains(ready))throw new Exception(string.Join(Environment.NewLine,logs));}
Until("RIGHT");if(!runtime.HandleLocalGuiNavigation("DPadRight"))throw new Exception("Navigation not handled.");
Until("HIDE");runtime.GetLocalSelectedGuiCandidate();
Until("LOCAL_GUI_SELECTION_CHANGED_OK");
Console.WriteLine("LOCAL_GUI_SELECTION_CHANGED_OK");
