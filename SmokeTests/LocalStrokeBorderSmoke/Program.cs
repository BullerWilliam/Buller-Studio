using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var frame=new SceneNode {Type="Frame",Name="Frame"};
var stroke=new SceneNode {Type="UIStroke",Name="Stroke",StrokeThickness=8};
foreach(var name in new[]{"BorderStrokePosition","BorderOffset","ZIndex"})stroke.Children.Add(new SceneNode {Type="Folder",Name=name});
frame.Children.Add(stroke);project.Gui.Children[0].Children.Add(frame);
var script=new GameScript {Source="""
local s=game.StarterGui.ScreenGui.Frame.Stroke
assert(s.BorderStrokePosition=="Outer","missing UIStroke border position")
assert(s.BorderOffset.Scale==0 and s.BorderOffset.Offset==0 and s.ZIndex==1)
local posChanges,offsetChanges,zChanges=0,0,0
s:GetPropertyChangedSignal("BorderStrokePosition"):Connect(function(...) assert(select("#",...)==0); posChanges=posChanges+1 end)
s:GetPropertyChangedSignal("BorderOffset"):Connect(function(...) assert(select("#",...)==0); offsetChanges=offsetChanges+1 end)
s:GetPropertyChangedSignal("ZIndex"):Connect(function(...) assert(select("#",...)==0); zChanges=zChanges+1 end)
s.BorderStrokePosition=Enum.BorderStrokePosition.Center
s.BorderStrokePosition=Enum.BorderStrokePosition.Center
s.BorderOffset=UDim.new(.1,-2)
s.BorderOffset=UDim.new(.1,-2)
s.ZIndex=4
s:SetProperty("ZIndex",4)
assert(s:GetProperty("BorderStrokePosition")=="Center" and s.ZIndex==4)
assert(math.abs(s:GetProperty("BorderOffset").Scale-.1)<.001 and s.BorderOffset.Offset==-2)
assert(not pcall(function() s.BorderStrokePosition="invalid" end))
assert(not pcall(function() s.BorderOffset={Scale=0,Offset=1} end))
assert(not pcall(function() s.ZIndex=2.5 end))
assert(s:FindFirstChild("BorderOffset")~=nil and s:FindFirstChild("BorderStrokePosition")~=nil and s:FindFirstChild("ZIndex")~=nil)
local c=s:Clone()
assert(c.BorderStrokePosition=="Center" and c.BorderOffset.Offset==-2 and c.ZIndex==4)
s:SetProperty("BorderStrokePosition",Enum.BorderStrokePosition.Inner)
s:SetProperty("BorderOffset",UDim.new(0,-3))
assert(s.BorderStrokePosition=="Inner" and s.BorderOffset.Offset==-3)
task.wait(.05)
assert(posChanges==2 and offsetChanges==2 and zChanges==1)
print("LOCAL_STROKE_BORDER_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_STROKE_BORDER_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_STROKE_BORDER_OK");
var type=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalStrokeBorderGeometry")!;
var resolve=type.GetMethod("Resolve")!;var position=typeof(SceneNode).GetProperty("StrokeBorderPosition")!;var offset=typeof(SceneNode).GetProperty("StrokeBorderOffset")!;
void Check(string mode,float[] delta,double expansion,double thickness=8)
{
    position.SetValue(stroke,mode);offset.SetValue(stroke,delta);
    var result=((double X,double Y,double Width,double Height,double Thickness))resolve.Invoke(null,[stroke,100d,60d])!;
    if(Math.Abs(result.X+expansion)>.001||Math.Abs(result.Y+expansion)>.001||Math.Abs(result.Width-100-2*expansion)>.001||Math.Abs(result.Height-60-2*expansion)>.001||Math.Abs(result.Thickness-thickness)>.001)throw new Exception("Stroke overlay geometry mismatch.");
}
Check("Outer",[0,0],8);Check("Center",[0,0],4);Check("Inner",[0,0],0);Check("Outer",[.1f,-2],12);Check("Inner",[0,-5],-5);
stroke.StrokeSizingMode="ScaledSize";stroke.StrokeThickness=.1f;Check("Center",[.1f,0],9,6);
position.SetValue(stroke,"Inner");offset.SetValue(stroke,new float[]{0,-100});
if(resolve.Invoke(null,[stroke,100d,60d]) is not null)throw new Exception("Collapsed geometry must not draw.");
Console.WriteLine("LOCAL_STROKE_BORDER_MATH_OK");
