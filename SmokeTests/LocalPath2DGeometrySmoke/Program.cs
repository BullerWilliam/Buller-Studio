using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local g=Instance.new("ScreenGui",game.StarterGui);g.Name="Paths"
    local f=Instance.new("Frame",g);f.Name="Frame";f.Size=UDim2.fromOffset(200,100)
    local p=Instance.new("Path2D",f)
    local function point(x,y) return Path2DControlPoint.new(UDim2.fromOffset(x,y)) end
    local function near(x,y,error) return math.abs(x-y)<(error or .001) end
    p:SetControlPoints({point(0,0),point(10,0),point(110,0)})
    assert(near(p:GetLength(),110),"unequal segment length")
    assert(near(p:GetPositionOnCurve(.5).X.Offset,10))
    assert(near(p:GetPositionOnCurveArcLength(.5).X.Offset,55,.01),"nonuniform parameter arc inversion")
    assert((p:GetTangentOnCurve(.5)-Vector2.new(1,0)).Magnitude<.001)
    assert((p:GetTangentOnCurveArcLength(.5)-Vector2.new(1,0)).Magnitude<.001)
    p:SetControlPoints({
        Path2DControlPoint.new(UDim2.fromOffset(0,0),UDim2.fromOffset(0,0),UDim2.fromOffset(0,100)),
        Path2DControlPoint.new(UDim2.fromOffset(100,0),UDim2.fromOffset(0,100),UDim2.fromOffset(0,0))
    })
    p.Thickness=10
    assert(near(p:GetLength(),200,.01),"analytical cubic length")
    local rect=p:GetBoundingRect()
    assert(typeof(rect)=="Rect" and (rect.Min-Vector2.new(-5,-5)).Magnitude<.001 and (rect.Max-Vector2.new(105,80)).Magnitude<.001,"actual cubic extrema and stroke")
    assert((p:GetTangentOnCurve(0)-Vector2.new(0,1)).Magnitude<.001)
    assert((p:GetTangentOnCurve(1)-Vector2.new(0,-1)).Magnitude<.001)
    local mid=p:GetPositionOnCurveArcLength(.5)
    assert(near(mid.X.Offset,50,.01) and near(mid.Y.Offset,75,.01))
    p:SetControlPoints({point(0,0),point(3,4),point(6,0)})
    p.Closed=true
    assert(near(p:GetLength(),16,.01) and p:GetPositionOnCurveArcLength(1).X.Offset==0)
    p.Closed=false
    p:SetControlPoints({Path2DControlPoint.new(UDim2.fromScale(0,0)),Path2DControlPoint.new(UDim2.fromScale(.5,0))})
    assert(near(p:GetLength(),100,.01))
    f.Size=UDim2.fromOffset(400,100)
    assert(near(p:GetLength(),200,.01),"parent resize affects scaled paths")
    assert(near(p:GetPositionOnCurveArcLength(.25).X.Scale,.125,.0001))
    local c=p:Clone();c.Name="Degenerate";c:SetProperty("Parent",f)
    c:SetControlPoints({point(1,2),point(1,2),point(1,2)})
    assert(c:GetLength()==0 and c:GetTangentOnCurveArcLength(.5)==Vector2.zero)
    c:SetControlPoints({})
    assert(c:GetLength()==0 and not pcall(function() c:GetTangentOnCurve(.5) end))
    assert(not pcall(function() p:GetPositionOnCurveArcLength(-.1) end))
    assert(not pcall(function() p:GetTangentOnCurveArcLength(0/0) end))
    print("LOCAL_PATH2D_GEOMETRY_OK")
    ""","LOCAL_PATH2D_GEOMETRY_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local p=game.StarterGui.Paths.Frame.Path2D
    assert(math.abs(p:GetLength()-200)<.01)
    assert(math.abs(p:GetPositionOnCurveArcLength(.75).X.Scale-.375)<.0001)
    assert(p.Parent.Degenerate:GetLength()==0)
    print("LOCAL_PATH2D_GEOMETRY_RELOAD_OK")
    ""","LOCAL_PATH2D_GEOMETRY_RELOAD_OK");
