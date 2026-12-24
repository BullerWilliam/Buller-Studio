using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local v=Instance.new("MaterialVariant")
    assert(v,"create MaterialVariant")
    local service=game:GetService("MaterialService")
    assert(service==game.MaterialService and service==game:FindService("MaterialService") and service.Parent==game,"material root")
    assert(not Instance.new("MaterialService") and not pcall(function() service.Parent=workspace end),"locked root")
    v.Name="TestBrick"; v.Parent=service
    v.BaseMaterial=Enum.Material.Brick
    v.MaterialPattern=Enum.MaterialPattern.Organic
    v.AlphaMode=Enum.AlphaMode.Overlay
    v.StudsPerTile=7.5
    v.EmissiveStrength=2.25
    v.EmissiveTint=Color3.new(.1,.2,.3)
    v.CustomPhysicalProperties=PhysicalProperties.new(2,.3,.2,1,1)
    local changes=0
    v:GetPropertyChangedSignal("ColorMapContent"):Connect(function() changes=changes+1 end)
    v.ColorMap="rbxassetid://12345"
    assert(v.ColorMapContent==Content.fromAssetId(12345),"content alias")
    v.ColorMapContent=Content.fromAssetId(12345)
    assert(changes==1,"alias no duplicate")
    v.NormalMapContent=Content.fromAssetId(23456)
    v.RoughnessMap="rbxassetid://34567"; v.MetalnessMapContent=Content.fromAssetId(45678)
    v.EmissiveMaskContent=Content.fromAssetId(56789)
    assert(v.NormalMap=="rbxassetid://23456" and v.RoughnessMapContent.Uri=="rbxassetid://34567" and v.MetalnessMap=="rbxassetid://45678" and v.EmissiveMaskContent.Uri=="rbxassetid://56789","all texture fields")
    assert(v.BaseMaterial==Enum.Material.Brick and v.MaterialPattern==Enum.MaterialPattern.Organic and v.StudsPerTile==7.5 and v.EmissiveStrength==2.25 and v.CustomPhysicalProperties.Density==2,"typed metadata")
    assert(not pcall(function() v.MaterialPattern="bogus" end) and not pcall(function() v.StudsPerTile=-2 end) and not pcall(function() v.ColorMapContent={} end),"invalid values")
    local d=Instance.new("TerrainDetail",v); assert(d and d.Parent==v,"terrain child")
    d.Face=Enum.TerrainFace.Bottom
    d.MaterialPattern=Enum.MaterialPattern.Regular
    d.StudsPerTile=3
    d.EmissiveTint=Color3.new(.8,.7,.6)
    d.EmissiveStrength=4
    d.ColorMapContent=Content.fromAssetId(99999)
    assert(d.ColorMap=="rbxassetid://99999" and d.Face==Enum.TerrainFace.Bottom and d.StudsPerTile==3 and d.EmissiveStrength==4,"terrain values")
    assert(service:GetMaterialVariant(Enum.Material.Brick,"TestBrick")==v,"typed lookup")
    assert(service:GetMaterialVariant(Enum.Material.Grass,"TestBrick")==nil and service:GetMaterialVariant(Enum.Material.Brick,"testbrick")==nil,"lookup exact type/name")
    local empty=service:GetBaseMaterialOverride(Enum.Material.Brick); assert(empty=="","initial override")
    service:SetBaseMaterialOverride(Enum.Material.Brick,"TestBrick")
    assert(service:GetBaseMaterialOverride(Enum.Material.Brick)=="TestBrick","override")
    assert(not pcall(function() service:SetBaseMaterialOverride("bogus","TestBrick") end),"invalid override")
    local f=Instance.new("Folder",service); f.Name="Variants"
    local nested=Instance.new("MaterialVariant",f); nested.Name="Nested"; nested.BaseMaterial=Enum.Material.Grass
    assert(service:GetMaterialVariant(Enum.Material.Grass,"Nested")==nested,"nested lookup")
    assert(not pcall(function() local bad=Instance.new("TerrainDetail"); bad.Parent=workspace end),"invalid detail parent")
    local c=v:Clone(); c.Name="Clone"; c.Parent=service
    c.ColorMapContent=Content.none
    c.TerrainDetail.Face=Enum.TerrainFace.Top
    assert(c.ColorMap=="" and v.ColorMap=="rbxassetid://12345" and d.Face==Enum.TerrainFace.Bottom,"independent clone")
    assert(service:GetMaterialVariant(Enum.Material.Brick,"Clone")==c,"clone lookup")
    c:Destroy()
    assert(service:GetMaterialVariant(Enum.Material.Brick,"Clone")==nil,"destroy lookup")
    print("MATERIAL_AUTHORING_OK")
    """, "MATERIAL_AUTHORING_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local service=game:GetService("MaterialService")
    local v=service:GetMaterialVariant(Enum.Material.Brick,"TestBrick")
    assert(v and v.ColorMapContent.Uri=="rbxassetid://12345" and v.NormalMap=="rbxassetid://23456" and v.CustomPhysicalProperties.Density==2,"variant persisted")
    assert(v.TerrainDetail.Face==Enum.TerrainFace.Bottom and v.TerrainDetail.ColorMap=="rbxassetid://99999" and v.TerrainDetail.EmissiveStrength==4,"terrain persisted")
    assert(service:GetBaseMaterialOverride(Enum.Material.Brick)=="TestBrick","override persisted")
    assert(service:GetMaterialVariant(Enum.Material.Grass,"Nested").Parent.Name=="Variants","nested persisted")
    service:SetBaseMaterialOverride(Enum.Material.Brick,"")
    assert(service:GetBaseMaterialOverride(Enum.Material.Brick)=="","clear override")
    print("MATERIAL_AUTHORING_RELOAD_OK")
    """, "MATERIAL_AUTHORING_RELOAD_OK");

static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();
    var script=new GameScript { Source=source };
    scene.Scripts.Add(script);
    var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel,$"{script.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}
