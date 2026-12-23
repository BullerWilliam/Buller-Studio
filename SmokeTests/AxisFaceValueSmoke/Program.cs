using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(Vector3.xAxis == Vector3.new(1,0,0), "xAxis")
    assert(Vector3.yAxis == Vector3.new(0,1,0) and Vector3.zAxis == Vector3.new(0,0,1))
    assert(Vector2.xAxis == Vector2.new(1,0) and Vector2.yAxis == Vector2.new(0,1))
    assert(Vector3.FromAxis(Enum.Axis.X) == Vector3.xAxis)
    assert(Vector3.FromAxis(Enum.Axis.Y) == Vector3.yAxis and Vector3.fromAxis(Enum.Axis.Z) == Vector3.zAxis)
    assert(Vector3.FromNormalId(Enum.NormalId.Right) == Vector3.xAxis)
    assert(Vector3.FromNormalId(Enum.NormalId.Left) == -Vector3.xAxis)
    assert(Vector3.FromNormalId(Enum.NormalId.Top) == Vector3.yAxis)
    assert(Vector3.FromNormalId(Enum.NormalId.Bottom) == -Vector3.yAxis)
    assert(Vector3.FromNormalId(Enum.NormalId.Back) == Vector3.zAxis)
    assert(Vector3.fromNormalId(Enum.NormalId.Front) == -Vector3.zAxis)
    assert(Vector3.FromAxis(Enum.NormalId.Front) == nil and Vector3.FromNormalId(Enum.Axis.X) == nil)
    assert(Vector3.FromAxis({X=1}) == nil and Vector3.FromNormalId(nil) == nil and Vector3.FromAxis("X","Y") == nil)
    assert(not pcall(function() Vector3.xAxis.X = 9 end))
    local axes=Axes.new(Enum.NormalId.Bottom,Enum.Axis.Z,Enum.NormalId.Top)
    assert(typeof(axes)=="Axes" and not axes.X and axes.Y and axes.Z)
    assert(axes.Bottom and axes.Top and axes.Back and axes.Front and not axes.Left and not axes.Right)
    local empty=Axes.new()
    assert(not empty.X and not empty.Y and not empty.Z and not empty.Top and not empty.Right and not empty.Front)
    assert(Axes.new(Enum.Axis.X).Right and Axes.new(Enum.Axis.X).Left)
    local f=Faces.new(Enum.NormalId.Left,Enum.NormalId.Top,Enum.NormalId.Front,Enum.NormalId.Top)
    assert(typeof(f)=="Faces" and f.Left and f.Top and f.Front and not f.Right and not f.Bottom and not f.Back)
    local e=Faces.new()
    assert(not e.Left and not e.Top and not e.Front and not e.Right and not e.Bottom and not e.Back)
    assert(Faces.new(Enum.Axis.X)==nil and Axes.new("unknown")==nil)
    assert(not pcall(function() axes.Y=false end) and not pcall(function() f.Right=true end))
    local v=Instance.new("Vector3Value", workspace)
    v.Name="Direction"
    v.Value=Vector3.FromNormalId(Enum.NormalId.Front)*4
    assert(v.Value==Vector3.new(0,0,-4) and v:Clone().Value==v.Value)
    print("AXIS_FACE_VALUE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("AXIS_FACE_VALUE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
var saved=JsonSerializer.Serialize(scene);
var reopened=JsonSerializer.Deserialize<GameProject>(saved)!;
var check=new GameScript {Source="""
    assert(workspace.Direction.Value==Vector3.FromNormalId(Enum.NormalId.Front)*4)
    print("AXIS_FACE_RELOAD_OK")
    """};
reopened.Scripts.Add(check);
logs.Clear();
new LuaXRuntime(reopened, output:logs.Add).Run(check.Id);
if (!logs.Contains("AXIS_FACE_RELOAD_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("AXIS_FACE_VALUE_OK");
Console.WriteLine("AXIS_FACE_RELOAD_OK");