var measured=new GameProject();
var local=new SceneNode{Type="Player",Name="LocalPlayer"};
var playerGui=new SceneNode{Type="PlayerGui",Name="PlayerGui"};
var screen=new SceneNode{Type="ScreenGui",Name="Screen"};
var frame=new SceneNode{Type="Frame",Name="Frame",Size=[10,10,1]};
screen.Children.Add(frame);playerGui.Children.Add(screen);local.Children.Add(playerGui);measured.Players.Children.Add(local);
var measuredScript=new GameScript{Name="Measured",Source="""
    local f=game.Players.LocalPlayer.PlayerGui.Screen.Frame
    local p=Instance.new("Path2D",f)
    p:SetControlPoints({Path2DControlPoint.new(UDim2.fromScale(0,0)),Path2DControlPoint.new(UDim2.fromScale(1,0))})
    assert(math.abs(p:GetLength()-300)<.01,"measured geometry takes precedence over authored dimensions")
    local rect=p:GetBoundingRect();assert(math.abs(rect.Max.X-300.5)<.001)
    print("LOCAL_PATH2D_MEASURED_OK")
    task.wait()
    assert(math.abs(p:GetLength()-450)<.01)
    print("LOCAL_PATH2D_MEASURED_RESIZE_OK")
    """};
measured.Scripts.Add(measuredScript);var measuredLogs=new List<string>();
var runtime=new LuaXRuntime(measured,output:measuredLogs.Add);
double measuredWidth=300;
runtime.SetLocalGuiGeometryProvider(node=>ReferenceEquals(node,frame)?[40,50,measuredWidth,120]:[0,0,800,600]);
runtime.Run(measuredScript.Id);
if(!measuredLogs.SequenceEqual(["LOCAL_PATH2D_MEASURED_OK"]))throw new Exception(string.Join(Environment.NewLine,measuredLogs));
measuredWidth=450;
for(int i=0;i<4;i++)runtime.Update(.025f);
if(!measuredLogs.Contains("LOCAL_PATH2D_MEASURED_RESIZE_OK"))throw new Exception(string.Join(Environment.NewLine,measuredLogs));
Console.WriteLine("LOCAL_PATH2D_MEASURED_OK");Console.WriteLine("LOCAL_PATH2D_MEASURED_RESIZE_OK");
const int samples=100000;
var cumulative=new double[samples+1];
static (double X,double Y) Curve(double t)
{
    double u=1-t;
    return (3*u*t*t*20+200*t*t*t,600*u*u*t-30*u*t*t+20*t*t*t);
}
var previous=Curve(0);
for(int i=1;i<=samples;i++)
{
    var next=Curve((double)i/samples);
    cumulative[i]=cumulative[i-1]+Math.Sqrt(Math.Pow(next.X-previous.X,2)+Math.Pow(next.Y-previous.Y,2));previous=next;
}
int index=Array.BinarySearch(cumulative,cumulative[^1]*.25);
if(index<0)index=~index;
var quarter=Curve((double)index/samples);
string expected=FormattableString.Invariant($"assert(math.abs(p:GetLength()-{cumulative[^1]:R})<.03);local q=p:GetPositionOnCurveArcLength(.25);assert(math.abs(q.X.Offset-{quarter.X:R})<.03 and math.abs(q.Y.Offset-{quarter.Y:R})<.03)");
Run(new GameProject(),"""
    local p=Instance.new("Path2D")
    p:SetControlPoints({Path2DControlPoint.new(UDim2.fromOffset(0,0),UDim2.fromOffset(0,0),UDim2.fromOffset(0,200)),Path2DControlPoint.new(UDim2.fromOffset(200,20),UDim2.fromOffset(-180,-30),UDim2.fromOffset(0,0))})
    """+Environment.NewLine+expected+Environment.NewLine+"print('LOCAL_PATH2D_ASYMMETRIC_ORACLE_OK')","LOCAL_PATH2D_ASYMMETRIC_ORACLE_OK");
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();var script=new GameScript{Source=source};scene.Scripts.Add(script);var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
    if(!logs.SequenceEqual([sentinel,$"{script.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}
