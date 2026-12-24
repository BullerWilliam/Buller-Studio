using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene, """
    local rig=Instance.new("Model",workspace); rig.Name="Rig"
    local a=Instance.new("Part",rig); a.Name="Base"; a.Anchored=true
    local b=Instance.new("Part",rig); b.Name="Limb"; b.Anchored=true
    local at0=Instance.new("Attachment",a); at0.CFrame=CFrame.new(1,2,3)
    local at1=Instance.new("Attachment",b); at1.CFrame=CFrame.new(4,5,6)
    local c=Instance.new("AnimationConstraint",rig)
    assert(c,"create AnimationConstraint"); c.Name="Joint"
    assert(c:IsA("Constraint") and not c:IsA("Motor6D") and c.IsKinematic and c.Transform.Position==Vector3.zero,"joint type and defaults")
    local activeChanges=0
    c:GetPropertyChangedSignal("Active"):Connect(function() activeChanges=activeChanges+1 end)
    assert(not c.Active,"unconnected readiness")
    c.Attachment0=at0; c.Attachment1=at1
    assert(c.Active and activeChanges==1,"structural readiness")
    assert(c.Attachment0==at0 and c.Attachment1==at1 and c.Part0==a and c.Part1==b,"reference aliases")
    assert(c.C0.Position==Vector3.new(1,2,3) and c.C1.Position==Vector3.new(4,5,6),"frame aliases")
    assert(at0:GetConstraints()[1]==c and at1:GetConstraints()[1]==c,"attachment queries")
    at0.CFrame=CFrame.new(7,8,9)
    assert(c.C0.Position.X==7,"live attachment alias")
    local changes=0
    c:GetPropertyChangedSignal("Transform"):Connect(function() changes=changes+1 end)
    c.Transform=CFrame.new(2,0,0)*CFrame.Angles(.25,.5,.75)
    c.Transform=CFrame.new(2,0,0)*CFrame.Angles(.25,.5,.75)
    assert(changes==1 and c.Transform.Position.X==2,"transform signal")
    c.IsKinematic=false; c.AngularDamping=.25; c.AngularStrength=2.5
    c.LinearDamping=.75; c.LinearStrength=3.5; c.MaxForce=400; c.MaxTorque=500
    c.Color=BrickColor.new("Bright red"); c.Visible=true; c.Enabled=false
    assert(not c.IsKinematic and c.AngularDamping==.25 and c.AngularStrength==2.5 and c.LinearDamping==.75 and c.LinearStrength==3.5 and c.MaxForce==400 and c.MaxTorque==500,"typed fields")
    assert(typeof(c.Color)=="BrickColor" and c.Color==BrickColor.new("Bright red") and c.Visible and not c.Enabled and not c.Active and activeChanges==2,"inherited fields and readiness")
    assert(not pcall(function() c.Active=true end),"read-only Active")
    assert(not pcall(function() c.C0=CFrame.new() end) and not pcall(function() c.Part1=a end) and not pcall(function() c.Attachment1=a end) and not pcall(function() c.AngularDamping=-1 end),"readonly aliases and validation")
    local copy=rig:Clone(); copy.Name="RigCopy"; copy:SetProperty("Parent",workspace)
    assert(copy.Joint.Attachment0==copy.Base.Attachment and copy.Joint.Part1==copy.Limb and copy.Joint.C0.Position.X==7,"clone remap")
    copy.Joint.Transform=CFrame.new(10,0,0)
    assert(c.Transform.Position.X==2 and copy.Joint.Transform.Position.X==10,"clone data independence")
    local cleared,activeCleared=0,0
    copy.Joint.Enabled=true
    assert(copy.Joint.Active,"clone readiness")
    copy.Joint:GetPropertyChangedSignal("Attachment1"):Connect(function() cleared=cleared+1 end)
    copy.Joint:GetPropertyChangedSignal("Active"):Connect(function() activeCleared=activeCleared+1 end)
    copy.Limb.Attachment:Destroy()
    assert(copy.Joint.Attachment1==nil and copy.Joint.Part1==nil and c.Attachment1==at1 and cleared==1 and not copy.Joint.Active and activeCleared==1,"reference destruction")
    print("ANIMATION_CONSTRAINT_AUTHORING_OK")
    ""","ANIMATION_CONSTRAINT_AUTHORING_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local rig=workspace.Rig
    local c=rig.Joint
    assert(c.Part0==rig.Base and c.Part1==rig.Limb and c.C0.Position.X==7 and c.C1.Position.Y==5,"restored references")
    assert(not c.IsKinematic and c.Transform.Position.X==2 and c.AngularDamping==.25 and c.AngularStrength==2.5 and c.LinearDamping==.75 and c.LinearStrength==3.5 and c.MaxForce==400 and c.MaxTorque==500,"restored fields")
    assert(c.Color==BrickColor.new("Bright red") and c.Visible and not c.Enabled,"restored inherited fields")
    assert(workspace.RigCopy.Joint.Attachment1==nil and workspace.RigCopy.Joint.Transform.Position.X==10,"restored clone")
    print("ANIMATION_CONSTRAINT_AUTHORING_RELOAD_OK")
    ""","ANIMATION_CONSTRAINT_AUTHORING_RELOAD_OK");

static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();
    var script=new GameScript { Source=source };
    scene.Scripts.Add(script);
    var logs=new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel,$"{script.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}
