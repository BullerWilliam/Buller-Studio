using System.Numerics;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene, """
    local holder=Instance.new("Model",workspace); holder.Name="Handles"
    local part=Instance.new("Part",holder); part.Name="Target"; part.Size=Vector3.new(4,6,8); part.Anchored=true
    local b=Instance.new("BoxHandleAdornment",holder); assert(b,"create BoxHandleAdornment"); b.Name="Box"
    local s=Instance.new("SphereHandleAdornment",holder); assert(s,"create SphereHandleAdornment"); s.Name="Sphere"
    assert(b:IsA("HandleAdornment") and b:IsA("PVAdornment") and b:IsA("GuiBase3d") and s:IsA("HandleAdornment") and not Instance.new("HandleAdornment"),"inheritance")
    b.Adornee=part; s.Adornee=part
    b.Size=Vector3.new(2,3,4); b.CFrame=CFrame.new(1,2,3)*CFrame.Angles(0,.25,0)
    b.SizeRelativeOffset=Vector3.new(0,1,-1)
    b.Color3=Color3.new(.25,.5,.75); b.Transparency=.25; b.Visible=true
    b.AlwaysOnTop=true; b.ZIndex=4; b.AdornCullingMode=Enum.AdornCullingMode.Never; b.DoubleSided=true; b.Shading=Enum.AdornShading.Shaded
    s.Radius=2.5; s.CFrame=CFrame.new(0,1,0); s.AdornCullingMode=Enum.AdornCullingMode.Automatic
    assert(b.Adornee==part and b.Size==Vector3.new(2,3,4) and b.CFrame.Position.X==1 and b.SizeRelativeOffset.Y==1 and b.Color3.G==.5 and b.Transparency==.25 and b.Visible,"box fields")
    assert(b.AlwaysOnTop and b.ZIndex==4 and b.AdornCullingMode=="Never" and b.DoubleSided and b.Shading=="Shaded","common metadata")
    assert(s.Adornee==part and s.Radius==2.5 and s.CFrame.Position.Y==1,"sphere fields")
    local changes=0
    s:GetPropertyChangedSignal("Radius"):Connect(function() changes=changes+1 end)
    s.Radius=3; s.Radius=3
    assert(changes==1 and s.Radius==3,"radius dedupe")
    assert(not pcall(function() b.Adornee=holder end) and not pcall(function() s.Radius=-1 end) and not pcall(function() b.Size=Vector3.new(-1,1,1) end) and not pcall(function() b.Shading="invalid" end),"typed property rejection")
    b.ZIndex=100; b.Transparency=2
    assert(b.ZIndex==10 and b.Transparency==1,"documented clamps")
    b.ZIndex=4; b.Transparency=.25
    local clone=holder:Clone(); clone.Name="HandlesCopy"; clone:SetProperty("Parent",workspace)
    assert(clone.Box.Adornee==clone.Target and clone.Sphere.Adornee==clone.Target,"clone reference remap")
    clone.Sphere.Radius=5
    assert(s.Radius==3 and clone.Sphere.Radius==5,"clone data independence")
    local clear=0
    clone.Box:GetPropertyChangedSignal("Adornee"):Connect(function() clear=clear+1 end)
    clone.Target:Destroy()
    assert(clone.Box.Adornee==nil and clone.Sphere.Adornee==nil and b.Adornee==part and clear==1,"target destruction")
    print("LOCAL_HANDLE_ADORNMENT_OK")
    ""","LOCAL_HANDLE_ADORNMENT_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local h=workspace.Handles
    assert(h.Box.Adornee==h.Target and h.Box.Size==Vector3.new(2,3,4) and h.Box.Color3.G==.5 and h.Box.AlwaysOnTop and h.Box.ZIndex==4 and h.Box.AdornCullingMode=="Never","restored box")
    assert(h.Sphere.Adornee==h.Target and h.Sphere.Radius==3 and workspace.HandlesCopy.Sphere.Radius==5 and workspace.HandlesCopy.Sphere.Adornee==nil,"restored sphere")
    print("LOCAL_HANDLE_ADORNMENT_RELOAD_OK")
    ""","LOCAL_HANDLE_ADORNMENT_RELOAD_OK");

var target=new SceneNode { Type="Part", Position=[10,20,30], Rotation=[0,90,0], Size=[4,6,8] };
var boxNode=new SceneNode { Type="BoxHandleAdornment", Adornee=target.Id, LocalHandleAdornment=new LocalHandleAdornmentData
{
    Frame=[1,2,3,1,0,0,0,1,0,0,0,1], SizeRelativeOffset=[0,1,-1], Size=[2,3,4], Color=[.25f,.5f,.75f], Transparency=.25f
} };
if (!LocalHandleAdornmentGeometry.TryCreate(boxNode,target,out var preview) || preview.Sphere || !preview.Size.SequenceEqual(new float[]{2,3,4}) ||
    Vector3.Distance(new(preview.WorldFrame[0],preview.WorldFrame[1],preview.WorldFrame[2]),new(9,25,29)) > .0001f || preview.Opacity != .75f)
    throw new Exception("Incorrect composed handle world frame, dimensions, or opacity.");
target.Position=[0,0,0]; target.Rotation=[0,0,0]; target.Size=[8,10,12];
if (!LocalHandleAdornmentGeometry.TryCreate(boxNode,target,out var moved) ||
    Vector3.Distance(new(moved.WorldFrame[0],moved.WorldFrame[1],moved.WorldFrame[2]),new(1,7,-3)) > .0001f)
    throw new Exception("Relative offset should follow target movement and resize.");
boxNode.LocalHandleAdornment.Visible=false;
if (LocalHandleAdornmentGeometry.TryCreate(boxNode,target,out _)) throw new Exception("Invisible geometry should not preview.");
var sphereNode=new SceneNode { Type="SphereHandleAdornment", Adornee=target.Id, LocalHandleAdornment=new LocalHandleAdornmentData { Radius=2.5f } };
if (!LocalHandleAdornmentGeometry.TryCreate(sphereNode,target,out var spherePreview) || !spherePreview.Sphere || spherePreview.Radius!=2.5f) throw new Exception("Sphere preview geometry mismatch.");
sphereNode.LocalHandleAdornment.Radius=0;
if (LocalHandleAdornmentGeometry.TryCreate(sphereNode,target,out _)) throw new Exception("Zero-radius geometry should not preview.");
Console.WriteLine("LOCAL_HANDLE_GEOMETRY_OK");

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
