using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local function near(a,b)
        assert(typeof(a)=="CFrame" and typeof(b)=="CFrame","expected typed CFrame")
        assert((a.Position-b.Position).Magnitude<.00001,"position")
        assert((a.RightVector-b.RightVector).Magnitude<.00001,"right")
        assert((a.UpVector-b.UpVector).Magnitude<.00001,"up")
        assert((a.LookVector-b.LookVector).Magnitude<.00001,"look")
    end
    local sequence=Instance.new("KeyframeSequence")
    local frame=Instance.new("Keyframe",sequence)
    frame.Time=1
    local pose=Instance.new("Pose",frame)
    pose.Name="TestPose"
    assert(typeof(pose.CFrame)=="CFrame","missing Pose.CFrame")
    local count=0
    pose:GetPropertyChangedSignal("CFrame"):Connect(function() count=count+1 end)
    local target=CFrame.new(2,-3,4)*CFrame.Angles(.7,-.5,1.1)
    pose.CFrame=target
    near(pose.CFrame,target)
    near(pose:GetProperty("CFrame"),target)
    assert(pose.Position==Vector3.new(2,-3,4))
    pose.CFrame=pose.CFrame
    task.wait()
    assert(count==1,"one CFrame change")
    pose:SetProperty("CFrame",CFrame.new(7,8,9)*CFrame.Angles(0,math.pi*.5,0))
    near(pose.CFrame,CFrame.new(7,8,9)*CFrame.Angles(0,math.pi*.5,0))
    local current=pose.CFrame
    assert(not pcall(function() pose.CFrame={} end))
    near(pose.CFrame,current)
    pose.Position=Vector3.new(3,4,5)
    near(pose.CFrame,CFrame.new(3,4,5)*CFrame.Angles(0,math.pi*.5,0))
    pose.Rotation=Vector3.new(0,0,0)
    near(pose.CFrame,CFrame.new(3,4,5))
    task.wait()
    assert(count==4,"CFrame signal totals")
    local child=Instance.new("Pose",pose)
    child.Name="CFrame"
    near(pose.CFrame,CFrame.new(3,4,5))
    assert(pose:FindFirstChild("CFrame")==child)
    local clone=pose:Clone()
    near(clone.CFrame,CFrame.new(3,4,5))
    clone.CFrame=CFrame.identity
    near(pose.CFrame,CFrame.new(3,4,5))
    pose.CFrame=CFrame.new(3,4,5)*CFrame.Angles(0,.35,0)
    local provider=game:GetService("AnimationClipProvider")
    local id=provider:RegisterAnimationClip(sequence)
    local imported=provider:GetAnimationClipAsync(id)
    near(imported:GetKeyframes()[1]:GetPoses()[1].CFrame,pose.CFrame)
    local model=Instance.new("Model",workspace)
    local animator=Instance.new("Animator",Instance.new("AnimationController",model))
    local joint=Instance.new("Motor6D",model)
    joint.Name="TestPose"
    joint:SetProperty("Part0OffsetPosition",Vector3.new(1,2,3))
    joint:SetProperty("Part1OffsetPosition",Vector3.new(4,5,6))
    local animation=Instance.new("Animation",workspace)
    animation.AnimationId=id
    local track=animator:LoadAnimation(animation)
    track:Play(0)
    task.wait(.25)
    assert((joint.TransformPosition-Vector3.new(3,4,5)).Magnitude<.00001,"local animated motor offset")
    assert(math.abs(joint.TransformRotation.Y-math.deg(.35))<.001,"local animated motor rotation")
    assert(joint.Part0OffsetPosition==Vector3.new(1,2,3) and joint.Part1OffsetPosition==Vector3.new(4,5,6),"joint offsets unchanged")
    track:Stop()
    pose:Destroy()
    assert(not pcall(function() pose.CFrame=CFrame.identity end))
    print("POSE_CFRAME_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
for(var i=0;i<20;i++) runtime.Update(.05f);
if (!logs.SequenceEqual(["POSE_CFRAME_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("POSE_CFRAME_OK");
