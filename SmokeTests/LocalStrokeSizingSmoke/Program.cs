using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var parent=new SceneNode {Type="Frame",Name="Frame"};
var stroke=new SceneNode {Type="UIStroke",Name="Stroke",StrokeThickness=.1f};
stroke.Children.Add(new SceneNode {Type="Folder",Name="StrokeSizingMode"});
parent.Children.Add(stroke);
project.Gui.Children[0].Children.Add(parent);
var script=new GameScript {Source="""
local s=game.StarterGui.ScreenGui.Frame.Stroke
assert(s.StrokeSizingMode=="FixedSize","missing UIStroke sizing mode")
assert(s:FindFirstChild("StrokeSizingMode")~=nil,"named child missing")
local count=0
s:GetPropertyChangedSignal("StrokeSizingMode"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
s.StrokeSizingMode=Enum.StrokeSizingMode.ScaledSize
s.StrokeSizingMode=Enum.StrokeSizingMode.ScaledSize
assert(s:GetProperty("StrokeSizingMode")=="ScaledSize","direct mode must commit immediately")
assert(not pcall(function() s.StrokeSizingMode="bad" end),"invalid mode accepted")
local clone=s:Clone()
assert(clone.StrokeSizingMode=="ScaledSize" and math.abs(clone.Thickness-.1)<.001)
s:SetProperty("StrokeSizingMode",Enum.StrokeSizingMode.FixedSize)
assert(s.StrokeSizingMode=="FixedSize")
task.wait(.05)
assert(count==2)
print("LOCAL_STROKE_SIZING_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_STROKE_SIZING_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_STROKE_SIZING_OK");
var helper=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalStrokeSizing")??throw new Exception("Missing stroke sizing helper.");
var border=helper.GetMethod("BorderThickness")!;
var text=helper.GetMethod("TextThickness")!;
var mode=typeof(SceneNode).GetProperty("StrokeSizingMode")!;
void Check(double actual,double expected){if(Math.Abs(actual-expected)>.0001)throw new Exception("Stroke thickness mismatch.");}
mode.SetValue(stroke,"ScaledSize");
Check((double)border.Invoke(null,[stroke,200d,300d])!,20);
Check((double)border.Invoke(null,[stroke,300d,200d])!,20);
Check((double)text.Invoke(null,[stroke,30d])!,3);
Check((double)border.Invoke(null,[stroke,0d,200d])!,0);
Check((double)text.Invoke(null,[stroke,double.NaN])!,0);
mode.SetValue(stroke,"FixedSize");
stroke.StrokeThickness=4;
Check((double)border.Invoke(null,[stroke,200d,300d])!,4);
Check((double)text.Invoke(null,[stroke,30d])!,4);
Console.WriteLine("LOCAL_STROKE_SIZING_MATH_OK");
