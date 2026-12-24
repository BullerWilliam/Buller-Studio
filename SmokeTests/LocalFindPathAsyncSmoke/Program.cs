using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Workspace.Children.Add(new SceneNode { Type = "Part", Name = "RouteFloor", Position = [0,-.5f,0], Size = [40,1,40], Anchored = true });
var script = new GameScript { Source = """
    local service = game:GetService("PathfindingService")
    assert(type(service.FindPathAsync)=="function","FindPathAsync missing")
    local start, finish = Vector3.new(-8,0,0), Vector3.new(8,0,0)
    local path = service:FindPathAsync(start,finish)
    assert(typeof(path)=="Path" and path:IsA("Path") and path.Status=="Success")
    local points=path:GetWaypoints()
    assert(#points>=2 and typeof(points[1])=="PathWaypoint")
    assert(math.abs(points[1].Position.X+8)<.01 and math.abs(points[#points].Position.X-8)<.01)
    assert(path:CheckOcclusionAsync(1)==-1)
    local manual=service:CreatePath()
    manual:ComputeAsync(start,finish)
    local expected=manual:GetWaypoints()
    assert(manual~=path and #points==#expected)
    for i=1,#points do
        assert(points[i].Position==expected[i].Position and points[i].Action==expected[i].Action and points[i].Label==expected[i].Label)
    end
    local second=service.FindPathAsync(finish,start)
    assert(second~=path and second.Status=="Success")
    assert(math.abs(second:GetWaypoints()[1].Position.X-8)<.01)
    assert(not pcall(function() service:FindPathAsync({},finish) end))
    assert(not pcall(function() service:FindPathAsync(start) end))
    assert(not pcall(function() service:FindPathAsync(start,Vector3.new(math.huge,0,0)) end))
    assert(not pcall(function() service:FindPathAsync(start,finish,7) end))
    local c=path.Blocked:Connect(function() error("unexpected block") end)
    assert(c.Connected)
    path:Destroy()
    assert(not c.Connected and path.Status=="NoPath" and #path:GetWaypoints()==0)
    assert(second.Status=="Success" and #second:GetWaypoints()>=2)
    workspace.RouteFloor:Destroy()
    local absent=service:FindPathAsync(start,finish)
    assert(typeof(absent)=="Path" and absent.Status=="NoPath" and #absent:GetWaypoints()==0)
    second:Destroy(); manual:Destroy(); absent:Destroy()
    print("LOCAL_FIND_PATH_ASYNC_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
if (!logs.SequenceEqual(["LOCAL_FIND_PATH_ASYNC_OK", $"{script.Name} finished."])) throw new Exception(string.Join(" | ", logs));
Console.WriteLine("LOCAL_FIND_PATH_ASYNC_OK");
