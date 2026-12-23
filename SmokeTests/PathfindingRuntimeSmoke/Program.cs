using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var floor = new SceneNode { Type = "Part", Name = "RouteFloor", Position = [0,-.5f,0], Size = [40,1,40], Anchored = true };
scene.Workspace.Children.Add(floor);
var script = new GameScript { Source = """
    local service = game:GetService("PathfindingService")
    assert(service==game.PathfindingService)
    local path = service:CreatePath({AgentRadius=1,AgentHeight=3,AgentCanJump=false,WaypointSpacing=4})
    assert(typeof(path)=="Path" and path.Status=="NoPath" and #path:GetWaypoints()==0)
    path:ComputeAsync(Vector3.new(-8,0,0),Vector3.new(8,0,0))
    assert(path.Status=="Success")
    local points=path:GetWaypoints()
    assert(#points>=2 and typeof(points[1])=="PathWaypoint")
    assert(math.abs(points[1].Position.X+8)<.01 and math.abs(points[#points].Position.X-8)<.01)
    assert(path:CheckOcclusionAsync(1)==-1)
    assert(not pcall(function() path:ComputeAsync({},Vector3.zero) end))
    local hits=0
    local connection=path.Blocked:Connect(function(index) hits=hits+1 end)
    assert(connection.Connected)
    path:Destroy()
    assert(path.Status=="NoPath" and #path:GetWaypoints()==0 and not connection.Connected and hits==0)
    workspace.RouteFloor:Destroy()
    local noPath=service:CreatePath()
    noPath:ComputeAsync(Vector3.new(-8,0,0),Vector3.new(8,0,0))
    assert(noPath.Status=="NoPath" and #noPath:GetWaypoints()==0)
    print("PATH_RUNTIME_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
if (!logs.SequenceEqual(["PATH_RUNTIME_OK", $"{script.Name} finished."])) throw new Exception(string.Join(" | ",logs));
Console.WriteLine("Path creation, flat route, no path and cleanup passed.");
