using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("MeshPart",workspace); m.Name="CagedMesh"; m.Position=Vector3.new(10,20,30); m.Rotation=Vector3.new(0,90,0)
    local l=Instance.new("WrapLayer",m); assert(l,"create WrapLayer"); l.Name="Layer"
    local t=Instance.new("WrapTarget",m); assert(t,"create WrapTarget"); t.Name="Target"
    assert(l:IsA("BaseWrap") and t:IsA("BaseWrap") and not Instance.new("BaseWrap"),"inheritance")
    l.CageMeshContent=Content.fromAssetId(123); l.ReferenceMeshId="rbxassetid://456"; t.CageMeshId="rbxassetid://789"
    l.CageOrigin=CFrame.new(1,2,3); l.ImportOrigin=CFrame.new(2,0,0); l.ReferenceOrigin=CFrame.new(0,3,0); l.BindOffset=CFrame.new(0,0,5)
    l.AutoSkin=Enum.WrapLayerAutoSkin.EnabledOverride; l.TargetShaping=.5; l.Enabled=false; l.Puffiness=.25; l.Order=7
    l.NonUniformScaleContent=Content.fromAssetId(100); l.UniformScaleContent=Content.fromAssetId(200); l.RotateUniformScaleContent=Content.fromAssetId(300)
    t.Stiffness=.25; t.CageOrigin=CFrame.new(0,1,0)
    assert(l.CageMeshId=="rbxassetid://123" and l.ReferenceMeshContent==Content.fromAssetId(456) and t.CageMeshContent==Content.fromAssetId(789),"content aliases")
    assert(l.AutoSkin=="EnabledOverride" and l.TargetShaping==.5 and not l.Enabled and l.Order==7 and l.Puffiness==.25 and t.Stiffness==.25,"typed fields")
    assert(l.NonUniformScaleContent==Content.fromAssetId(100) and l.UniformScaleContent==Content.fromAssetId(200) and l.RotateUniformScaleContent==Content.fromAssetId(300),"fitting map data")
    assert(math.abs(l.CageOriginWorld.Position.X-13)<.001 and math.abs(l.CageOriginWorld.Position.Y-22)<.001 and math.abs(l.CageOriginWorld.Position.Z-29)<.001,"composed cage origin got "..tostring(l.CageOriginWorld.Position))
    assert(math.abs(l.ImportOriginWorld.Position.Z-28)<.001 and math.abs(l.ReferenceOriginWorld.Position.Y-23)<.001 and l.BindOffset.Position.Z==5,"world frame and bind")
    m.Position=Vector3.new(12,21,30)
    assert(math.abs(l.CageOriginWorld.Position.X-15)<.001 and math.abs(l.CageOriginWorld.Position.Y-23)<.001,"live parent movement")
    m.Position=Vector3.new(10,20,30)
    local alias1,alias2=0,0
    l:GetPropertyChangedSignal("CageMeshId"):Connect(function() alias1=alias1+1 end)
    l:GetPropertyChangedSignal("CageMeshContent"):Connect(function() alias2=alias2+1 end)
    l.CageMeshId="rbxassetid://124"; l.CageMeshContent=Content.fromAssetId(124)
    assert(alias1==1 and alias2==1,"alias dedupe")
    l.CageMeshContent=Content.fromAssetId(123)
    assert(l.CageMeshId=="rbxassetid://123" and alias1==2 and alias2==2,"content alias change")
    assert(not pcall(function() l.CageOriginWorld=CFrame.new() end) and not pcall(function() l.Order=1.5 end) and not pcall(function() l.CageOrigin=Vector3.new() end),"typed rejects")
    local signal=0
    l:GetPropertyChangedSignal("TargetShaping"):Connect(function() signal=signal+1 end)
    l.TargetShaping=2; l.TargetShaping=1
    assert(l.TargetShaping==1 and signal==1,"clamp dedupe")
    local copy=m:Clone(); copy.Name="CagedMeshCopy"; copy:SetProperty("Parent",workspace)
    copy.Layer.Order=9; copy.Layer.CageOrigin=CFrame.new(0,0,4)
    assert(l.Order==7 and l.CageOrigin.Position.X==1,"clone independent")
    print("LOCAL_WRAP_AUTHORING_OK")
    ""","LOCAL_WRAP_AUTHORING_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.CagedMesh
    assert(m.Layer.CageMeshId=="rbxassetid://123" and m.Layer.AutoSkin=="EnabledOverride" and m.Layer.Order==7 and not m.Layer.Enabled and m.Layer.TargetShaping==1 and m.Target.Stiffness==.25,"reload")
    assert(math.abs(m.Layer.CageOriginWorld.Position.X-13)<.001 and workspace.CagedMeshCopy.Layer.Order==9,"reload frame and clone")
    print("LOCAL_WRAP_AUTHORING_RELOAD_OK")
    ""","LOCAL_WRAP_AUTHORING_RELOAD_OK");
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
