using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Model",workspace); m.Name="RigHolder"
    local p=Instance.new("MeshPart",m); p.Name="JointPart"
    local motor=Instance.new("Motor6D",p); motor.Name="Motor"
    local bone=Instance.new("Bone",p); bone.Name="Bone"
    local constraint=Instance.new("AnimationConstraint",p); constraint.Name="Constraint"
    local r=Instance.new("HumanoidRigDescription",m); assert(r,"create HumanoidRigDescription"); r.Name="Rig"
    local names=r:GetJointNames(); assert(#names==22 and names[1]=="Root" and names[22]=="RightToeBase","joint list")
    assert(table.concat(r:GetR15JointNames(),",")=="Root,Waist,Neck,LeftShoulder,LeftElbow,LeftWrist,RightShoulder,RightElbow,RightWrist,LeftHip,LeftKnee,LeftAnkle,RightHip,RightKnee,RightAnkle","R15 list")
    assert(table.concat(r:GetR6JointNames(),",")=="Root,Neck,LeftShoulder,RightShoulder,LeftHip,RightHip","R6 list")
    local joints={motor,bone,constraint}
    for i,name in ipairs(names) do
        local joint=joints[(i-1)%3+1]
        r[name]=joint
        r[name.."RangeMin"]=Vector3.new(-i,-i-1,-i-2)
        r[name.."RangeMax"]=Vector3.new(i,i+1,i+2)
        r[name.."Size"]=i/4
        r[name.."TposeAdjustment"]=CFrame.new(i,0,0)
        assert(r[name]==joint and r:GetJointFromName(string.lower(name))==joint and r[name.."RangeMin"].X==-i and r[name.."RangeMax"].Z==i+2 and r[name.."Size"]==i/4 and r[name.."TposeAdjustment"].Position.X==i,"joint fields "..name)
    end
    r.OriginOffset=CFrame.new(5,6,7)
    assert(r.OriginOffset.Position.Y==6 and r:GetJointFromName("LeftLowerLeg")==r.LeftKnee and r:GetJointFromName("not-a-joint")==nil,"lookup alias")
    names[1]="bad";assert(r:GetJointNames()[1]=="Root","snapshot")
    local changes=0
    r:GetPropertyChangedSignal("Root"):Connect(function() changes=changes+1 end)
    r.Root=bone; r.Root=bone
    assert(changes==1 and r.Root==bone,"dedupe")
    assert(not pcall(function() r.Root=p end) and not pcall(function() r.RootSize=-1 end) and not pcall(function() r.RootTposeAdjustment=Vector3.new() end),"typed rejects")
    local copy=m:Clone(); copy.Name="RigCopy"; copy:SetProperty("Parent",workspace)
    assert(copy.Rig.Root==copy.JointPart.Bone and copy.Rig.LeftElbow~=r.LeftElbow,"clone refs")
    copy.Rig.RootSize=99;assert(r.RootSize==.25,"clone independent")
    local cleared=0; copy.Rig:GetPropertyChangedSignal("Root"):Connect(function() cleared=cleared+1 end)
    copy.JointPart.Bone:Destroy()
    assert(copy.Rig.Root==nil and r.Root==bone and cleared==1,"reference cleanup")
    print("LOCAL_HUMANOID_RIG_DESCRIPTION_OK")
    ""","LOCAL_HUMANOID_RIG_DESCRIPTION_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.RigHolder; local r=m.Rig
    assert(r.Root==m.JointPart.Bone and r.OriginOffset.Position.Y==6 and r.RightToeBaseSize==5.5 and r.RightToeBaseRangeMax.Z==24 and r.RightToeBaseTposeAdjustment.Position.X==22,"reload")
    assert(workspace.RigCopy.Rig.Root==nil and workspace.RigCopy.Rig.RootSize==99,"copy reload")
    print("LOCAL_HUMANOID_RIG_DESCRIPTION_RELOAD_OK")
    ""","LOCAL_HUMANOID_RIG_DESCRIPTION_RELOAD_OK");
if(LocalRigDescriptionData.Properties.Length!=111||LocalRigDescriptionData.Properties.Distinct().Count()!=111)
    throw new Exception("Incomplete or duplicated property catalog.");
var holder=GameProjectStore.Flatten(restored).Single(n=>n.Name=="RigHolder");
var rig=holder.Children.Single(n=>n.Name=="Rig");
rig.LocalRigDescription!.ReferenceIds["Chest"]=holder.Children.Single(n=>n.Name=="JointPart").Id;
rig.LocalRigDescription.ReferenceIds["Neck"]="missing-joint";
GameProjectStore.EnsureProject(restored);
if(rig.LocalRigDescription.Ref("Chest")!=""||rig.LocalRigDescription.Ref("Neck")!="")throw new Exception("Invalid loaded joint reference not cleared.");
Console.WriteLine("LOCAL_HUMANOID_RIG_DESCRIPTION_VALIDATION_OK");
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
