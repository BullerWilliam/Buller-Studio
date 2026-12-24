using System.Numerics;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Model",workspace); m.Name="HandleHolder"
    local p=Instance.new("Part",m); p.Name="Target"; p.Size=Vector3.new(4,6,8)
    local h=Instance.new("Handles",m); assert(h,"create Handles"); h.Name="Resize"
    local a=Instance.new("ArcHandles",m); assert(a,"create ArcHandles"); a.Name="Arc"
    assert(h:IsA("HandlesBase") and a:IsA("PartAdornment") and not a:IsA("HandleAdornment") and not Instance.new("HandlesBase"),"hierarchy")
    h.Adornee=p; h.Faces=Faces.new(Enum.NormalId.Top,Enum.NormalId.Right); h.Style=Enum.HandlesStyle.Resize; h.Color3=Color3.new(.25,.5,.75)
    a.Adornee=p; a.Axes=Axes.new(Enum.Axis.X,Enum.Axis.Z); a.Transparency=.25
    assert(h.Faces.Top and h.Faces.Right and not h.Faces.Bottom and h.Style=="Resize" and h.Adornee==p,"faces")
    assert(a.Axes.X and a.Axes.Z and not a.Axes.Y and a.Axes.Left and a.Axes.Back and a.Adornee==p,"axes")
    assert(typeof(h.Faces)=="Faces" and typeof(a.Axes)=="Axes","typed values")
    local changes=0
    h:GetPropertyChangedSignal("Faces"):Connect(function() changes=changes+1 end)
    h.Faces=Faces.new(Enum.NormalId.Bottom); h.Faces=Faces.new(Enum.NormalId.Bottom)
    assert(changes==1 and h.Faces.Bottom and not h.Faces.Top,"dedupe")
    assert(not pcall(function() h.Faces=Axes.new(Enum.Axis.X) end) and not pcall(function() a.Axes=Faces.new(Enum.NormalId.Front) end) and not pcall(function() h.Style="bad" end),"typed rejects")
    local copy=m:Clone(); copy.Name="HandleCopy"; copy:SetProperty("Parent",workspace)
    assert(copy.Resize.Adornee==copy.Target and copy.Arc.Adornee==copy.Target,"clone remap")
    copy.Resize.Style=Enum.HandlesStyle.Movement; copy.Arc.Axes=Axes.new(Enum.Axis.Y)
    assert(h.Style=="Resize" and a.Axes.X,"independent clone")
    copy.Target:Destroy(); assert(copy.Resize.Adornee==nil and copy.Arc.Adornee==nil,"cleanup")
    print("LOCAL_PART_HANDLES_OK")
    ""","LOCAL_PART_HANDLES_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.HandleHolder
    assert(m.Resize.Faces.Bottom and m.Resize.Style=="Resize" and m.Resize.Adornee==m.Target and m.Arc.Axes.Z and m.Arc.Axes.X and not m.Arc.Axes.Y,"reload")
    assert(workspace.HandleCopy.Resize.Style=="Movement" and workspace.HandleCopy.Resize.Adornee==nil and workspace.HandleCopy.Arc.Axes.Y,"copy reload")
    print("LOCAL_PART_HANDLES_RELOAD_OK")
    ""","LOCAL_PART_HANDLES_RELOAD_OK");
var target=new SceneNode { Type="Part", Position=[10,20,30], Rotation=[0,90,0], Size=[4,6,8] };
var h=new SceneNode { Type="Handles", Adornee=target.Id, LocalHandleAdornment=new() { HandlesFaces=1, HandlesStyle="Movement" } };
if(!LocalPartHandlesGeometry.TryCreate(h,target,out var hp)||hp.Markers is not {Length:1} markers||markers[0].Face!="Right"||!markers[0].Arrow||
    Math.Abs(markers[0].Center.X-10)>.001f||markers[0].Center.Z>=28||markers[0].Tip.Z>=markers[0].Center.Z)
    throw new Exception("Movement arrow is not correctly rotated and offset.");
h.LocalHandleAdornment.HandlesStyle="Resize";
if(!LocalPartHandlesGeometry.TryCreate(h,target,out var resize)||resize.Markers[0].Arrow)throw new Exception("Resize marker mismatch.");
h.LocalHandleAdornment.HandlesFaces=0;
if(!LocalPartHandlesGeometry.TryCreate(h,target,out var none)||none.Markers.Length!=0)throw new Exception("Disabled faces should not draw.");
var arc=new SceneNode { Type="ArcHandles", Adornee=target.Id, LocalHandleAdornment=new() { ArcAxes=5, Transparency=.25f } };
if(!LocalPartHandlesGeometry.TryCreate(arc,target,out var ap)||ap.Arcs.Length!=96||ap.Opacity!=.75f||ap.Arcs.Count(v=>v.Axis=="X")!=48||ap.Arcs.Count(v=>v.Axis=="Z")!=48||
    ap.Arcs.Where(v=>v.Axis=="X").Any(v=>Math.Abs(v.From.Z-30)>.001f)||Vector3.Distance(ap.Arcs[0].From,ap.Arcs[47].To)>.001f)
    throw new Exception("Incorrect rotated enabled arc geometry.");
Console.WriteLine("LOCAL_PART_HANDLES_GEOMETRY_OK");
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
