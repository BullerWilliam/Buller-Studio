using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();GameProjectStore.EnsureProject(scene);
Run(scene,"""
    local t=workspace.Terrain
    assert(typeof(t:GetMaterialColor(Enum.Material.Grass))=="Color3","material color")
    t:FillBlock(CFrame.new(0,0,0),Vector3.new(4,4,4),Enum.Material.Grass)
    t:FillBlock(Vector3.new(4,0,0),Vector3.new(4,4,4),Enum.Material.Rock)
    local snapshot=t:CopyRegion(Region3int16.new(Vector3int16.new(0,0,0),Vector3int16.new(2,1,1)))
    snapshot.Name="Original";snapshot:SetProperty("Parent",game.ServerStorage)
    local grass=Color3.fromRGB(20,40,60)
    t:SetMaterialColor(Enum.Material.Grass,grass)
    assert(t:GetMaterialColor(Enum.Material.Grass)==grass)
    assert(not pcall(function() t:SetMaterialColor(Enum.Material.Air,grass) end))
    assert(not pcall(function() t:SetMaterialColor(Enum.Material.Water,grass) end))
    assert(not pcall(function() t:GetMaterialColor(Enum.Material.Water) end))
    assert(not pcall(function() t:SetMaterialColor(Enum.Material.Plastic,grass) end))
    assert(not pcall(function() t:SetMaterialColor(Enum.Material.Rock,{}) end))
    assert(t:GetMaterialColor(Enum.Material.Grass)==grass)
    t:FillBlock(Vector3.new(8,0,0),Vector3.new(4,4,4),Enum.Material.Grass)
    t:PasteRegion(snapshot,Vector3int16.new(3,0,0),true)
    local wc,wt=0,0
    t:GetPropertyChangedSignal("WaterColor"):Connect(function() wc=wc+1 end)
    t:GetPropertyChangedSignal("WaterTransparency"):Connect(function() wt=wt+1 end)
    t:FillRegion(Region3.new(Vector3.new(20,0,0),Vector3.new(24,4,4)),4,Enum.Material.Water)
    assert(t:CountCells()==6)
    t.WaterColor=Color3.fromRGB(10,20,30)
    t.WaterTransparency=.6;t.WaterTransparency=.6
    assert(t.WaterColor==Color3.fromRGB(10,20,30) and math.abs(t.WaterTransparency-.6)<.00001 and wc==1 and wt==1)
    assert(not pcall(function() t.WaterColor={} end) and not pcall(function() t.WaterTransparency=0/0 end) and wc==1 and wt==1)
    local regular=Instance.new("Part",workspace);regular:SetProperty("Material",Enum.Material.Water)
    assert(regular.Material~=Enum.Material.Water,"normal BasePart must not accept terrain-only water")
    regular:Destroy()
    t:FillBlock(CFrame.new(24,0,0),Vector3.new(4,4,4),Enum.Material.Water)
    t:FillBlock(CFrame.new(24,0,0),Vector3.new(4,4,4),Enum.Material.Rock)
    local water=t:CopyRegion(Region3int16.new(Vector3int16.new(5,0,0),Vector3int16.new(6,1,1)))
    water.Name="WaterSnapshot";water:SetProperty("Parent",game.ServerStorage)
    t:PasteRegion(water,Vector3int16.new(7,0,0),true)
    assert(t:CountCells()==8)
    print("LOCAL_TERRAIN_APPEARANCE_OK")
    ""","LOCAL_TERRAIN_APPEARANCE_OK");
var terrain=scene.Workspace.Children.Single(n=>n.Type=="Terrain");
var cells=terrain.Children.ToDictionary(n=>n.Name);
if(new[]{0,2,3}.Any(x=>cells[$"TerrainCell_{x}_0_0"].Color!="#14283C")||
    new[]{5,7}.Any(x=>cells[$"TerrainCell_{x}_0_0"].Material!="Water"||cells[$"TerrainCell_{x}_0_0"].Color!="#0A141E"||cells[$"TerrainCell_{x}_0_0"].CanCollide||
        cells[$"TerrainCell_{x}_0_0"].CanTouch||Math.Abs(cells[$"TerrainCell_{x}_0_0"].Transparency-.6f)>.0001)||
    !cells["TerrainCell_6_0_0"].CanCollide||!cells["TerrainCell_6_0_0"].CanTouch||cells["TerrainCell_6_0_0"].Transparency!=0)
    throw new Exception("Existing, new, pasted and repainted cells must reflect actual material appearance.");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local t=workspace.Terrain
    assert(t:GetMaterialColor(Enum.Material.Grass)==Color3.fromRGB(20,40,60) and t.WaterColor==Color3.fromRGB(10,20,30))
    assert(math.abs(t.WaterTransparency-.6)<.00001 and t:CountCells()==8)
    local snapshot=game.ServerStorage.Original
    t:Clear()
    t:SetMaterialColor(Enum.Material.Grass,Color3.fromRGB(11,22,33))
    t:PasteRegion(snapshot,Vector3int16.new(1,0,0),true)
    t:PasteRegion(game.ServerStorage.WaterSnapshot,Vector3int16.new(9,0,0),true)
    assert(t:CountCells()==3)
    print("LOCAL_TERRAIN_APPEARANCE_RELOAD_OK")
    ""","LOCAL_TERRAIN_APPEARANCE_RELOAD_OK");
var re=restored.Workspace.Children.Single(n=>n.Type=="Terrain");
if(re.Children.Single(n=>n.Name=="TerrainCell_1_0_0").Color!="#0B1621"||re.Children.Single(n=>n.Name=="TerrainCell_9_0_0").Material!="Water")
    throw new Exception("Snapshot material identity must use destination terrain color, not frozen appearance.");
var editor=TerrainEditorService.FillBlock(restored,[44,0,0],[4,4,4],"Grass");
var waterEditor=TerrainEditorService.FillBlock(restored,[48,0,0],[4,4,4],"Water");
if(editor.Count!=1||editor[0].Color!="#0B1621"||waterEditor.Count!=1||waterEditor[0].Color!="#0A141E"||waterEditor[0].CanCollide||Math.Abs(waterEditor[0].Transparency-.6f)>.0001)
    throw new Exception("Editor fill must share actual appearance semantics.");
Console.WriteLine("LOCAL_TERRAIN_APPEARANCE_EDITOR_OK");
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();var script=new GameScript{Source=source};scene.Scripts.Add(script);var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
    if(!logs.SequenceEqual([sentinel,$"{script.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}
