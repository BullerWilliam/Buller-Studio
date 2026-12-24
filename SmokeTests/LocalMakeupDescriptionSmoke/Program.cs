using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local holder=Instance.new("Folder",workspace); holder.Name="MakeupHolder"
    local desc=Instance.new("HumanoidDescription",holder); desc.Name="Description"
    local ref=Instance.new("Folder",holder); ref.Name="AssetReference"
    local m=Instance.new("MakeupDescription",desc); assert(m,"create MakeupDescription"); m.Name="Makeup"
    m.AssetId=9007199254740991; m.MakeupType=Enum.MakeupType.Eye; m.Order=4; m.Instance=ref
    assert(m:IsA("Instance") and m.ClassName=="MakeupDescription" and m.AssetId==9007199254740991 and m.MakeupType=="Eye" and m.Order==4 and m.Instance==ref,"typed authoring")
    local changes=0
    m:GetPropertyChangedSignal("MakeupType"):Connect(function() changes=changes+1 end)
    m.MakeupType=Enum.MakeupType.Lip; m.MakeupType=Enum.MakeupType.Lip
    assert(changes==1 and m.MakeupType=="Lip","change dedupe")
    assert(not pcall(function() m.MakeupType="invalid" end) and not pcall(function() m.AssetId=-1 end) and not pcall(function() m.Order=1.5 end) and not pcall(function() m.Instance=123 end),"validation")
    local c=holder:Clone(); c.Name="MakeupCopy"; c:SetProperty("Parent",workspace)
    assert(c.Description.Makeup.Instance==c.AssetReference,"clone remap")
    c.Description.Makeup.Order=9; c.Description.Makeup.MakeupType=Enum.MakeupType.Face
    assert(m.Order==4 and m.MakeupType=="Lip","clone independent")
    local clear=0; c.Description.Makeup:GetPropertyChangedSignal("Instance"):Connect(function() clear=clear+1 end)
    c.AssetReference:Destroy()
    assert(c.Description.Makeup.Instance==nil and m.Instance==ref and clear==1,"reference cleanup")
    assert(not pcall(function() m:GetAppliedInstance() end),"unapplied instance not faked")
    print("LOCAL_MAKEUP_DESCRIPTION_OK")
    ""","LOCAL_MAKEUP_DESCRIPTION_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.MakeupHolder.Description.Makeup
    assert(m.AssetId==9007199254740991 and m.MakeupType=="Lip" and m.Order==4 and m.Instance==workspace.MakeupHolder.AssetReference,"reload")
    local c=workspace.MakeupCopy.Description.Makeup
    assert(c.MakeupType=="Face" and c.Order==9 and c.Instance==nil,"copy reload")
    print("LOCAL_MAKEUP_DESCRIPTION_RELOAD_OK")
    ""","LOCAL_MAKEUP_DESCRIPTION_RELOAD_OK");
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
