using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
scene.Workspace.Children.Add(new SceneNode {Type="Part",Name="RouteFloor",Position=[0,-.5f,0],Size=[40,1,40],Anchored=true});
var lua=new GameScript {Source="""
    assert(type(PathWaypoint)=="table" and type(PathWaypoint.new)=="function","PathWaypoint constructor absent")
    local default=PathWaypoint.new()
    assert(typeof(default)=="PathWaypoint" and typeof(default.Position)=="Vector3")
    assert(default.Position==Vector3.zero and default.Action==Enum.PathWaypointAction.Walk and default.Label=="")
    assert(default==PathWaypoint.new(nil,nil,nil),"local default value equality")
    local jump=PathWaypoint.new(Vector3.new(0,5,0),Enum.PathWaypointAction.Jump," Ledge ☃ ")
    assert(typeof(jump)=="PathWaypoint" and jump.Position==Vector3.new(0,5,0) and jump.Action==Enum.PathWaypointAction.Jump and jump.Label==" Ledge ☃ ")
    assert(jump==PathWaypoint.new(jump.Position,jump.Action,jump.Label))
    assert(jump~=PathWaypoint.new(jump.Position,jump.Action,"Ledge") and jump~=PathWaypoint.new(jump.Position,Enum.PathWaypointAction.Walk,jump.Label))
    local custom=PathWaypoint.new(Vector3.new(10,0,-5),Enum.PathWaypointAction.Custom,"Bridge")
    assert(custom.Position==Vector3.new(10,0,-5) and custom.Action==Enum.PathWaypointAction.Custom and custom.Label=="Bridge")
    local walk=PathWaypoint.new(Vector3.new(4,5,6))
    assert(walk.Action==Enum.PathWaypointAction.Walk and walk.Label=="" and walk.Position==Vector3.new(4,5,6))
    assert(not pcall(PathWaypoint.new,Vector2.new()) and not pcall(PathWaypoint.new,Vector3.new(math.huge,0,0)) and not pcall(PathWaypoint.new,{}))
    assert(not pcall(PathWaypoint.new,Vector3.zero,"Fly") and not pcall(PathWaypoint.new,Vector3.zero,0) and not pcall(PathWaypoint.new,Vector3.zero,Enum.PathWaypointAction.Walk,{}))
    assert(not pcall(PathWaypoint.new,Vector3.zero,Enum.PathWaypointAction.Walk,"",1))
    assert(not pcall(function() jump.Action=Enum.PathWaypointAction.Walk end) and not pcall(function() jump.Label="changed" end))
    assert(not pcall(function() jump.Position=Vector3.zero end) and getmetatable(jump)==false,"ordinary immutable value")
    assert(jump.Label==" Ledge ☃ " and jump.Action==Enum.PathWaypointAction.Jump and jump.Position.Y==5)
    assert(jump~={Position=jump.Position, Action=jump.Action, Label=jump.Label},"not a plain table")
    local path=game:GetService("PathfindingService"):CreatePath({AgentRadius=1,AgentHeight=3,AgentCanJump=false,WaypointSpacing=4})
    path:ComputeAsync(Vector3.new(-8,0,0),Vector3.new(8,0,0))
    assert(path.Status==Enum.PathStatus.Success)
    local points=path:GetWaypoints()
    assert(#points>=2)
    for i,w in ipairs(points) do
        assert(typeof(w)=="PathWaypoint" and typeof(w.Position)=="Vector3" and w.Action==Enum.PathWaypointAction.Walk and type(w.Label)=="string")
        assert(w==PathWaypoint.new(w.Position,w.Action,w.Label),"constructor and path waypoint shared value semantics "..i)
        assert(not pcall(function() w.Label="changed" end),"path waypoint immutable")
    end
    local saved=points[1]
    local savedPosition=saved.Position
    assert(math.abs(savedPosition.X+8)<.01)
    path:ComputeAsync(Vector3.new(-4,0,0),Vector3.new(4,0,0))
    assert(path.Status==Enum.PathStatus.Success and saved.Position==savedPosition)
    path:Destroy()
    assert(saved.Position==savedPosition and saved==PathWaypoint.new(savedPosition,saved.Action,saved.Label) and #path:GetWaypoints()==0)
    print("ROBLOX_PATH_WAYPOINT_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output:logs.Add).Run(lua.Id);
if (!logs.Contains("ROBLOX_PATH_WAYPOINT_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("ROBLOX_PATH_WAYPOINT_OK");
