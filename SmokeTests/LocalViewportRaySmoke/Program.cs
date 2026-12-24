using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var camera=new SceneNode{Type="Camera",Name="Camera",Position=[99,99,99]};
camera.Children.Add(new SceneNode{Type="Folder",Name="ViewportPointToRay"});
scene.Workspace.Children.Add(camera);
var other=new SceneNode{Type="Camera",Name="OtherCamera"};scene.ReplicatedStorage.Children.Add(other);
scene.Workspace.Children.Add(new SceneNode{Type="Part",Name="SelectionTarget",Position=[2,3,-3],Size=[2,2,2],Anchored=true});
var lua=new GameScript{Source="""
local c=workspace.CurrentCamera
assert(type(c.ViewportPointToRay)=="function" and type(c.ScreenPointToRay)=="function" and type(c.WorldToScreenPoint)=="function","local camera inverse projection methods missing")
assert(c:FindFirstChild("ViewportPointToRay").ClassName=="Folder")
local function near(a,b,tolerance) assert((a-b).Magnitude<(tolerance or .0001),"vector mismatch") end
local center=c:ViewportPointToRay(400,300)
assert(typeof(center)=="Ray")
near(center.Origin,Vector3.new(2,3,7));near(center.Direction,Vector3.new(0,0,-1))
local hit=workspace:Raycast(center.Origin,center.Direction*20)
assert(hit and hit.Instance==workspace.SelectionTarget)
near(hit.Position,Vector3.new(2,3,-2))
local moved=c:ViewportPointToRay(400,300,3)
near(moved.Origin,Vector3.new(2,3,4));near(moved.Direction,center.Direction)
local corner=c:ViewportPointToRay(700,200)
assert(math.abs(corner.Direction.Magnitude-1)<.00001)
near(corner.Origin,center.Origin)
local world=corner.Origin+corner.Direction*12
local point,visible=c:WorldToViewportPoint(world)
assert(math.abs(point.X-700)<.001 and math.abs(point.Y-200)<.001 and point.Z>0 and visible)
local shifted=c:ViewportPointToRay(700,200,4)
near(shifted.Origin,corner.Origin+corner.Direction*4)
near(shifted.Direction,corner.Direction)
local neg=c:ViewportPointToRay(700,200,-2);near(neg.Origin,corner.Origin-corner.Direction*2)
local screen=c:ScreenPointToRay(700,200,4)
near(screen.Origin,shifted.Origin);near(screen.Direction,shifted.Direction)
local screenPoint,screenVisible=c:WorldToScreenPoint(world)
near(screenPoint,point,.001);assert(screenVisible==visible)
local outside=c:ViewportPointToRay(-100,850)
local off,seen=c:WorldToScreenPoint(outside.Origin+outside.Direction*15)
assert(math.abs(off.X+100)<.002 and math.abs(off.Y-850)<.002 and not seen)
local function bad(fn) assert(not pcall(fn)) end
bad(function() c:ViewportPointToRay("400",300) end)
bad(function() c:ViewportPointToRay(400) end)
bad(function() c:ViewportPointToRay(400,300,math.huge) end)
bad(function() c:ScreenPointToRay(0/0,300) end)
bad(function() c:ViewportPointToRay(400,300,0,1) end)
bad(function() c:ViewportPointToRay(2000000,300) end)
bad(function() game.ReplicatedStorage.OtherCamera:ViewportPointToRay(0,0) end)
bad(function() game.ReplicatedStorage.OtherCamera:ScreenPointToRay(0,0) end)
bad(function() game.ReplicatedStorage.OtherCamera:WorldToScreenPoint(Vector3.zero) end)
print("LOCAL_VIEWPORT_RAY_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);
static (Matrix4x4 ScreenViewProjection,Vector3 Position,Vector3 LookDirection,double DpiScale,double Width,double Height) MakeFrame(Vector3 pos,Vector3 look,Vector3 up,float width,float height,double dpi)
{
    var view=Matrix4x4.CreateLookAt(pos,pos+look,up);
    var projection=Matrix4x4.CreatePerspectiveFieldOfView(65*MathF.PI/180,width/height,.1f,1000);
    var viewport=new Matrix4x4(width/2,0,0,0,0,-height/2,0,0,0,0,1,0,width/2,height/2,0,1);
    return(view*projection*viewport,pos,look,dpi,width,height);
}
(Matrix4x4 ScreenViewProjection,Vector3 Position,Vector3 LookDirection,double DpiScale,double Width,double Height)? current=MakeFrame(new(2,3,7),new(0,0,-1),Vector3.UnitY,1200,900,1.5);
Func<SceneNode,(Matrix4x4 ScreenViewProjection,Vector3 Position,Vector3 LookDirection,double DpiScale,double Width,double Height)?> provider=node=>ReferenceEquals(node,camera)?current:throw new Exception("wrong camera requested");
typeof(LuaXRuntime).GetMethod("SetLocalViewportRayFrame")?.Invoke(runtime,[provider]);
runtime.SetLocalViewportProjection((node,world)=>
{
    if(!ReferenceEquals(node,camera)||current is not {} f)return null;
    var projected=Vector4.Transform(new Vector4(world,1),f.ScreenViewProjection);
    return(new Vector2((float)(projected.X/projected.W/f.DpiScale),(float)(projected.Y/projected.W/f.DpiScale)),f.Position,f.LookDirection,f.Width/f.DpiScale,f.Height/f.DpiScale);
});
runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_VIEWPORT_RAY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
current=MakeFrame(new(15,-2,7),new(1,.2f,-.4f),new(0,1,.3f),1600,800,2);
lua.Source="""
local c=workspace.CurrentCamera
local center=c:ViewportPointToRay(400,200)
assert((center.Origin-Vector3.new(15,-2,7)).Magnitude<.0001)
assert((center.Direction-Vector3.new(1,.2,-.4).Unit).Magnitude<.0001)
for i=0,30 do
    local x=30+i*23;local y=10+i*12
    local ray=c:ScreenPointToRay(x,y)
    local p,seen=c:WorldToScreenPoint(ray.Origin+ray.Direction*30)
    assert(math.abs(p.X-x)<.005 and math.abs(p.Y-y)<.005 and seen)
end
print("LOCAL_VIEWPORT_RAY_ROTATED_OK")
""";
logs.Clear();runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_VIEWPORT_RAY_ROTATED_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var good=current!.Value;
lua.Source="""
local c=workspace.CurrentCamera
assert(not pcall(function() c:ViewportPointToRay(0,0) end))
print("LOCAL_VIEWPORT_RAY_INVALID_OK")
""";
foreach(var invalid in new (Matrix4x4,Vector3,Vector3,double,double,double)?[]{null,(new Matrix4x4(),good.Position,good.LookDirection,good.DpiScale,good.Width,good.Height),(good.ScreenViewProjection,good.Position,Vector3.Zero,good.DpiScale,good.Width,good.Height),(good.ScreenViewProjection,good.Position,good.LookDirection,0,good.Width,good.Height),(good.ScreenViewProjection,good.Position,good.LookDirection,good.DpiScale,0,good.Height)})
{
    current=invalid;logs.Clear();runtime.Run(lua.Id);
    if(!logs.Contains("LOCAL_VIEWPORT_RAY_INVALID_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
}
Console.WriteLine("LOCAL_VIEWPORT_RAY_OK");Console.WriteLine("LOCAL_VIEWPORT_RAY_ROTATED_OK");Console.WriteLine("LOCAL_VIEWPORT_RAY_INVALID_OK");
