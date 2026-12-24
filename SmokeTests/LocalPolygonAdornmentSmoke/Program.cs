using System.Numerics;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Model",workspace); m.Name="Polygons"
    local t=Instance.new("Part",m); t.Name="Target"
    local p=Instance.new("PyramidHandleAdornment",m); assert(p,"create pyramid"); p.Name="Pyramid"
    local l=Instance.new("LineHandleAdornment",m); assert(l,"create line"); l.Name="Line"
    assert(p:IsA("HandleAdornment") and l:IsA("PVAdornment"),"inheritance")
    assert(p.Sides==4,"documented default")
    p.Adornee=t; l.Adornee=t
    p.Height=4; p.Size=3; p.Sides=6; p.DoubleSided=true; p.Shading=Enum.AdornShading.Shaded
    l.Length=5; l.Thickness=2.5; l.CFrame=CFrame.new(1,2,3)
    assert(p.Height==4 and p.Size==3 and p.Sides==6 and p.DoubleSided and p.Shading=="Shaded","pyramid")
    assert(l.Length==5 and l.Thickness==2.5 and l.CFrame.Position.X==1,"line")
    local changes=0
    p:GetPropertyChangedSignal("Size"):Connect(function() changes=changes+1 end)
    p.Size=4; p.Size=4
    assert(changes==1 and p.Size==4,"dedupe")
    p.Sides=50; assert(p.Sides==32,"upper")
    p.Sides=1; assert(p.Sides==3,"lower")
    assert(not pcall(function() p.Size=Vector3.new(1,1,1) end) and not pcall(function() l.Length=-1 end) and not pcall(function() l.Thickness=0/0 end),"typed rejects")
    local c=m:Clone(); c.Name="PolygonCopy"; c:SetProperty("Parent",workspace)
    assert(c.Pyramid.Adornee==c.Target and c.Line.Adornee==c.Target,"clone remap")
    c.Pyramid.Size=9; c.Line.Thickness=1
    assert(p.Size==4 and l.Thickness==2.5,"clone independent")
    c.Target:Destroy(); assert(c.Pyramid.Adornee==nil and c.Line.Adornee==nil,"cleanup")
    print("LOCAL_POLYGON_ADORNMENT_OK")
    ""","LOCAL_POLYGON_ADORNMENT_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.Polygons
    assert(m.Pyramid.Size==4 and m.Pyramid.Sides==3 and m.Pyramid.Height==4 and m.Pyramid.Adornee==m.Target,"pyramid reload")
    assert(m.Line.Length==5 and m.Line.Thickness==2.5 and m.Line.Adornee==m.Target and workspace.PolygonCopy.Line.Adornee==nil,"line reload")
    print("LOCAL_POLYGON_ADORNMENT_RELOAD_OK")
    ""","LOCAL_POLYGON_ADORNMENT_RELOAD_OK");
var target=new SceneNode { Type="Part", Position=[1,2,3], Size=[2,2,2] };
var pyramid=new SceneNode { Type="PyramidHandleAdornment", Adornee=target.Id, LocalHandleAdornment=new() { Height=4, PyramidSize=2, Sides=4 } };
if (!LocalHandleAdornmentGeometry.TryCreate(pyramid,target,out var p) || p.RadialTriangles is not { Length: 24 } tris ||
    !tris.Any(v=>v==new Vector3(0,0,-2)) || tris.Count(v=>Math.Abs(v.X)>.999f && Math.Abs(v.Y)>.999f && v.Z==2)!=16)
    throw new Exception("Square pyramid mesh mismatch.");
pyramid.LocalHandleAdornment.Sides=6;
if (!LocalHandleAdornmentGeometry.TryCreate(pyramid,target,out var hex) || hex.RadialTriangles?.Length!=36) throw new Exception("Hex pyramid mesh mismatch.");
var line=new SceneNode { Type="LineHandleAdornment", Adornee=target.Id, LocalHandleAdornment=new() { Length=5, Thickness=2.5f, SizeRelativeOffset=[0,1,0] } };
if (!LocalHandleAdornmentGeometry.TryCreate(line,target,out var l) || l.LineEnd!=new Vector3(0,0,-5) || l.LineThickness!=2.5f || l.WorldFrame[1]!=3)
    throw new Exception("Line origin, extent, or pixel thickness mismatch.");
line.LocalHandleAdornment.Thickness=0;
if (LocalHandleAdornmentGeometry.TryCreate(line,target,out _)) throw new Exception("Zero thickness should not draw.");
Console.WriteLine("LOCAL_POLYGON_GEOMETRY_OK");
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
