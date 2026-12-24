using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();scene.Workspace.Gravity=0;
Run(scene,"""
    local function frameNear(a,b)
        return a and b and (a.Position-b.Position).Magnitude<.001 and (a.RightVector-b.RightVector).Magnitude<.001 and (a.UpVector-b.UpVector).Magnitude<.001
    end
    for _,kind in ipairs({"Weld","Motor6D"}) do
        for direction=1,2 do
            local model=Instance.new("Model",workspace); model.Name=kind..direction
            local a=Instance.new("Part",model); a.Name="Body0"; a.Anchored=direction==1; a.CanCollide=false; a.CFrame=CFrame.new(12,6,9)*CFrame.Angles(.2,.3,.4)
            local b=Instance.new("Part",model); b.Name="Body1"; b.Anchored=direction==2; b.CanCollide=false; b.CFrame=CFrame.new(-2,3,7)*CFrame.Angles(-.3,.5,-.4)
            local j=Instance.new(kind,a); j.Name="Joint"; j.Part1=b
            assert(typeof(j.C0)=="CFrame" and typeof(j.C1)=="CFrame","joint canonical CFrame")
            local c0=CFrame.new(1,2,-1)*CFrame.Angles(.1,.2,-.3)
            local c1=CFrame.new(-.5,1,.25)*CFrame.Angles(-.3,.1,.2)
            local changes=0; local aliases=0
            j:GetPropertyChangedSignal("C0"):Connect(function() changes=changes+1 end)
            j:GetPropertyChangedSignal("Part0OffsetPosition"):Connect(function() aliases=aliases+1 end)
            j.C0=c0; j.C0=c0; j.C1=c1
            assert(frameNear(j.C0,c0),"canonical C0 read "..tostring(j.C0.Position))
            assert(frameNear(j:GetProperty("C1"),c1),"canonical C1 read")
            assert(changes==1 and aliases==1,"canonical setter dedupe counts "..tostring(changes)..","..tostring(aliases))
            assert(j.Part0OffsetPosition==c0.Position and j.Part1OffsetPosition==c1.Position,"legacy positions")
            j:SetProperty("Part0OffsetPosition",Vector3.new(2,2,-1))
            assert(j.C0.Position==Vector3.new(2,2,-1) and changes==2 and aliases==2,"legacy alias setter")
            j.Part0OffsetPosition=Vector3.new(3,2,-1)
            assert(j.C0.Position==Vector3.new(3,2,-1),"pending direct alias")
            j.C0=c0
            assert(j.C0.Position==c0.Position and changes==3 and aliases==3,"canonical after pending alias")
            assert(not pcall(function() j.C0=Vector3.new() end) and not pcall(function() j.C1=CFrame.new(1000001,0,0) end),"typed rejects")
            if kind=="Motor6D" then
                local t=CFrame.new(.5,-.25,1)*CFrame.Angles(.4,-.13,.21)
                local ts=0; j:GetPropertyChangedSignal("Transform"):Connect(function() ts=ts+1 end)
                j.Transform=t; j.Transform=t
                assert(frameNear(j.Transform,t) and ts==1 and j.TransformPosition==t.Position,"typed transform")
                assert(not pcall(function() j.Transform={} end))
            else assert(j.Transform==nil,"Weld does not expose Motor6D transform") end
        end
    end
    local original=workspace.Motor6D1; local copy=original:Clone(); copy:SetProperty("Name","JointCopy"); copy:SetProperty("Parent",workspace)
    assert(copy.Body0.Joint.Part0==copy.Body0 and copy.Body0.Joint.Part1==copy.Body1 and frameNear(copy.Body0.Joint.C0,original.Body0.Joint.C0),"clone frames and endpoints")
    copy.Body0.Joint.C0=CFrame.new(11,0,0)
    assert(original.Body0.Joint.C0.Position.X==1,"clone independent original="..tostring(original.Body0.Joint.C0.Position.X).." copy="..tostring(copy.Body0.Joint.C0.Position.X).." same="..tostring(copy.Body0.Joint==original.Body0.Joint))
    copy:Destroy()
    print("LOCAL_JOINT_CFRAME_OK")
    ""","LOCAL_JOINT_CFRAME_OK");
