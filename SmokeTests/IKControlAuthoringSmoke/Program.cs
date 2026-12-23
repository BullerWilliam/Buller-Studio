using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local rig=Instance.new("Model",workspace); rig.Name="Rig"
    local hum=Instance.new("Humanoid",rig)
    Instance.new("Animator",hum)
    local ik=Instance.new("IKControl",hum)
    assert(ik and ik.Parent==hum,"create IKControl")
    assert(ik.Enabled and ik.Type==Enum.IKControlType.Transform and ik.Weight==1 and math.abs(ik.SmoothTime-.05)<.00001,"defaults")
    local a=Instance.new("Part",rig); a.Name="Upper"; a.Anchored=true; a.Position=Vector3.new(0,0,0)
    local b=Instance.new("Part",rig); b.Name="Lower"; b.Anchored=true; b.Position=Vector3.new(3,0,0)
    local c=Instance.new("Part",rig); c.Name="Hand"; c.Anchored=true; c.Position=Vector3.new(3,4,0)
    local t=Instance.new("Part",rig); t.Name="Target"; t.Anchored=true
    local j1=Instance.new("Motor6D",a); j1.Part0=a; j1.Part1=b
    local j2=Instance.new("Motor6D",b); j2.Part0=b; j2.Part1=c
    local changes=0
    ik:GetPropertyChangedSignal("Target"):Connect(function() changes=changes+1 end)
    ik.ChainRoot=a; ik.EndEffector=c; ik.Target=t; ik.Target=t; ik.Pole=b
    assert(changes==1 and ik.Target==t and ik.ChainRoot==a and ik.EndEffector==c and ik.Pole==b,"typed refs")
    ik.Type=Enum.IKControlType.Position; ik.Priority=3; ik.Weight=2; ik.SmoothTime=.2; ik.Offset=CFrame.new(1,2,3); ik.EndEffectorOffset=CFrame.new(4,5,6)
    assert(ik.Weight==1 and ik.Priority==3 and math.abs(ik.SmoothTime-.2)<.00001 and ik.Offset.Position==Vector3.new(1,2,3) and ik.EndEffectorOffset.Position==Vector3.new(4,5,6),"typed fields")
    assert(ik:GetChainCount()==2 and math.abs(ik:GetChainLength()-7)<.00001,"chain geometry")
    assert(not pcall(function() ik.Target=rig end),"invalid ref")
    assert(not pcall(function() ik.Weight=0/0 end),"invalid weight")
    local clone=rig:Clone(); clone.Name="Clone"; clone.Parent=workspace
    local cloneIK=clone.Humanoid.IKControl
    assert(cloneIK.ChainRoot==clone.Upper and cloneIK.EndEffector==clone.Hand and cloneIK.Target==clone.Target and cloneIK.Pole==clone.Lower,"clone remap")
    clone.Hand:Destroy()
    assert(cloneIK.EndEffector==nil and cloneIK:GetChainCount()==0 and ik.EndEffector==c,"destroy clears")
    local skin=Instance.new("MeshPart",rig)
    skin.Anchored=true; skin.Position=Vector3.new(10,0,0)
    local upper=Instance.new("Bone",skin); upper.CFrame=CFrame.new(0,0,0)
    local lower=Instance.new("Bone",upper); lower.CFrame=CFrame.new(3,0,0)
    local hand=Instance.new("Bone",lower); hand.CFrame=CFrame.new(0,4,0)
    local boneIK=Instance.new("IKControl",hum); boneIK.Name="BoneIK"
    boneIK.ChainRoot=upper; boneIK.EndEffector=hand; boneIK.Target=t
    assert(boneIK:GetChainCount()==2 and math.abs(boneIK:GetChainLength()-7)<.00001,"Bone chain geometry")
    print("IK_CONTROL_AUTHORING_OK")
    """, "IK_CONTROL_AUTHORING_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local rig=workspace.Rig
    local ik=rig.Humanoid.IKControl
    assert(ik.Target==rig.Target and ik.ChainRoot==rig.Upper and ik.EndEffector==rig.Hand and ik.Pole==rig.Lower,"restored refs")
    assert(ik.Priority==3 and ik.Type==Enum.IKControlType.Position and ik.Offset.Position==Vector3.new(1,2,3),"restored fields")
    assert(ik:GetChainCount()==2 and math.abs(ik:GetChainLength()-7)<.00001,"restored geometry")
    assert(workspace.Clone.Humanoid.IKControl.EndEffector==nil,"restored cleared ref")
    print("IK_CONTROL_AUTHORING_RELOAD_OK")
    """, "IK_CONTROL_AUTHORING_RELOAD_OK");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception(string.Join(Environment.NewLine, logs));
    Console.WriteLine(sentinel);
}
