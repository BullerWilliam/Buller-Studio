using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var row = new SceneNode { Type = "Folder", Name = "OverlapTargets" };
var east = new SceneNode { Type = "Part", Name = "East", Position = [13,0,10], Size = [1,1,1] };
var north = new SceneNode { Type = "Part", Name = "North", Position = [10,0,13], Size = [1,1,1] };
var noQuery = new SceneNode { Type = "Part", Name = "NoQuery", Position = [10,0,10], Size = [1,1,1], CanQuery = false, CanCollide = true };
var probe = new SceneNode { Type = "Part", Name = "Probe", Position = [13,0,10], Size = [2,2,2], CanCollide = false, CanQuery = false };
row.Children.AddRange([east,north,noQuery]);
scene.Workspace.Children.AddRange([row,probe]);
var diagonal = new SceneNode { Type = "Folder", Name = "DiagonalTargets" };
diagonal.Children.AddRange([new SceneNode { Type = "Part", Name = "Aligned", Position = [22.1f,5,17.9f], Size = [.5f,.5f,.5f] }, new SceneNode { Type = "Part", Name = "Mirror", Position = [22.1f,5,22.1f], Size = [.5f,.5f,.5f] }]);
scene.Workspace.Children.Add(diagonal);
var script = new GameScript { Source = """
    local row = workspace.OverlapTargets
    local params = OverlapParams.new()
    params.FilterType = Enum.RaycastFilterType.Include
    params.FilterDescendantsInstances = {row}
    local function exactly(query,expected)
        assert(#query==1 and query[1]==expected)
    end
    exactly(workspace:GetPartBoundsInBox(Vector3.new(10,0,10),Vector3.new(8,2,2),params),row.East)
    exactly(workspace:GetPartBoundsInBox(CFrame.new(10,0,10),Vector3.new(8,2,2),params),row.East)
    exactly(workspace:GetPartBoundsInBox(CFrame.new(10,0,10)*CFrame.Angles(0,math.pi/2,0),Vector3.new(8,2,2),params),row.North)
    exactly(workspace:GetPartBoundsInRadius(Vector3.new(13,0,10),1,params),row.East)
    exactly(workspace:GetPartsInPart(workspace.Probe,params),row.East)
    params.RespectCanCollide = true
    local hits=workspace:GetPartBoundsInBox(CFrame.new(10,0,10),Vector3.new(8,2,2),params)
    assert(#hits==2)
    params.MaxParts=1
    assert(#workspace:GetPartBoundsInBox(CFrame.new(10,0,10),Vector3.new(8,2,8),params)==1)
    params.MaxParts=0
    params.FilterType=Enum.RaycastFilterType.Exclude
    assert(#workspace:GetPartBoundsInBox(CFrame.new(10,0,10),Vector3.new(8,2,8),params)==0)
    assert(#workspace:GetPartBoundsInBox(CFrame.new(10,0,10),Vector3.new(-1,2,2))==0)
    assert(#workspace:GetPartBoundsInBox(CFrame.new(10,0,10),Vector3.new(8,2,2),{})==0)
    assert(#workspace:GetPartBoundsInBox(CFrame.new(10,0,10,2,0,0,0,1,0,0,0,1),Vector3.new(8,2,2))==0)
    params.FilterType=Enum.RaycastFilterType.Include
    params.FilterDescendantsInstances={workspace.DiagonalTargets}
    exactly(workspace:GetPartBoundsInBox(CFrame.new(20,5,20)*CFrame.Angles(0,math.pi/4,0),Vector3.new(8,2,1.5),params),workspace.DiagonalTargets.Aligned)
    print("OVERLAP_QUERY_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
if (!logs.SequenceEqual(["OVERLAP_QUERY_OK", $"{script.Name} finished."]))
    throw new Exception(string.Join(" | ",logs));
Console.WriteLine("World overlap CFrame, radius, part and filters passed.");
