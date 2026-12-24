using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var folder = new SceneNode { Type = "Folder", Name = "SpatialToleranceTargets" };
var near = new SceneNode { Type = "Part", Name = "Near", Position = [100, 30, 0], Size = [2,2,2], CanCollide = false, CanQuery = false };
var far = new SceneNode { Type = "Part", Name = "Far", Position = [100, 30, 8], Size = [2,2,2] };
var gap = new SceneNode { Type = "Part", Name = "Gap", Position = [102.03f, 30, 20], Size = [2,2,2] };
var farther = new SceneNode { Type = "Part", Name = "Farther", Position = [102.08f, 30, 20], Size = [2,2,2] };
var probe = new SceneNode { Type = "Part", Name = "Probe", Position = [100,30,20], Size = [2,2,2] };
folder.Children.AddRange([near,far,gap,farther]); scene.Workspace.Children.AddRange([folder,probe]);
var lua = new GameScript { Source = """
    local root=workspace.SpatialToleranceTargets; local near=root.Near; local far=root.Far
    local ray=RaycastParams.new(); ray.IncludeInstances={root}
    local function hit()
        local h=workspace:Raycast(Vector3.new(100,30,-10),Vector3.new(0,0,20),ray)
        return h and h.Instance
    end
    assert(ray.BruteForceAllSlow==false,'ray default')
    assert(hit()==far)
    ray.BruteForceAllSlow=true; assert(hit()==near,'ignore CanQuery and CanCollide')
    ray.RespectCanCollide=true; assert(hit()==near)
    ray.ExcludeInstances={near}; assert(hit()==far,'explicit filter still applies')
    ray.ExcludeInstances=nil
    local physics=game:GetService('PhysicsService')
    physics:RegisterCollisionGroup('NoRay'); physics:CollisionGroupSetCollidable('Default','NoRay',false)
    near.CollisionGroup='NoRay'; near.CanQuery=true; near.CanCollide=true
    ray.BruteForceAllSlow=false; assert(hit()==far,'collision group normally respected')
    ray.BruteForceAllSlow=true; assert(hit()==near,'collision group bypass')
    assert(workspace:Spherecast(Vector3.new(100,30,-10),.3,Vector3.new(0,0,20),ray).Instance==near)
    local overlap=OverlapParams.new(); overlap.IncludeInstances={near,far}
    assert(overlap.BruteForceAllSlow==false and overlap.Tolerance==0,'overlap defaults')
    local list=workspace:GetPartBoundsInBox(CFrame.new(100,30,3),Vector3.new(3,3,14),overlap)
    assert(#list==1 and list[1]==far)
    overlap.BruteForceAllSlow=true; assert(#workspace:GetPartBoundsInBox(CFrame.new(100,30,3),Vector3.new(3,3,14),overlap)==2)
    overlap.ExcludeInstances={near}; assert(#workspace:GetPartBoundsInBox(CFrame.new(100,30,3),Vector3.new(3,3,14),overlap)==1)
    overlap.BruteForceAllSlow=false; overlap.ExcludeInstances=nil; overlap.IncludeInstances={root.Gap,root.Farther}
    local function check(query,expected)
       local values=query(); if expected then assert(#values==1 and values[1]==expected) else assert(#values==0) end
    end
    local function box() return workspace:GetPartBoundsInBox(CFrame.new(100,30,20),Vector3.new(2,2,2),overlap) end
    local function radius() return workspace:GetPartBoundsInRadius(Vector3.new(100,30,20),1,overlap) end
    local function part() return workspace:GetPartsInPart(workspace.Probe,overlap) end
    check(box); check(radius); check(part)
    overlap.Tolerance=.02; check(box); check(radius); check(part)
    overlap.Tolerance=.04; check(box,root.Gap); check(radius,root.Gap); check(part,root.Gap)
    assert(workspace.Probe.Size==Vector3.new(2,2,2),'query part unchanged')
    overlap.Tolerance=1; assert(math.abs(overlap.Tolerance-.05)<.000001); check(box,root.Gap)
    overlap.Tolerance=-1; assert(overlap.Tolerance==0); check(box)
    assert(not pcall(function() overlap.Tolerance=math.huge end) and not pcall(function() overlap.Tolerance='bad' end))
    print('LOCAL_SPATIAL_TOLERANCE_BRUTEFORCE_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LOCAL_SPATIAL_TOLERANCE_BRUTEFORCE_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LOCAL_SPATIAL_TOLERANCE_BRUTEFORCE_OK");
