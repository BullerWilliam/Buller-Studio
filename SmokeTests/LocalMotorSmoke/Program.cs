using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();scene.Workspace.Gravity=0;
Run(scene,"""
    for _,kind in ipairs({"Motor","Motor6D"}) do
        for direction=1,2 do
            local model=Instance.new("Model",workspace); model.Name=kind..direction
            local a=Instance.new("Part",model); a.Name="Body0"; a.Anchored=direction==1; a.CanCollide=false; a.CFrame=CFrame.new(12,6,9)*CFrame.Angles(.2,.3,.4)
            local b=Instance.new("Part",model); b.Name="Body1"; b.Anchored=direction==2; b.CanCollide=false; b.CFrame=CFrame.new(-2,3,7)*CFrame.Angles(-.3,.5,-.4)
            local j=Instance.new(kind,a); assert(j,"Motor creation"); j.Name="Joint"; j.Part1=b
            assert(j:IsA("JointInstance") and j:IsA("Motor"))
            j.C0=CFrame.new(1,2,-1)*CFrame.Angles(.1,.2,-.3)
            j.C1=CFrame.new(-.5,1,.25)*CFrame.Angles(-.3,.1,.2)
            assert(j.CurrentAngle==0 and j.DesiredAngle==0 and j.MaxVelocity==0)
            local changes=0; j:GetPropertyChangedSignal("DesiredAngle"):Connect(function() changes=changes+1 end)
            j:SetDesiredAngle(.6); j.DesiredAngle=.6
            assert(changes==1 and math.abs(j.DesiredAngle-.6)<.00001)
            j.MaxVelocity=.1
            assert(not pcall(function() j.MaxVelocity="1" end) and not pcall(function() j.DesiredAngle=0/0 end))
            if kind=="Motor6D" then j.Transform=CFrame.new(.5,-.25,1)*CFrame.Angles(.1,.2,.3) end
        end
    end
    local original=workspace.Motor1; local copy=original:Clone(); copy:SetProperty("Name","Copy"); copy:SetProperty("Parent",workspace)
    assert(copy.Body0.Joint.Part0==copy.Body0 and copy.Body0.Joint.Part1==copy.Body1)
    assert(math.abs(copy.Body0.Joint.DesiredAngle-.6)<.0001)
    copy.Body0.Joint.DesiredAngle=1; assert(math.abs(original.Body0.Joint.DesiredAngle-.6)<.0001)
    copy:Destroy()
    print("LOCAL_MOTOR_AUTHORING_OK")
    ""","LOCAL_MOTOR_AUTHORING_OK");
var physics=new PhysicsSimulationService(scene,_=>{});
physics.Step(1f/60f); Check(scene,.1f,"LOCAL_MOTOR_STEP_OK");
physics.Step(2f/60f); Check(scene,.3f,"LOCAL_MOTOR_STEP2_OK");
physics.Step(.15f); Check(scene,.6f,"LOCAL_MOTOR_TARGET_OK");
Run(scene,"""
    for _,kind in ipairs({"Motor","Motor6D"}) do
        for direction=1,2 do
            local j=workspace[kind..direction].Body0.Joint
            j:SetDesiredAngle(-.2); j.Enabled=false
        end
    end
    print("LOCAL_MOTOR_DISABLE_OK")
    ""","LOCAL_MOTOR_DISABLE_OK");
physics.Step(.1f); Check(scene,.6f,"LOCAL_MOTOR_PAUSE_OK");
Run(scene,"""
    for _,kind in ipairs({"Motor","Motor6D"}) do
        for direction=1,2 do
            local j=workspace[kind..direction].Body0.Joint
            j.Enabled=true; j.MaxVelocity=0
        end
    end
    print("LOCAL_MOTOR_ZERO_OK")
    ""","LOCAL_MOTOR_ZERO_OK");
physics.Step(.1f); Check(scene,.6f,"LOCAL_MOTOR_ZERO_STEP_OK");
Run(scene,"""
    for _,kind in ipairs({"Motor","Motor6D"}) do
        for direction=1,2 do
            local j=workspace[kind..direction].Body0.Joint
            j.CurrentAngle=.2; j.MaxVelocity=.1
        end
    end
    print("LOCAL_MOTOR_DIRECT_ANGLE_OK")
    ""","LOCAL_MOTOR_DIRECT_ANGLE_OK");
physics.Step(2f/60f); Check(scene,0f,"LOCAL_MOTOR_REVERSE_OK");
physics.Step(.1f); Check(scene,-.2f,"LOCAL_MOTOR_REVERSE_TARGET_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
Run(restored,"""
    for _,kind in ipairs({"Motor","Motor6D"}) do
        for direction=1,2 do
            local j=workspace[kind..direction].Body0.Joint
            assert(j.CurrentAngle==0 and math.abs(j.DesiredAngle+.2)<.0001 and math.abs(j.MaxVelocity-.1)<.0001)
        end
    end
    print("LOCAL_MOTOR_RELOAD_OK")
    ""","LOCAL_MOTOR_RELOAD_OK");
new PhysicsSimulationService(restored,_=>{}).Step(1f/60f);Check(restored,-.1f,"LOCAL_MOTOR_RELOAD_MOTION_OK");
Run(restored,"""
    local a,b=workspace.Motor1.Body0,workspace.Motor1.Body1
    local j=a.Joint
    local connected=a:GetConnectedParts()
    assert(#connected==1 and connected[1]==b,"motor assembly connectivity")
    b:Destroy()
    assert(j.Part1==nil and #a:GetConnectedParts()==0,"endpoint cleanup")
    local second=workspace.Motor2.Body0
    second:BreakJoints()
    assert(second:FindFirstChild("Joint")==nil,"motor joins break")
    print("LOCAL_MOTOR_LIFECYCLE_OK")
    ""","LOCAL_MOTOR_LIFECYCLE_OK");
static void Check(GameProject scene,float expected,string marker)
{
    Run(scene,$$"""
        local function near(a,b) return (a.Position-b.Position).Magnitude<.001 and (a.RightVector-b.RightVector).Magnitude<.001 and (a.UpVector-b.UpVector).Magnitude<.001 end
        for _,kind in ipairs({"Motor","Motor6D"}) do
            for direction=1,2 do
                local model=workspace[kind..direction]; local a,b=model.Body0,model.Body1; local j=a.Joint
                assert(math.abs(j.CurrentAngle-({{expected.ToString(System.Globalization.CultureInfo.InvariantCulture)}}))<.0001,"angle "..kind..direction.." "..j.CurrentAngle)
                local t=kind=="Motor6D" and j.Transform or CFrame.new()
                assert(near(a.CFrame*j.C0*CFrame.Angles(0,0,j.CurrentAngle)*t,b.CFrame*j.C1),"physical frame "..kind..direction)
            end
        end
        print("{{marker}}")
        """,marker);
}
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();var script=new GameScript {Source=source};scene.Scripts.Add(script);
    var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
    if(!logs.SequenceEqual([sentinel,$"{script.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}
