using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var folder = new SceneNode { Type = "Folder", Name = "FilterTargets" };
var near = new SceneNode { Type = "Part", Name = "Near", Position = [100, 30, 0], Size = [2,2,2] };
var far = new SceneNode { Type = "Part", Name = "Far", Position = [100, 30, 8], Size = [2,2,2] };
var outside = new SceneNode { Type = "Part", Name = "Outside", Position = [100, 30, -3], Size = [1,1,1] };
folder.Children.AddRange([near, far]); scene.Workspace.Children.AddRange([folder,outside]);
var lua = new GameScript { Source = """
    local root=workspace.FilterTargets; local near=root.Near; local far=root.Far; local outside=workspace.Outside
    local params=RaycastParams.new()
    local function hit(p)
        local h=workspace:Raycast(Vector3.new(100,30,-10),Vector3.new(0,0,30),p)
        return h and h.Instance
    end
    assert(hit(params)==outside and params.IncludeInstances==nil and params.ExcludeInstances==nil)
    params.IncludeInstances={root}; assert(hit(params)==near,'modern include')
    params.ExcludeInstances={near}; assert(hit(params)==far,'exclude beats include')
    params.ExcludeInstances={root}; assert(hit(params)==nil)
    params.ExcludeInstances=nil; assert(hit(params)==near)
    params.IncludeInstances={}; assert(hit(params)==nil,'empty excludes everything')
    params.IncludeInstances=nil; assert(hit(params)==outside)
    params.ExcludeInstances={outside}; assert(hit(params)==near)
    local filter={root}; params.IncludeInstances=filter; filter[1]=outside
    local returned=params.IncludeInstances; returned[1]=outside
    assert(hit(params)==near and params.IncludeInstances[1]==root,'copy in and out')
    assert(not pcall(function() params.IncludeInstances={root,[3]=near} end))
    assert(not pcall(function() params.ExcludeInstances={outside,42} end))
    assert(hit(params)==near)
    params.IncludeInstances=nil; params.ExcludeInstances=nil
    assert(type(params.AddToFilter)=='function')
    params:AddToFilter(outside); params:AddToFilter({near})
    assert(#params.FilterDescendantsInstances==2 and hit(params)==far)
    local old=params.FilterDescendantsInstances; old[1]=far
    assert(hit(params)==far)
    assert(not pcall(params.AddToFilter,params,{far,42}) and #params.FilterDescendantsInstances==2)
    params.FilterType=Enum.RaycastFilterType.Include; assert(hit(params)==outside)
    params.FilterDescendantsInstances={}; assert(hit(params)==nil)
    local overlap=OverlapParams.new(); overlap.IncludeInstances={root}; overlap.ExcludeInstances={near}
    local function overlaps()
        return workspace:GetPartBoundsInBox(CFrame.new(100,30,2),Vector3.new(4,4,30),overlap)
    end
    local list=overlaps(); assert(#list==1 and list[1]==far,'overlap mixed')
    overlap.IncludeInstances={}; assert(#overlaps()==0)
    overlap.IncludeInstances=nil; overlap.ExcludeInstances=nil
    overlap:AddToFilter({near,outside}); list=overlaps(); assert(#list==1 and list[1]==far)
    overlap.FilterType=Enum.RaycastFilterType.Include; assert(#overlaps()==2)
    overlap.IncludeInstances={root}; overlap.ExcludeInstances={near}; assert(#overlaps()==1 and overlaps()[1]==far)
    params.IncludeInstances={root}; params.ExcludeInstances={near}
    local sphere=workspace:Spherecast(Vector3.new(100,30,-10),.25,Vector3.new(0,0,30),params)
    assert(sphere and sphere.Instance==far)
    near.Parent=workspace; params.ExcludeInstances=nil; assert(hit(params)==far,'live descendants')
    far:Destroy(); assert(hit(params)==nil)
    print('LOCAL_SPATIAL_MIXED_FILTERS_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LOCAL_SPATIAL_MIXED_FILTERS_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LOCAL_SPATIAL_MIXED_FILTERS_OK");
