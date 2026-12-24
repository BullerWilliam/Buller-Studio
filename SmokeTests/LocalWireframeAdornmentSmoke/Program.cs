using System.Numerics;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Model",workspace); m.Name="Wireframes"
    local p=Instance.new("Part",m); p.Name="Target"
    local w=Instance.new("WireframeHandleAdornment",m); assert(w,"create wireframe"); w.Name="Wireframe"
    assert(w:IsA("HandleAdornment") and w.Scale==Vector3.new(1,1,1),"defaults")
    w.Adornee=p; w.Scale=Vector3.new(2,3,1); w.Color3=Color3.new(1,0,0); w.Thickness=2; w.Transparency=.25
    local points={Vector3.new(1,0,0),Vector3.new(2,0,0),Vector3.new(2,1,0),Vector3.new(3,1,0)}
    w:AddLine(Vector3.new(0,0,0),Vector3.new(1,0,0))
    w.Color3=Color3.new(0,1,0); w.Thickness=3; w.Transparency=.5
    w:AddLines(points)
    w.Color3=Color3.new(0,0,1); w.Thickness=4; w.Transparency=0
    w:AddPath({Vector3.new(0,0,0),Vector3.new(1,1,0),Vector3.new(1,0,0)},true)
    points[1]=Vector3.new(99,99,99)
    assert(not pcall(function() w:AddLines({Vector3.new(),Vector3.new(1,0,0),Vector3.new(2,0,0)}) end),"odd array reject")
    assert(not pcall(function() w:AddPath({Vector3.new(),false},true) end),"typed rejects")
    local copy=m:Clone(); copy.Name="WireframeCopy"; copy:SetProperty("Parent",workspace)
    assert(copy.Wireframe.Adornee==copy.Target and copy.Wireframe.Scale==w.Scale,"clone remap")
    copy.Wireframe:Clear(); copy.Wireframe:AddLine(Vector3.new(0,0,0),Vector3.new(0,0,2))
    copy.Target:Destroy(); assert(copy.Wireframe.Adornee==nil,"cleanup")
    local terrainLines=Instance.new("WireframeHandleAdornment",workspace)
    terrainLines.Adornee=workspace.Terrain
    assert(terrainLines.Adornee==workspace.Terrain,"terrain target")
    terrainLines:Destroy()
    print("LOCAL_WIREFRAME_ADORNMENT_OK")
    ""","LOCAL_WIREFRAME_ADORNMENT_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.Wireframes
    assert(m.Wireframe.Adornee==m.Target and m.Wireframe.Scale==Vector3.new(2,3,1) and m.Wireframe.Thickness==4,"reload")
    assert(workspace.WireframeCopy.Wireframe.Adornee==nil,"copy reload")
    print("LOCAL_WIREFRAME_ADORNMENT_RELOAD_OK")
    ""","LOCAL_WIREFRAME_ADORNMENT_RELOAD_OK");
var original=GameProjectStore.Flatten(restored).Single(n=>n.Name=="Wireframes");
var wire=original.Children.Single(n=>n.Name=="Wireframe");
var target=original.Children.Single(n=>n.Name=="Target");
target.Position=[0,0,0]; target.Rotation=[0,0,0];
var lines=LocalWireframeAdornmentGeometry.Create(wire,target);
if (lines.Length!=6 || lines[0].To!=new Vector3(2,0,0) || lines[0].R!=1 || lines[0].Thickness!=2 || lines[0].Opacity!=.75f ||
    lines[1].From!=new Vector3(2,0,0) || lines[1].G!=1 || lines[1].Thickness!=3 || lines[1].Opacity!=.5f ||
    lines[5].To!=Vector3.Zero || lines[5].B!=1 || lines[5].Thickness!=4)
    throw new Exception("World line geometry, style snapshots, closed path, or atomic invalid input mismatch.");
var copy=GameProjectStore.Flatten(restored).Single(n=>n.Name=="WireframeCopy").Children.Single(n=>n.Name=="Wireframe");
var copyLines=LocalWireframeAdornmentGeometry.Create(copy,null);
if (copyLines.Length!=1 || copyLines[0].To!=new Vector3(0,0,2)) throw new Exception("Cleared independent copy should draw in world coordinates.");
wire.LocalHandleAdornment!.Visible=false;
if (LocalWireframeAdornmentGeometry.Create(wire,target).Length!=0) throw new Exception("Invisible wireframe should not draw.");
Console.WriteLine("LOCAL_WIREFRAME_GEOMETRY_OK");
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
