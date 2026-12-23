using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local rig=Instance.new("Model",workspace); rig.Name="Rig"
    local m=Instance.new("CharacterMesh",rig)
    assert(m and m.Parent==rig,"create CharacterMesh")
    assert(m:IsA("CharacterAppearance"),"CharacterAppearance inheritance")
    assert(m.MeshId==0 and m.MeshContent==Content.none,"empty asset defaults")
    assert(typeof(Content.fromAssetId(123))=="Content","Content typing")
    assert(Content.fromAssetId(123)==Content.fromUri("rbxassetid://123"),"content equality")
    local changedId, changedContent=0,0
    m:GetPropertyChangedSignal("MeshId"):Connect(function() changedId=changedId+1 end)
    m:GetPropertyChangedSignal("MeshContent"):Connect(function() changedContent=changedContent+1 end)
    m.MeshId=16777217
    assert(m.MeshContent.Uri=="rbxassetid://16777217" and m.MeshContent.SourceType==Enum.ContentSourceType.Uri and m.MeshContent.Object==nil,"ID alias")
    m.MeshContent=Content.fromAssetId(16777217)
    assert(changedId==1 and changedContent==1,"alias no duplicate change")
    m.MeshContent=Content.fromUri("rbxassetid://99999")
    assert(m.MeshId==99999 and changedId==2 and changedContent==2,"content alias")
    m.BaseTextureId=34567890
    m.OverlayTextureContent=Content.fromAssetId(76543210)
    m.BodyPart=Enum.BodyPart.RightArm
    assert(m.OverlayTextureId==76543210 and m.BaseTextureContent.Uri=="rbxassetid://34567890" and m.BodyPart==Enum.BodyPart.RightArm,"all aliases")
    assert(not pcall(function() m.MeshId=1.5 end),"reject fractional ID")
    assert(not pcall(function() m.MeshContent={} end),"reject fake content")
    assert(not pcall(function() m.BodyPart="invalid" end),"reject enum")
    assert(not pcall(function() m.MeshContent.Uri="fake" end),"immutable content")
    local c=rig:Clone(); c.Name="Clone"; c.Parent=workspace
    c.CharacterMesh.MeshContent=Content.none
    assert(c.CharacterMesh.MeshId==0 and c.CharacterMesh.MeshContent==Content.none and m.MeshId==99999,"clone independence")
    print("CHARACTER_MESH_OK")
    """, "CHARACTER_MESH_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local m=workspace.Rig.CharacterMesh
    assert(m.MeshId==99999 and m.BaseTextureId==34567890 and m.OverlayTextureContent.Uri=="rbxassetid://76543210" and m.BodyPart==Enum.BodyPart.RightArm,"restored appearance")
    assert(workspace.Clone.CharacterMesh.MeshContent==Content.none,"restored clone")
    print("CHARACTER_MESH_RELOAD_OK")
    """, "CHARACTER_MESH_RELOAD_OK");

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
