using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Model",workspace); m.Name="Wearer"
    local head=Instance.new("Part",m); head.Name="Head"; head.Anchored=true; head.CFrame=CFrame.new(12,6,9)*CFrame.Angles(.2,.3,.4)
    local target=Instance.new("Attachment",head); target.Name="FaceFrontAttachment"; target.CFrame=CFrame.new(1,2,-1)*CFrame.Angles(.1,.2,-.3)
    local h=Instance.new("Humanoid",m); h.Name="Humanoid"
    local acc=Instance.new("Accoutrement",workspace); assert(acc,"create Accoutrement"); acc.Name="Legacy"
    assert(acc:IsA("Accoutrement") and not acc:IsA("Accessory"),"base class")
    acc.AttachmentPoint=CFrame.new(3,4,5)*CFrame.Angles(0,math.pi/2,0)
    assert(acc.AttachmentPos==Vector3.new(3,4,5),"position alias")
    local function near(x,y) return (x-y).Magnitude<.001 end
    assert(near(acc.AttachmentRight,acc.AttachmentPoint.RightVector) and near(acc.AttachmentUp,acc.AttachmentPoint.UpVector) and near(acc.AttachmentForward,acc.AttachmentPoint.LookVector),"axis aliases")
    acc.AttachmentPos=Vector3.new(4,5,6); assert(acc.AttachmentPoint.Position==Vector3.new(4,5,6),"position setter")
    acc.AttachmentRight=Vector3.new(0,0,-1)
    assert(near(acc.AttachmentRight,Vector3.new(0,0,-1)) and not pcall(function() acc.AttachmentRight=Vector3.new() end),"typed axis setter")
    local a=Instance.new("Accessory"); a.Name="Glasses"
    a.AccessoryType=Enum.AccessoryType.Face
    a.AttachmentPoint=CFrame.new(99,99,99)
    local handle=Instance.new("Part",a); handle.Name="Handle"; handle.Anchored=false; handle.CanCollide=false
    local source=Instance.new("Attachment",handle); source.Name="FaceFrontAttachment"; source.CFrame=CFrame.new(-.5,1,.25)*CFrame.Angles(-.3,.1,.2)
    assert(not pcall(function() a.AccessoryType="bad" end) and not pcall(function() a.AttachmentPoint=Vector3.new() end),"typed rejects")
    local changes=0; a:GetPropertyChangedSignal("AccessoryType"):Connect(function() changes=changes+1 end)
    a.AccessoryType=Enum.AccessoryType.Hat; a.AccessoryType=Enum.AccessoryType.Hat; assert(changes==1)
    h:AddAccessory(a)
    local joint=handle:FindFirstChild("AccessoryWeld")
    assert(a.Parent==m and a:IsA("Accoutrement") and joint and joint:IsA("Weld") and joint.Part0==head and joint.Part1==handle,"accessory weld")
    assert(near(source.WorldPosition,target.WorldPosition) and near(source.WorldAxis,target.WorldAxis) and near(source.WorldSecondaryAxis,target.WorldSecondaryAxis),"mixed-frame alignment")
    h:AddAccessory(a); assert(handle:FindFirstChild("AccessoryWeld")==joint and #h:GetAccessories()==1,"idempotent add")
    local unmatched=Instance.new("Accessory"); unmatched.Name="Unmatched"
    local uh=Instance.new("Part",unmatched); uh.Name="Handle"
    local ua=Instance.new("Attachment",uh); ua.Name="NoSuchAttachment"
    h:AddAccessory(unmatched); assert(unmatched.Parent==m and not uh:FindFirstChild("AccessoryWeld") and #h:GetAccessories()==2,"unmatched stays unattached")
    local copy=m:Clone(); copy.Name="WearerCopy"; copy:SetProperty("Parent",workspace)
    assert(copy.Glasses.Handle.AccessoryWeld.Part0==copy.Head and copy.Glasses.Handle.AccessoryWeld.Part1==copy.Glasses.Handle,"clone refs")
    copy.Humanoid:RemoveAccessories(); assert(#copy.Humanoid:GetAccessories()==0 and #h:GetAccessories()==2,"remove copy independent")
    print("LOCAL_ACCESSORY_ATTACH_OK")
    ""","LOCAL_ACCESSORY_ATTACH_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.Wearer; local a=m.Glasses; local source=a.Handle.FaceFrontAttachment; local target=m.Head.FaceFrontAttachment
    assert(a.AccessoryType=="Hat" and a.AttachmentPoint.Position==Vector3.new(99,99,99) and workspace.Legacy.AttachmentPos==Vector3.new(4,5,6),"reload data")
    assert(a.Handle.AccessoryWeld.Part0==m.Head and (source.WorldPosition-target.WorldPosition).Magnitude<.001 and (source.WorldAxis-target.WorldAxis).Magnitude<.001,"reload weld alignment")
    print("LOCAL_ACCESSORY_ATTACH_RELOAD_OK")
    ""","LOCAL_ACCESSORY_ATTACH_RELOAD_OK");
var wearer=GameProjectStore.Flatten(restored).Single(n=>n.Name=="Wearer");
var movedHead=wearer.Children.Single(n=>n.Name=="Head");
movedHead.Position=[16,12,4];movedHead.Rotation=[12,23,-31];
new PhysicsSimulationService(restored,_=>{}).Step(.02f);
Run(restored,"""
    local m=workspace.Wearer; local source=m.Glasses.Handle.FaceFrontAttachment; local target=m.Head.FaceFrontAttachment
    assert((source.WorldPosition-target.WorldPosition).Magnitude<.001 and (source.WorldAxis-target.WorldAxis).Magnitude<.001 and (source.WorldSecondaryAxis-target.WorldSecondaryAxis).Magnitude<.001,"mixed angle continued local weld alignment")
    print("LOCAL_ACCESSORY_ATTACH_PHYSICS_OK")
    ""","LOCAL_ACCESSORY_ATTACH_PHYSICS_OK");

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
