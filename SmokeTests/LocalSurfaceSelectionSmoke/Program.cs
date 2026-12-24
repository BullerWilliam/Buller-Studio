using System.Numerics;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Model",workspace); m.Name="SurfaceHolder"
    local p=Instance.new("Part",m); p.Name="Target"; p.Size=Vector3.new(4,6,8)
    local s=Instance.new("SurfaceSelection",m); assert(s,"create SurfaceSelection"); s.Name="Surface"
    assert(s:IsA("PartAdornment") and s:IsA("GuiBase3d") and not s:IsA("HandleAdornment"),"inheritance")
    s.Adornee=p; s.TargetSurface=Enum.NormalId.Top; s.Color3=Color3.new(.25,.5,.75); s.Transparency=.25; s.Visible=true
    assert(s.Adornee==p and s.TargetSurface=="Top" and s.Color3.G==.5 and s.Transparency==.25 and s.Visible,"typed fields")
    local changes=0
    s:GetPropertyChangedSignal("TargetSurface"):Connect(function() changes=changes+1 end)
    s.TargetSurface=Enum.NormalId.Front; s.TargetSurface=Enum.NormalId.Front
    assert(changes==1 and s.TargetSurface=="Front","dedupe")
    assert(not pcall(function() s.TargetSurface="invalid" end) and not pcall(function() s.Adornee=m end),"typed rejects")
    local c=m:Clone(); c.Name="SurfaceCopy"; c:SetProperty("Parent",workspace)
    assert(c.Surface.Adornee==c.Target,"clone remap")
    c.Surface.TargetSurface=Enum.NormalId.Back; c.Surface.Visible=false
    assert(s.Visible and s.TargetSurface=="Front","independent clone")
    c.Target:Destroy(); assert(c.Surface.Adornee==nil,"cleanup")
    print("LOCAL_SURFACE_SELECTION_OK")
    ""","LOCAL_SURFACE_SELECTION_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.SurfaceHolder; local s=m.Surface
    assert(s.Adornee==m.Target and s.TargetSurface=="Front" and s.Color3.G==.5 and s.Transparency==.25 and s.Visible,"reload")
    assert(workspace.SurfaceCopy.Surface.Adornee==nil and workspace.SurfaceCopy.Surface.TargetSurface=="Back" and not workspace.SurfaceCopy.Surface.Visible,"copy reload")
    print("LOCAL_SURFACE_SELECTION_RELOAD_OK")
    ""","LOCAL_SURFACE_SELECTION_RELOAD_OK");
var target=new SceneNode { Type="Part", Position=[10,20,30], Rotation=[0,90,0], Size=[4,6,8] };
var surface=new SceneNode { Type="SurfaceSelection", Adornee=target.Id, LocalHandleAdornment=new() { Transparency=.25f } };
var normals=new[]{Vector3.UnitX,Vector3.UnitY,Vector3.UnitZ,-Vector3.UnitX,-Vector3.UnitY,-Vector3.UnitZ};
for (int i=0;i<normals.Length;i++)
{
    surface.LocalHandleAdornment.TargetSurface=LocalHandleAdornmentData.TargetSurfaces[i];
    if (!LocalHandleAdornmentGeometry.TryCreate(surface,target,out var p) || p.RadialTriangles is not { Length:6 } points || p.Opacity!=.75f ||
        p.WorldFrame[0]!=10 || p.WorldFrame[1]!=20 || p.WorldFrame[2]!=30 ||
        points.Any(v=>Vector3.Dot(v,normals[i])<=Vector3.Dot(Vector3.Abs(normals[i]),new Vector3(4,6,8))/2) ||
        Vector3.Dot(Vector3.Cross(points[1]-points[0],points[2]-points[0]),normals[i])<=0)
        throw new Exception("Incorrect oriented surface for "+surface.LocalHandleAdornment.TargetSurface);
}
surface.LocalHandleAdornment.Visible=false;
if(LocalHandleAdornmentGeometry.TryCreate(surface,target,out _))throw new Exception("Invisible surface must not preview.");
Console.WriteLine("LOCAL_SURFACE_SELECTION_GEOMETRY_OK");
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
