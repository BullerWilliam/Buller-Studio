using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var parent=new SceneNode {Type="Frame",Name="Handle",Position=[20,30,0]};var detector=new SceneNode {Type="UIDragDetector",Name="Drag"};
detector.Children.Add(new SceneNode {Type="Folder",Name="MinDragTranslation"});detector.Children.Add(new SceneNode {Type="Folder",Name="MaxDragTranslation"});parent.Children.Add(detector);scene.Gui.Children[0].Children.Add(parent);
var script=new GameScript {Source="""
local p=game.StarterGui.ScreenGui.Handle
local d=p.Drag
assert(d.MinDragTranslation==UDim2.fromOffset(0,0) and d.MaxDragTranslation==UDim2.fromOffset(0,0),"missing drag translation bounds")
assert(d:FindFirstChild("MinDragTranslation")~=nil and d:FindFirstChild("MaxDragTranslation")~=nil)
local minChanges,maxChanges=0,0
d:GetPropertyChangedSignal("MinDragTranslation"):Connect(function(...) assert(select("#",...)==0); minChanges=minChanges+1 end)
d:GetPropertyChangedSignal("MaxDragTranslation"):Connect(function(...) assert(select("#",...)==0); maxChanges=maxChanges+1 end)
d.MinDragTranslation=UDim2.new(-.1,-10,-.2,-20)
d.MinDragTranslation=UDim2.new(-.1,-10,-.2,-20)
d:SetProperty("MaxDragTranslation",UDim2.new(.2,20,.3,30))
assert(d:GetProperty("MinDragTranslation").X.Offset==-10 and d.MaxDragTranslation.Y.Offset==30)
assert(not pcall(function() d.MinDragTranslation={X={Scale=0,Offset=1},Y={Scale=0,Offset=1}} end))
assert(not pcall(function() d.MaxDragTranslation=1 end))
local clone=d:Clone();assert(clone.MinDragTranslation==d.MinDragTranslation and clone.MaxDragTranslation==d.MaxDragTranslation)
d.DragUDim2=UDim2.fromOffset(100,50)
assert(d.DragUDim2.X.Offset==100 and p.Position.X.Offset==120,"bounds must not forcibly constrain scripted position")
task.wait(.05)
assert(minChanges==1 and maxChanges==1)
print("LOCAL_GUI_DRAG_BOUNDS_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(script.Id);for(int i=0;i<15;i++)runtime.Update(.025f);if(!logs.Contains("LOCAL_GUI_DRAG_BOUNDS_OK"))throw new Exception(string.Join(Environment.NewLine,logs));Console.WriteLine("LOCAL_GUI_DRAG_BOUNDS_OK");
var helper=typeof(LocalGuiDragResponse).GetMethod("TranslateBounded")??throw new Exception("Missing bounded drag helper.");
void Set(string name,float[] value)=>typeof(SceneNode).GetProperty(name)!.SetValue(detector,value);
Set("GuiDragMinScale",[-.1f,-.2f]);Set("GuiDragMaxScale",[.2f,.3f]);Set("GuiDragMinOffset",[-10,-20]);Set("GuiDragMaxOffset",[20,30]);
void Check(string style,string drag,float[] startScale,float[] startOffset,double x,double y,float[] expectedScale,float[] expectedOffset,double px,double py)
{
 detector.GuiDragResponseStyle=style;detector.GuiDragStyle=drag;
 var r=(LocalGuiDragResponse.Translation)helper.Invoke(null,[detector,startScale,startOffset,x,y,200d,100d])!;
 if(!r.Scale.Zip(expectedScale,(a,b)=>Math.Abs(a-b)<.00001).All(v=>v)||!r.Offset.Zip(expectedOffset,(a,b)=>Math.Abs(a-b)<.00001).All(v=>v)||Math.Abs(r.PixelX-px)>.001||Math.Abs(r.PixelY-py)>.001)throw new Exception("Bounded drag mismatch: "+style+"/"+drag);
}
Check("Offset","TranslatePlane",[0,0],[0,0],100,-100,[0,0],[20,-20],20,-20);
Check("Scale","TranslatePlane",[0,0],[0,0],100,-100,[.2f,-.2f],[0,0],40,-20);
Check("CustomOffset","TranslatePlane",[0,0],[0,0],100,100,[0,0],[20,30],0,0);
Check("CustomScale","TranslatePlane",[0,0],[0,0],-100,100,[-.1f,.3f],[0,0],0,0);
Check("Offset","TranslateLine",[0,0],[0,0],100,50,[0,0],[20,10],20,10);
Check("Scale","TranslateLine",[0,0],[0,0],100,50,[.2f,.2f],[0,0],40,20);
Check("Offset","TranslatePlane",[0,0],[100,50],10,10,[0,0],[100,50],0,0);
Check("Offset","TranslatePlane",[0,0],[100,50],-10,-10,[0,0],[90,40],-10,-10);
Set("GuiDragMaxOffset",[20,-20]);Check("Offset","TranslatePlane",[0,0],[0,0],100,100,[0,0],[100,100],100,100);
Console.WriteLine("LOCAL_GUI_DRAG_BOUNDS_MATH_OK");
