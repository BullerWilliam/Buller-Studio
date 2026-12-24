using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Model",workspace); m.Name="HandRig"
    local p=Instance.new("MeshPart",m); p.Name="Hand"
    local r=Instance.new("HumanoidRigDescription",m); r.Name="Rig"
    local d=Instance.new("DigitsRigDescription",r); assert(d,"create digits description"); d.Name="Digits"
    assert(d.Parent==r and d.Side==Enum.DigitsRigDescriptionSide.None,"default side and parent")
    d.Side=Enum.DigitsRigDescriptionSide.Left
    local fingers={"Thumb","Index","Middle","Ring","Pinky"}
    for i,f in ipairs(fingers) do
        for n=1,3 do
            local joint
            if n==1 then joint=Instance.new("Bone",p)
            elseif n==2 then joint=Instance.new("Motor6D",p)
            else joint=Instance.new("AnimationConstraint",p) end
            assert(joint,"joint creation")
            joint.Name=f..n
            d[f..n]=joint
            d[f..n.."TposeAdjustment"]=CFrame.new(i,n,5)
            assert(d[f..n]==joint and d[f..n.."TposeAdjustment"].Position==Vector3.new(i,n,5),"joint mapping")
        end
        d[f.."Range"]=Vector3.new(i,i+1,i+2)
        d[f.."Size"]=i*.25
        assert(d[f.."Range"]==Vector3.new(i,i+1,i+2) and d[f.."Size"]==i*.25,"digit config")
    end
    assert(d.Side=="Left" and not d:IsA("HumanoidRigDescription"),"distinct class")
    assert(d.GetJointFromName==nil and d.GetFingerControl==nil and d.SetFingerControl==nil,"no unsupported methods")
    local signals=0; d:GetPropertyChangedSignal("Side"):Connect(function() signals=signals+1 end)
    d.Side=Enum.DigitsRigDescriptionSide.Right; d.Side=Enum.DigitsRigDescriptionSide.Right
    assert(signals==1 and not pcall(function() d.Side="bad" end),"typed side and signal")
    assert(not pcall(function() d.Thumb1=p end) and not pcall(function() d.Thumb1TposeAdjustment=Vector3.new() end) and not pcall(function() d.ThumbSize=-2 end) and not pcall(function() d.ThumbRange={} end),"typed rejects")
    local right=Instance.new("DigitsRigDescription",r); right.Name="OtherHand"; right.Side=Enum.DigitsRigDescriptionSide.Left
    assert(right.Side=="Left" and d.Side=="Right","opposite sides")
    local c=m:Clone(); c.Name="HandCopy"; c:SetProperty("Parent",workspace)
    assert(c.Rig.Digits.Thumb1==c.Hand.Thumb1 and c.Rig.Digits.Pinky3==c.Hand.Pinky3,"clone references")
    c.Rig.Digits.ThumbSize=99; assert(d.ThumbSize==.25,"clone independent")
    local clears=0; c.Rig.Digits:GetPropertyChangedSignal("Thumb1"):Connect(function() clears=clears+1 end)
    c.Hand.Thumb1:Destroy(); assert(c.Rig.Digits.Thumb1==nil and d.Thumb1==p.Thumb1 and clears==1,"destroy cleanup")
    print("LOCAL_DIGITS_RIG_DESCRIPTION_OK")
    ""","LOCAL_DIGITS_RIG_DESCRIPTION_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.HandRig; local d=m.Rig.Digits
    assert(d.Side=="Right" and m.Rig.OtherHand.Side=="Left" and d.Thumb1==m.Hand.Thumb1 and d.Pinky3==m.Hand.Pinky3 and d.Pinky3TposeAdjustment.Position==Vector3.new(5,3,5) and d.PinkyRange==Vector3.new(5,6,7) and d.PinkySize==1.25,"reload")
    assert(workspace.HandCopy.Rig.Digits.Thumb1==nil and workspace.HandCopy.Rig.Digits.ThumbSize==99,"copy reload")
    print("LOCAL_DIGITS_RIG_DESCRIPTION_RELOAD_OK")
    ""","LOCAL_DIGITS_RIG_DESCRIPTION_RELOAD_OK");
if(LocalRigDescriptionData.DigitProperties.Length!=41||LocalRigDescriptionData.DigitProperties.Distinct().Count()!=41)
    throw new Exception("Incomplete or duplicated digit fields.");
var holder=GameProjectStore.Flatten(restored).Single(n=>n.Name=="HandRig");
var rig=holder.Children.Single(n=>n.Name=="Rig");
var digits=rig.Children.Single(n=>n.Name=="Digits");
digits.LocalRigDescription!.ReferenceIds["Thumb1"]=holder.Id;
digits.LocalRigDescription.ReferenceIds["Pinky3"]="missing";
digits.LocalRigDescription.Side="invalid";
GameProjectStore.EnsureProject(restored);
if(digits.LocalRigDescription.Ref("Thumb1")!=""||digits.LocalRigDescription.Ref("Pinky3")!=""||digits.LocalRigDescription.Side!="None")
    throw new Exception("Invalid loaded digit configuration was not cleaned.");
if(!GameProjectStore.CanParentNode(restored,digits,rig)||GameProjectStore.CanParentNode(restored,rig,digits))
    throw new Exception("Digit hierarchy rejected or cycle accepted.");
Console.WriteLine("LOCAL_DIGITS_RIG_DESCRIPTION_VALIDATION_OK");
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
