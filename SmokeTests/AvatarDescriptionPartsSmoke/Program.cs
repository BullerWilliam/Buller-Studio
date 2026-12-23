using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local holder=Instance.new("Model",workspace); holder.Name="AvatarData"
    local accessory=Instance.new("Accessory",holder)
    local bodyAsset=Instance.new("Folder",holder); bodyAsset.Name="BodyAsset"
    local a=Instance.new("AccessoryDescription",holder)
    local b=Instance.new("BodyPartDescription",holder)
    assert(a and b and a.Parent==holder and b.Parent==holder,"create and parent avatar description parts")
    assert(a:IsA("AccessoryDescription") and b:IsA("BodyPartDescription") and a:IsA("Instance"))
    assert(a.AssetId==0 and b.AssetId==0 and a.Instance==nil and b.Instance==nil)
    local changed, signal=0,0
    a.Changed:Connect(function(name) if name=="AssetId" then changed=changed+1 end end)
    a:GetPropertyChangedSignal("AssetId"):Connect(function() signal=signal+1 end)
    a.AssetId=1234567
    a.AssetId=1234567
    assert(changed==1 and signal==1)
    a.AccessoryType=Enum.AccessoryType.Hair
    a.Instance=accessory
    a.IsLayered=true
    a.Order=3
    a.Puffiness=0.25
    a.Position=Vector3.new(1,2,3)
    a.Rotation=Vector3.new(10,20,30)
    a.Scale=Vector3.new(1,2,1)
    assert(a.Instance==accessory and a.AccessoryType==Enum.AccessoryType.Hair and a.IsLayered and a.Order==3 and a.Puffiness==0.25)
    assert(a.Position.Z==3 and a.Rotation.Y==20 and a.Scale.Y==2)
    b:SetProperty("AssetId",987654)
    b.BodyPart=Enum.BodyPart.Head
    b.Color=Color3.fromRGB(100,50,25)
    b.HeadShape="Classic"
    b.Instance=bodyAsset
    assert(b:GetProperty("AssetId")==987654 and b.Instance==bodyAsset and b.BodyPart==Enum.BodyPart.Head and b.HeadShape=="Classic")
    assert(math.abs(b.Color.R-100/255)<0.0001)
    assert(not pcall(function() a.AssetId=1.5 end))
    assert(not pcall(function() a.Instance="fake" end))
    assert(not pcall(function() a.AccessoryType="UnknownType" end))
    assert(not pcall(function() a.Order=0/0 end))
    assert(not pcall(function() b.Color={R=1,G=0,B=0} end))
    assert(not pcall(function() a:GetAppliedInstance() end))
    local clone=holder:Clone(); clone.Name="AvatarClone"; clone.Parent=workspace
    assert(clone.AccessoryDescription.Instance==clone.Accessory and clone.BodyPartDescription.Instance==clone.BodyAsset)
    clone.AccessoryDescription.AssetId=22
    assert(a.AssetId==1234567)
    local refChanged=0
    clone.AccessoryDescription:GetPropertyChangedSignal("Instance"):Connect(function() refChanged=refChanged+1 end)
    clone.Accessory:Destroy()
    assert(refChanged==1)
    assert(clone.AccessoryDescription.Instance==nil and a.Instance==accessory)
    print("AVATAR_DESCRIPTION_PARTS_OK")
    """, "AVATAR_DESCRIPTION_PARTS_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local holder=workspace.AvatarData
    local clone=workspace.AvatarClone
    local a=holder.AccessoryDescription
    local b=holder.BodyPartDescription
    assert(a.Instance==holder.Accessory and b.Instance==holder.BodyAsset)
    assert(a.AssetId==1234567 and a.AccessoryType==Enum.AccessoryType.Hair and a.Scale.Y==2)
    assert(b.AssetId==987654 and b.HeadShape=="Classic" and math.abs(b.Color.B-25/255)<0.0001)
    assert(clone.AccessoryDescription.Instance==nil and clone.AccessoryDescription.AssetId==22)
    print("AVATAR_DESCRIPTION_PARTS_RELOAD_OK")
    """, "AVATAR_DESCRIPTION_PARTS_RELOAD_OK");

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