new PhysicsSimulationService(scene,_=>{}).Step(.02f);
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local function near(a,b) return (a.Position-b.Position).Magnitude<.001 and (a.RightVector-b.RightVector).Magnitude<.001 and (a.UpVector-b.UpVector).Magnitude<.001 end
    for _,kind in ipairs({"Weld","Motor6D"}) do
        for direction=1,2 do
            local model=workspace[kind..direction]; local a,b=model.Body0,model.Body1; local j=a.Joint
            assert(j.Part0==a and j.Part1==b and j.C0.Position==Vector3.new(1,2,-1) and j.C1.Position==Vector3.new(-.5,1,.25),"reload authored joint")
            local transform=kind=="Motor6D" and j.Transform or CFrame.new()
            assert(near(a.CFrame*j.C0*transform,b.CFrame*j.C1),"physical mixed frame "..kind..direction)
        end
    end
    print("LOCAL_JOINT_CFRAME_RELOAD_PHYSICS_OK")
    ""","LOCAL_JOINT_CFRAME_RELOAD_PHYSICS_OK");
var joint=GameProjectStore.Flatten(restored).Single(n=>n.Name=="Motor6D1").Children.Single(n=>n.Name=="Body0").Children.Single(n=>n.Name=="Joint");
restored.Scripts.Clear();
var signalScript=new GameScript {Source="""
    local j=workspace.Motor6D1.Body0.Joint; local count=0; local transform=0
    j:GetPropertyChangedSignal("C0"):Connect(function() count=count+1 end)
    j:GetPropertyChangedSignal("Transform"):Connect(function() transform=transform+1 end)
    j.Part0OffsetPosition=Vector3.new(4,5,6)
    j.Part0OffsetRotation=Vector3.new(20,30,40)
    j.TransformPosition=Vector3.new(1,2,3)
    j.TransformRotation=Vector3.new(-20,30,-40)
    assert(j.C0.Position==Vector3.new(4,5,6) and j.Transform.Position==Vector3.new(1,2,3),"live raw aliases")
    task.wait()
    assert(count==1 and transform==1,"one canonical signal per sync")
    print("LOCAL_JOINT_CFRAME_ALIAS_SYNC_OK")
    """};
restored.Scripts.Add(signalScript);var signalLogs=new List<string>();var runtime=new LuaXRuntime(restored,output:signalLogs.Add);runtime.Run(signalScript.Id);runtime.Update(.05f);
if(!signalLogs.SequenceEqual(["LOCAL_JOINT_CFRAME_ALIAS_SYNC_OK",$"{signalScript.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,signalLogs));
Console.WriteLine("LOCAL_JOINT_CFRAME_ALIAS_SYNC_OK");
joint.Part0OffsetPosition=[7,8,9];joint.Part0OffsetRotation=[-23,19,27];runtime.SynchronizeExternalProperty(joint,"C0");
var external=new GameScript {Source="""
    local j=workspace.Motor6D1.Body0.Joint
    assert(j.C0.Position==Vector3.new(7,8,9) and j.Part0OffsetPosition==Vector3.new(7,8,9),"external frame synchronization")
    j.C0=CFrame.new(12,13,14)
    assert(j.C0.Position==Vector3.new(12,13,14),"external canonical still virtual")
    print("LOCAL_JOINT_CFRAME_EXTERNAL_OK")
    """};restored.Scripts.Add(external);signalLogs.Clear();runtime.Run(external.Id);
if(!signalLogs.SequenceEqual(["LOCAL_JOINT_CFRAME_EXTERNAL_OK",$"{external.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,signalLogs));
Console.WriteLine("LOCAL_JOINT_CFRAME_EXTERNAL_OK");
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();var script=new GameScript {Source=source};scene.Scripts.Add(script);
    var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
    if(!logs.SequenceEqual([sentinel,$"{script.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}
