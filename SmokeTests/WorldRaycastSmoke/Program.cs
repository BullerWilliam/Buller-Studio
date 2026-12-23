using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var rayProject = new GameProject();
var rayGroup = new SceneNode { Type = "Model", Name = "RayGroup" };
var nearRayPart = new SceneNode { Type = "Part", Name = "NearRayPart", Position = [0, 0, 0], Size = [10, 1, 1], Rotation = [0, 45, 0], CanCollide = false };
var farRayPart = new SceneNode { Type = "Part", Name = "FarRayPart", Position = [0, 0, 7], Size = [10, 1, 1] };
rayGroup.Children.Add(nearRayPart);
rayProject.Workspace.Children.Add(rayGroup);
rayProject.Workspace.Children.Add(farRayPart);
var rayOutput = new List<string>();
var rayRuntime = new LuaXRuntime(rayProject, output: rayOutput.Add);
var rayScript = new GameScript { Source = """
    local hit = workspace:Raycast(Vector3.new(3, 0, -5), Vector3.new(0, 0, 20))
    assert(hit and hit.Instance == workspace.RayGroup.NearRayPart and typeof(hit) == 'RaycastResult')
    assert(hit.Distance > 0 and hit.Distance < 10 and hit.Normal.Magnitude > 0.99)
    assert(workspace:Raycast(Vector3.new(3, 0, 0), Vector3.new(1, 0, 2)) == nil)
    local params = RaycastParams.new()
    assert(typeof(params) == 'RaycastParams')
    params.FilterDescendantsInstances = {workspace.RayGroup}
    local other = workspace:Raycast(Vector3.new(3, 0, -5), Vector3.new(0, 0, 20), params)
    assert(other and other.Instance == workspace.FarRayPart)
    params.FilterType = Enum.RaycastFilterType.Include
    assert(workspace:Raycast(Vector3.new(3, 0, -5), Vector3.new(0, 0, 20), params).Instance == workspace.RayGroup.NearRayPart)
    workspace.RayGroup.NearRayPart.CanQuery = false
    assert(workspace.RayGroup.NearRayPart.CanQuery == false)
    assert(workspace:Raycast(Vector3.new(3, 0, -5), Vector3.new(0, 0, 20)).Instance == workspace.FarRayPart)
    assert(workspace:Raycast(Vector3.new(0, 0, 0), Vector3.zero) == nil)
    print('raycast-ok')
    """ };
rayProject.Scripts.Add(rayScript);
rayRuntime.Run(rayScript.Id);
if (!rayOutput.Contains("raycast-ok") || rayOutput.Any(line => line.Contains("error", StringComparison.OrdinalIgnoreCase)))
    throw new Exception("Workspace Raycast failed: " + string.Join(" | ", rayOutput));
var rayJson = JsonSerializer.Serialize(rayProject, GameProjectStore.JsonOptions);
var restoredRayProject = JsonSerializer.Deserialize<GameProject>(rayJson, GameProjectStore.JsonOptions)
    ?? throw new Exception("Raycast project did not deserialize.");
GameProjectStore.EnsureProject(restoredRayProject);
if (restoredRayProject.Workspace.Children.Single(node => node.Name == "RayGroup").Children.Single().CanQuery)
    throw new Exception("CanQuery did not persist.");

Console.WriteLine("World raycast filtering and persistence passed.");
