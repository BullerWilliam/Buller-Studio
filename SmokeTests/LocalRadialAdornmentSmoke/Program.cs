using System.Numerics;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Model",workspace); m.Name="Radials"
    local p=Instance.new("Part",m); p.Name="Target"
    local c=Instance.new("CylinderHandleAdornment",m); assert(c,"create cylinder"); c.Name="Cylinder"
    local n=Instance.new("ConeHandleAdornment",m); assert(n,"create cone"); n.Name="Cone"
    assert(c:IsA("HandleAdornment") and n:IsA("PVAdornment"),"inheritance")
    c.Adornee=p; n.Adornee=p
    c.Height=4; c.Radius=3; c.InnerRadius=1; c.Angle=90
    n.Height=6; n.Radius=2; n.Hollow=true
    assert(c.Height==4 and c.Radius==3 and c.InnerRadius==1 and c.Angle==90 and n.Height==6 and n.Radius==2 and n.Hollow,"typed fields")
    local changes=0
    c:GetPropertyChangedSignal("Angle"):Connect(function() changes=changes+1 end)
    c.Angle=120; c.Angle=120
    assert(changes==1 and c.Angle==120,"dedupe")
    assert(not pcall(function() c.Height=-1 end) and not pcall(function() c.InnerRadius=-1 end) and not pcall(function() n.Hollow=1 end),"validation")
    local copy=m:Clone(); copy.Name="RadialCopy"; copy:SetProperty("Parent",workspace)
    assert(copy.Cylinder.Adornee==copy.Target and copy.Cone.Adornee==copy.Target,"remap")
    copy.Cylinder.InnerRadius=2; copy.Cone.Hollow=false
    assert(c.InnerRadius==1 and n.Hollow and copy.Cylinder.InnerRadius==2 and not copy.Cone.Hollow,"clone")
    copy.Target:Destroy()
    assert(copy.Cylinder.Adornee==nil and copy.Cone.Adornee==nil,"cleanup")
    print("LOCAL_RADIAL_ADORNMENT_OK")
    ""","LOCAL_RADIAL_ADORNMENT_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local r=workspace.Radials
    assert(r.Cylinder.Height==4 and r.Cylinder.Radius==3 and r.Cylinder.InnerRadius==1 and r.Cylinder.Angle==120 and r.Cylinder.Adornee==r.Target,"cylinder reload")
    assert(r.Cone.Height==6 and r.Cone.Radius==2 and r.Cone.Hollow and r.Cone.Adornee==r.Target,"cone reload")
    assert(workspace.RadialCopy.Cylinder.InnerRadius==2 and workspace.RadialCopy.Cone.Adornee==nil and not workspace.RadialCopy.Cone.Hollow,"independent reload")
    print("LOCAL_RADIAL_ADORNMENT_RELOAD_OK")
    ""","LOCAL_RADIAL_ADORNMENT_RELOAD_OK");
var target=new SceneNode { Type="Part", Position=[0,0,0], Size=[4,6,8] };
var cyl=new SceneNode { Type="CylinderHandleAdornment", Adornee=target.Id, LocalHandleAdornment=new() { Height=4, Radius=3, InnerRadius=1, Angle=90 } };
if (!LocalHandleAdornmentGeometry.TryCreate(cyl,target,out var sector) || sector.RadialTriangles is not { Length: 204 } vertices ||
    vertices.Any(v=>v.X < -.0001f || v.Y < -.0001f || Math.Abs(v.Z)!=2 || Math.Abs(v.X*v.X+v.Y*v.Y-1)>.0001f && Math.Abs(v.X*v.X+v.Y*v.Y-9)>.0001f))
    throw new Exception("Incorrect quarter hollow cylinder mesh.");
cyl.LocalHandleAdornment.Angle=360;
if (!LocalHandleAdornmentGeometry.TryCreate(cyl,target,out var full) || full.RadialTriangles?.Length!=768) throw new Exception("Full cylinder mesh mismatch.");
cyl.LocalHandleAdornment.InnerRadius=3;
if (LocalHandleAdornmentGeometry.TryCreate(cyl,target,out _)) throw new Exception("Zero wall should not draw.");
var cone=new SceneNode { Type="ConeHandleAdornment", Adornee=target.Id, LocalHandleAdornment=new() { Height=6, Radius=2, Hollow=true } };
if (!LocalHandleAdornmentGeometry.TryCreate(cone,target,out var hollow) || hollow.RadialTriangles?.Length!=96) throw new Exception("Hollow cone mismatch.");
cone.LocalHandleAdornment.Hollow=false;
if (!LocalHandleAdornmentGeometry.TryCreate(cone,target,out var solid) || solid.RadialTriangles?.Length!=192) throw new Exception("Capped cone mismatch.");
Console.WriteLine("LOCAL_RADIAL_GEOMETRY_OK");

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
