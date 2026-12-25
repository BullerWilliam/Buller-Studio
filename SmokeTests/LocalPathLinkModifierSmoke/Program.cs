using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var left = new SceneNode { Type = "Part", Name = "Left", Position = [-15,-.5f,0], Size = [10,1,100], Anchored = true };
var right = new SceneNode { Type = "Part", Name = "Right", Position = [15,-.5f,0], Size = [10,1,100], Anchored = true };
var start = new SceneNode { Type = "Attachment", Name = "Start" };
var end = new SceneNode { Type = "Attachment", Name = "End" };
left.Children.Add(start);
right.Children.Add(end);
var nav = new SceneNode { Type = "NavigationLink", Name = "Nav", NavigationLink = new NavigationLinkData { Bidirectional = true, Label = "Bridge", StartAttachment = start.Id, EndAttachment = end.Id } };
project.Workspace.Children.AddRange([left,right,nav]);
GameProjectStore.EnsureProject(project);
var script = new GameScript { Source = """
    local service = game:GetService("PathfindingService")
    local a,b=Vector3.new(-15,0,0),Vector3.new(15,0,0)
    local nav=workspace.Nav
    local path=service:CreatePath({AgentRadius=1,AgentHeight=3,AgentCanJump=false,WaypointSpacing=5})
    path:ComputeAsync(a,b)
    assert(path.Status=="Success","navigation link route")
    assert(path:CheckOcclusionAsync(1)==-1,"valid NavigationLink reported blocked")
    local index
    for i,w in ipairs(path:GetWaypoints()) do if w.Label=="Bridge" then index=i end end
    assert(index and index>1,"link waypoint")
    nav.StartAttachment=nil
    assert(path:CheckOcclusionAsync(1)==index,"cleared endpoint not blocked")
    nav.StartAttachment=workspace.Left.Start
    assert(path:CheckOcclusionAsync(1)==-1,"restored endpoint still blocked")
    nav:Destroy()
    assert(path:CheckOcclusionAsync(1)==index,"destroyed link not blocked")

    local l=Instance.new("PathfindingLink",workspace)
    l:SetProperty("Attachment0",workspace.Left.Start)
    l:SetProperty("Attachment1",workspace.Right.End)
    l:SetProperty("Label","LegacyBridge")
    l:SetProperty("IsBidirectional",false)
    path:ComputeAsync(a,b)
    assert(path.Status=="Success" and path:CheckOcclusionAsync(1)==-1,"legacy link valid route")
    local linkIndex
    for i,w in ipairs(path:GetWaypoints()) do if w.Label=="LegacyBridge" then linkIndex=i end end
    assert(linkIndex,"legacy label")
    local reverse=service:CreatePath({AgentRadius=1,AgentHeight=3,AgentCanJump=false,WaypointSpacing=5})
    reverse:ComputeAsync(b,a)
    assert(reverse.Status=="NoPath","one way link")
    l:SetProperty("IsBidirectional",true)
    reverse:ComputeAsync(b,a)
    assert(reverse.Status=="Success","legacy reverse route")
    l:SetProperty("Attachment0",nil)
    assert(path:CheckOcclusionAsync(1)==linkIndex,"legacy cleared endpoint not blocked")
    l:Destroy()

    local floor=Instance.new("Part",workspace)
    floor.Name="RouteFloor"
    floor:SetProperty("Position",Vector3.new(0,-.5,150))
    floor:SetProperty("Size",Vector3.new(40,1,40))
    floor:SetProperty("Anchored",true)
    local wall=Instance.new("Part",workspace)
    wall:SetProperty("Position",Vector3.new(0,5,150))
    wall:SetProperty("Size",Vector3.new(4,10,40))
    wall:SetProperty("Anchored",true)
    local p=service:CreatePath({AgentRadius=1,AgentHeight=3,AgentCanJump=false,WaypointSpacing=4})
    local s,f=Vector3.new(-8,0,150),Vector3.new(8,0,150)
    p:ComputeAsync(s,f)
    assert(p.Status=="NoPath","wall blocks route")
    local m=Instance.new("PathfindingModifier",wall)
    m:SetProperty("PassThrough",true)
    assert(m.PassThrough,"modifier property")
    p:ComputeAsync(s,f)
    assert(p.Status=="Success" and p:CheckOcclusionAsync(1)==-1,"modifier pass through opens route")
    m:SetProperty("PassThrough",false)
    assert(p:CheckOcclusionAsync(1)>0,"modifier blocking restored")
    p:ComputeAsync(s,f)
    assert(p.Status=="NoPath","removed pass through")
    local bridge=Instance.new("PathfindingLink",workspace)
    bridge:SetProperty("Attachment0",workspace.Left.Start)
    bridge:SetProperty("Attachment1",workspace.Right.End)
    bridge:SetProperty("Label","SignalBridge")
    local expensive=service:CreatePath({AgentRadius=1,AgentHeight=3,AgentCanJump=false,WaypointSpacing=5,Costs={SignalBridge=1000000}})
    expensive:ComputeAsync(a,b)
    assert(expensive.Status=="NoPath","prohibited link cost")
    local signalPath=service:CreatePath({AgentRadius=1,AgentHeight=3,AgentCanJump=false,WaypointSpacing=5})
    signalPath:ComputeAsync(a,b)
    assert(signalPath.Status=="Success")
    local signalIndex
    for i,w in ipairs(signalPath:GetWaypoints()) do if w.Label=="SignalBridge" then signalIndex=i end end
    assert(signalIndex)
    signalPath.Blocked:Connect(function(i) assert(i==signalIndex); print("LINK_BLOCKED") end)
    signalPath.Unblocked:Connect(function(i) assert(i==signalIndex); print("LINK_UNBLOCKED") end)
    task.delay(.35,function() bridge:SetProperty("Attachment0",nil) end)
    task.delay(.85,function() bridge:SetProperty("Attachment0",workspace.Left.Start); assert(signalPath:CheckOcclusionAsync(1)==-1,"delayed link restored"); print("LINK_RESTORED") end)
    print("LOCAL_PATH_LINK_MODIFIER_OK")
    """ };
project.Scripts.Add(script);
var logs=new List<string>();
var runtime = new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for (var i=0;i<32;i++) runtime.Update(.1f);
if (!logs.Contains("LOCAL_PATH_LINK_MODIFIER_OK") || logs.Count(x=>x=="LINK_BLOCKED")!=1 || logs.Count(x=>x=="LINK_UNBLOCKED")!=1 || logs.IndexOf("LINK_BLOCKED")>=logs.IndexOf("LINK_UNBLOCKED")) throw new Exception(string.Join("\n",logs));
Console.WriteLine("LOCAL_PATH_LINK_MODIFIER_OK");
