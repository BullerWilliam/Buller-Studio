using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var parent=new SceneNode {Type="Frame",Name="Handle",Position=[20,30,0],PositionScale=[.1f,.2f]};
var detector=new SceneNode {Type="UIDragDetector",Name="Drag"};
detector.Children.Add(new SceneNode {Type="Folder",Name="ResponseStyle"});
parent.Children.Add(detector);
project.Gui.Children[0].Children.Add(parent);
var script=new GameScript {Source="""
local p=game.StarterGui.ScreenGui.Handle
local d=p.Drag
assert(d.ResponseStyle=="Offset" and d.DragUDim2.X.Offset==0,"missing drag response defaults")
assert(d:FindFirstChild("ResponseStyle")~=nil)
local changes=0
d:GetPropertyChangedSignal("DragUDim2"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
assert(not pcall(function() d.ResponseStyle="bad" end))
d.DragUDim2=UDim2.fromOffset(10,-5)
assert(p.Position.X.Offset==30 and p.Position.Y.Offset==25)
assert(d.DragUDim2.X.Offset==10)
d:SetProperty("ResponseStyle",Enum.UIDragDetectorResponseStyle.Scale)
d.DragUDim2=UDim2.new(.2,10,.3,-5)
assert(math.abs(p.Position.X.Scale-.3)<.001 and math.abs(p.Position.Y.Scale-.5)<.001)
d.ResponseStyle=Enum.UIDragDetectorResponseStyle.CustomOffset
d.DragUDim2=UDim2.fromOffset(25,15)
assert(p.Position.X.Offset==30 and p.Position.Y.Offset==25)
assert(math.abs(p.Position.X.Scale-.3)<.001)
assert(not pcall(function() d.DragUDim2={X={Scale=0,Offset=1},Y={Scale=0,Offset=1}} end))
local clone=d:Clone()
assert(clone.ResponseStyle=="CustomOffset" and clone.DragUDim2.X.Offset==25)
d.DragStart:Connect(function()
    assert(not pcall(function() d.DragUDim2=UDim2.fromOffset(0,0) end))
    print("DRAG_START")
end)
d.DragContinue:Connect(function()
    assert(d.DragUDim2.X.Offset==35 and d.DragUDim2.Y.Offset==20)
    print("DRAG_CONTINUE")
end)
d.DragEnd:Connect(function() print("DRAG_END") end)
print("READY")
task.wait(.1)
assert(changes==4 and p.Position.X.Offset==30)
d.DragUDim2=UDim2.fromOffset(0,0)
assert(d.DragUDim2.X.Offset==0)
print("LOCAL_GUI_DRAG_RESPONSE_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
if(logs.Contains("READY"))
{
    runtime.InvokeUIDragDetectorSignal(detector.Id,"DragStart",5,7);
    typeof(SceneNode).GetProperty("GuiDragTranslationOffset")?.SetValue(detector,new float[]{35,20});
    runtime.SynchronizeExternalProperty(detector,"DragUDim2");
    runtime.InvokeUIDragDetectorSignal(detector.Id,"DragContinue",15,12);
    runtime.InvokeUIDragDetectorSignal(detector.Id,"DragEnd",15,12);
}
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_GUI_DRAG_RESPONSE_OK")||!logs.Contains("DRAG_START")||!logs.Contains("DRAG_CONTINUE")||!logs.Contains("DRAG_END"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_DRAG_RESPONSE_OK");
var helper=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalGuiDragResponse")?.GetMethod("Translate")
    ??throw new Exception("Missing drag response helper.");
void Check(string style,float[] expectedScale,float[] expectedOffset,double x,double y,bool move,double width=200,double height=100)
{
    var next=helper.Invoke(null,[style,new float[]{.1f,.2f},new float[]{3,4},20d,-10d,width,height])!;
    var type=next.GetType();
    var scale=(float[])type.GetProperty("Scale")!.GetValue(next)!;
    var offset=(float[])type.GetProperty("Offset")!.GetValue(next)!;
    if(!scale.Zip(expectedScale,(a,b)=>Math.Abs(a-b)<.00001).All(v=>v)||!offset.Zip(expectedOffset,(a,b)=>Math.Abs(a-b)<.00001).All(v=>v)
        ||Math.Abs((double)type.GetProperty("PixelX")!.GetValue(next)!-x)>.001||Math.Abs((double)type.GetProperty("PixelY")!.GetValue(next)!-y)>.001
        ||(bool)type.GetProperty("MovesParent")!.GetValue(next)! !=move)throw new Exception("Drag response mismatch: "+style);
}
Check("Offset",[.1f,.2f],[23,-6],20,-10,true);
Check("Scale",[.2f,.1f],[3,4],20,-10,true);
Check("CustomOffset",[.1f,.2f],[23,-6],0,0,false);
Check("CustomScale",[.2f,.1f],[3,4],0,0,false);
Check("Scale",[.1f,.1f],[3,4],0,-10,true,0,100);
Console.WriteLine("LOCAL_GUI_DRAG_RESPONSE_MATH_OK");
