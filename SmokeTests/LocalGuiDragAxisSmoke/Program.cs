using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var parent=new SceneNode {Type="Frame",Name="Frame"};
var detector=new SceneNode {Type="UIDragDetector",Name="Drag"};
parent.Children.Add(detector);
project.Gui.Children[0].Children.Add(parent);
var script=new GameScript {Source="""
local d=game.StarterGui.ScreenGui.Frame.Drag
assert(d.DragStyle=="TranslatePlane" and d.DragAxis==Vector2.new(1,0),"missing UIDragDetector drag direction")
local styleChanges,axisChanges=0,0
d:GetPropertyChangedSignal("DragStyle"):Connect(function(...) assert(select("#",...)==0); styleChanges=styleChanges+1 end)
d:GetPropertyChangedSignal("DragAxis"):Connect(function(...) assert(select("#",...)==0); axisChanges=axisChanges+1 end)
d.DragStyle=Enum.UIDragDetectorDragStyle.TranslateLine
d.DragStyle=Enum.UIDragDetectorDragStyle.TranslateLine
d:SetProperty("DragAxis",Vector2.new(2,2))
d.DragAxis=Vector2.new(2,2)
assert(d.DragStyle=="TranslateLine" and d:GetProperty("DragAxis")==Vector2.new(2,2))
assert(not pcall(function() d.DragStyle="Rotate" end))
assert(not pcall(function() d.DragAxis=Vector2.new(0,0) end))
assert(not pcall(function() d.DragAxis=Vector3.new(0,1,0) end))
local clone=d:Clone()
assert(clone.DragStyle=="TranslateLine" and clone.DragAxis==Vector2.new(2,2))
task.wait(.05)
assert(styleChanges==1 and axisChanges==1)
print("LOCAL_GUI_DRAG_AXIS_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_GUI_DRAG_AXIS_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_DRAG_AXIS_OK");
var math=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalGuiDragProjection")??throw new Exception("Missing drag projection.");
var projectDelta=math.GetMethod("Project")??throw new Exception("Missing projection function.");
void Check(string style,float[] axis,double rotation,double x,double y,double expectedX,double expectedY)
{
    if(projectDelta.Invoke(null,[style,axis,rotation,x,y]) is not ValueTuple<double,double> result
        || Math.Abs(result.Item1-expectedX)>.00001 || Math.Abs(result.Item2-expectedY)>.00001)
        throw new Exception($"Drag projection mismatch: {style} rotation {rotation} axis {string.Join(",",axis)}.");
}
Check("TranslatePlane",[1,0],90,10,-20,10,-20);
Check("TranslateLine",[1,0],0,10,20,10,0);
Check("TranslateLine",[0,2],0,10,-20,0,-20);
Check("TranslateLine",[2,2],0,10,20,15,15);
Check("TranslateLine",[1,0],90,10,20,0,20);
Check("TranslateLine",[1,0],-90,10,-20,0,-20);
Check("TranslateLine",[float.MaxValue,0],0,10,20,10,0);
Check("TranslateLine",[0,0],0,10,20,0,0);
Check("TranslateLine",[1,0],0,double.NaN,20,0,0);
Console.WriteLine("LOCAL_GUI_DRAG_PROJECTION_OK");
