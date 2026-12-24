using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local d=Instance.new("HumanoidDescription",game.ServerStorage);d.Name="Description"
    d.HatAccessory="100,200";d.ShouldersAccessory="300"
    local localAsset=Instance.new("Accessory",workspace);localAsset.Name="LocalAsset"
    local localRef=Instance.new("AccessoryDescription",d);localRef.Name="LocalRef";localRef.Instance=localAsset
    local body=Instance.new("BodyPartDescription",d);body.Name="Body"
    local unsupported=Instance.new("AccessoryDescription",d);unsupported.Name="NonLegacyRigid";unsupported.AssetId=999;unsupported.AccessoryType=Enum.AccessoryType.LeftShoe
    local authored=Instance.new("AccessoryDescription",d);authored.Name="Layer"
    authored.AssetId=9007199254740991;authored.AccessoryType=Enum.AccessoryType.Sweater;authored.IsLayered=true;authored.Order=1;authored.Puffiness=.5
    local rigid=Instance.new("AccessoryDescription",d);rigid.Name="Rigid";rigid.AssetId=100;rigid.AccessoryType=Enum.AccessoryType.Hat
    local layered=d:GetAccessories(false)
    assert(#layered==1 and layered[1].AssetId==9007199254740991 and layered[1].Order==1 and layered[1].IsLayered,"authored layered child")
    local all=d:GetAccessories(true)
    assert(#all==4 and all[1].IsLayered and all[1].AccessoryType==Enum.AccessoryType.Sweater,"legacy rigid merged and deduplicated")
    local byId={};for _,entry in ipairs(all) do byId[entry.AssetId]=entry end
    assert(byId[100].AccessoryType==Enum.AccessoryType.Hat and byId[100].Order==nil and byId[300].AccessoryType==Enum.AccessoryType.Shoulder)
    all[1].AssetId=1;assert(d:GetAccessories(false)[1].AssetId==9007199254740991)
    local updates=0;authored:GetPropertyChangedSignal("Order"):Connect(function() updates=updates+1 end)
    d:SetAccessories({{AssetId=9007199254740991,AccessoryType=Enum.AccessoryType.Sweater,Order=2,Puffiness=.75},{AssetId=400,AccessoryType=Enum.AccessoryType.Jacket,Order=3,IsLayered=true}},false)
    assert(d.HatAccessory=="100,200" and d.ShouldersAccessory=="300" and updates==1 and authored.Parent==d and authored.Order==2,"replace layered, preserve rigid and reuse matching child")
    assert(#d:GetAccessories(false)==2 and d.LocalRef==localRef and d.Body==body)
    local changed=0;d:GetPropertyChangedSignal("HatAccessory"):Connect(function() changed=changed+1 end)
    local list=d:GetAccessories(false)
    list[3]={AssetId=500,AccessoryType=Enum.AccessoryType.Hat,IsLayered=false}
    list[4]={AssetId=600,AccessoryType=Enum.AccessoryType.Hair}
    d:SetAccessories(list,true)
    assert(d.HatAccessory=="500" and d.HairAccessory=="600" and d.ShouldersAccessory=="" and changed==1)
    assert(rigid.Parent==nil and localRef.Parent==d and body.Parent==d and authored.Parent==d and unsupported.Parent==d)
    assert(#d:GetAccessories(true)==4)
    d.HatAccessory="501";local next=d:GetAccessories(true);local found=false
    for _,entry in ipairs(next) do if entry.AssetId==501 then found=true end assert(entry.AssetId~=500) end
    assert(found,"direct legacy edits reflected")
    assert(not pcall(function() d:SetAccessories({{AssetId=9,AccessoryType="Hat"}},false) end))
    assert(not pcall(function() d:SetAccessories({{AssetId=501,AccessoryType="Jacket",Order=1}},false) end))
    assert(not pcall(function() d:SetAccessories({{AssetId=7,AccessoryType="Hat"},{AssetId=7,AccessoryType="Hair"}},true) end))
    assert(not pcall(function() d:SetAccessories({{AssetId=2,AccessoryType="Unknown"}},true) end))
    assert(not pcall(function() d:SetAccessories({{AssetId=1.5,AccessoryType="Jacket",Order=1}},true) end))
    assert(not pcall(function() d:SetAccessories({{AssetId=1,AccessoryType="Jacket",Order=1,IsLayered=false}},true) end))
    assert(#d:GetAccessories(true)==4 and d.HatAccessory=="501" and authored.Order==2 and localRef.Parent==d,"atomic invalid inputs")
    local c=d:Clone();c.Name="Copy";c:SetProperty("Parent",game.ServerStorage)
    c:SetAccessories({},false);assert(#c:GetAccessories(false)==0 and #c:GetAccessories(true)==2 and #d:GetAccessories(false)==2)
    assert(c.LocalRef.Instance==localAsset and c.Body~=body)
    print("LOCAL_HUMANOID_ACCESSORY_METADATA_OK")
    ""","LOCAL_HUMANOID_ACCESSORY_METADATA_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local d=game.ServerStorage.Description;local all=d:GetAccessories(true)
    assert(#all==4 and d.HatAccessory=="501" and d.HairAccessory=="600")
    assert(d.Layer.AssetId==9007199254740991 and d.Layer.Order==2 and math.abs(d.Layer.Puffiness-.75)<.00001)
    assert(d.LocalRef.Instance==workspace.LocalAsset and #game.ServerStorage.Copy:GetAccessories(false)==0)
    d:SetAccessories({},true)
    assert(#d:GetAccessories(true)==0 and d.HatAccessory=="" and d.LocalRef and d.Body and d.NonLegacyRigid.AssetId==999)
    print("LOCAL_HUMANOID_ACCESSORY_METADATA_RELOAD_OK")
    ""","LOCAL_HUMANOID_ACCESSORY_METADATA_RELOAD_OK");
Run(new GameProject(),"""
    local d=Instance.new("HumanoidDescription")
    d:SetAccessories({{AssetId=1,AccessoryType="Jacket",Order=0}},false)
    local live=d:FindFirstChildWhichIsA("AccessoryDescription")
    assert(live and live.Parent==d and live.Order==0 and #d:GetAccessories(false)==1)
    local calls=0;live:GetPropertyChangedSignal("Order"):Connect(function()
        calls=calls+1
        assert(not pcall(function() d:SetAccessories({},false) end))
    end)
    d:SetAccessories({{AssetId=1,AccessoryType="Jacket",Order=2}},false)
    d:SetAccessories(d:GetAccessories(false),false)
    assert(calls==1 and live.Parent==d)
    d.HatAccessory="malformed"
    assert(not pcall(function() d:GetAccessories(true) end) and #d:GetAccessories(false)==1)
    assert(not pcall(function() d:SetAccessories({},false) end) and live.Parent==d)
    d:SetAccessories({{AssetId=2,AccessoryType="Hat"}},true)
    assert(d.HatAccessory=="2" and live.Parent==nil and #d:GetAccessories(true)==1)
    local oversized={}
    for i=1,201 do oversized[i]={AssetId=i,AccessoryType="Jacket",Order=i} end
    assert(not pcall(function() d:SetAccessories(oversized,true) end) and d.HatAccessory=="2")
    print("LOCAL_HUMANOID_ACCESSORY_METADATA_LIMITS_OK")
    ""","LOCAL_HUMANOID_ACCESSORY_METADATA_LIMITS_OK");
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();var script=new GameScript{Source=source};scene.Scripts.Add(script);var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
    if(!logs.SequenceEqual([sentinel,$"{script.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}
