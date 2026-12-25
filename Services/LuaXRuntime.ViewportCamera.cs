using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const double ConfiguredLocalCameraNearPlane = .01;
    private readonly Dictionary<string,double> localMainCameraNearPlanes = new(StringComparer.Ordinal);
    private Func<SceneNode,double?>? localNearPlaneProvider;

    public void SetLocalNearPlaneProvider(Func<SceneNode,double?>? provider)=>localNearPlaneProvider=provider;

    private double GetLocalCameraNearPlaneZ(SceneNode node)=>
        -(localMainCameraNearPlanes.TryGetValue(node.Id,out var distance)?distance:ConfiguredLocalCameraNearPlane);

    private void PollLocalCameraNearPlane(bool emit=true)
    {
        var camera=project.Workspace.Children.FirstOrDefault(child=>child.Type=="Camera");
        if(camera is null||!instances.TryGetValue(camera.Id,out var instance)||!IsLiveInstance(camera,instance)||
            localNearPlaneProvider?.Invoke(camera) is not {} distance||!double.IsFinite(distance)||distance<=0||distance>float.MaxValue) return;
        if(GetLocalCameraNearPlaneZ(camera)==-distance)return;
        localMainCameraNearPlanes[camera.Id]=distance;
        if(emit)NotifyPropertyChanged(camera,"NearPlaneZ",DynValue.NewNumber(-distance));
    }

    private readonly Dictionary<string,Vector2> localMainCameraViewportSizes = new(StringComparer.Ordinal);
    private Func<SceneNode,(double Width,double Height,double Dpi)?>? localViewportSizeProvider;

    public void SetLocalViewportSizeProvider(Func<SceneNode,(double Width,double Height,double Dpi)?>? provider) =>
        localViewportSizeProvider=provider;

    private Vector2 GetLocalCameraViewportSize(SceneNode node) =>
        node.Type=="Camera" && localMainCameraViewportSizes.TryGetValue(node.Id,out var size) ? size : Vector2.One;

    private void PollLocalCameraViewportSize(bool emit=true)
    {
        var camera=project.Workspace.Children.FirstOrDefault(child=>child.Type=="Camera");
        if(camera is null || !instances.TryGetValue(camera.Id,out var instance) || !IsLiveInstance(camera,instance) ||
            localViewportSizeProvider?.Invoke(camera) is not {} sample || !double.IsFinite(sample.Dpi) || sample.Dpi<=0 ||
            !double.IsFinite(sample.Width) || !double.IsFinite(sample.Height) || sample.Width<=0 || sample.Height<=0) return;
        var width=sample.Width/sample.Dpi; var height=sample.Height/sample.Dpi;
        if(!double.IsFinite(width)||!double.IsFinite(height)||width>float.MaxValue||height>float.MaxValue) return;
        var next=new Vector2((float)width,(float)height);
        if(next.X<=0||next.Y<=0||GetLocalCameraViewportSize(camera)==next)return;
        localMainCameraViewportSizes[camera.Id]=next;
        if(emit)NotifyPropertyChanged(camera,"ViewportSize",Vector2Value([next.X,next.Y]));
    }

    private static bool IsLocalViewportCameraProperty(SceneNode node,string name)=>node.Type=="ViewportCamera"
        &&name.ToLowerInvariant() is "cframe" or "fieldofview" or "viewportsize"
        ||node.Type=="Camera"&&(name.Equals("ViewportSize",StringComparison.OrdinalIgnoreCase)||name.Equals("NearPlaneZ",StringComparison.OrdinalIgnoreCase)||name.Equals("CFrame",StringComparison.OrdinalIgnoreCase))
        ||node.Type=="ViewportFrame"&&name.Equals("CurrentCamera",StringComparison.OrdinalIgnoreCase);

    private DynValue GetLocalViewportCameraProperty(SceneNode node,string name)=>name.ToLowerInvariant() switch
    {
        "cframe"=>node.Type=="Camera"?GetLocalMainCameraCFrame(node):TryReadLiveAttachmentFrame(node,out var frame)?MakeCFrame(frame):DynValue.Nil,
        "fieldofview"=>DynValue.NewNumber(node.FieldOfView),
        "viewportsize"=>Vector2Value([GetLocalCameraViewportSize(node).X,GetLocalCameraViewportSize(node).Y]),
        "nearplanez"=>DynValue.NewNumber(GetLocalCameraNearPlaneZ(node)),
        "currentcamera"=>GetObjectValueReference(node.ViewportCurrentCameraId),
        _=>DynValue.Nil
    };

    private DynValue SetLocalViewportCameraProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))return DynValue.Nil;
        switch(name.ToLowerInvariant())
        {
            case "currentcamera":
                var camera=value.Type==DataType.Nil?null:ReadLiveInstance(value);
                if(value.Type!=DataType.Nil&&camera?.Type is not ("Camera" or "ViewportCamera"))throw new ScriptRuntimeException("CurrentCamera expects a live Camera or nil.");
                var id=camera?.Id??string.Empty;
                if(id!=node.ViewportCurrentCameraId)
                {
                    node.ViewportCurrentCameraId=id;
                    NotifyPropertyChanged(node,"CurrentCamera",GetObjectValueReference(id));
                }
                break;
            case "viewportsize":throw new ScriptRuntimeException("ViewportSize is read-only.");
            case "nearplanez":throw new ScriptRuntimeException("NearPlaneZ is read-only.");
            case "fieldofview":
                if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("Expected finite FieldOfView.");
                float fov=(float)Math.Clamp(value.Number,1,120);
                if(fov!=node.FieldOfView){node.FieldOfView=fov;NotifyPropertyChanged(node,"FieldOfView",DynValue.NewNumber(fov));}
                break;
            case "cframe":
                if(!IsTypedValue(value,"CFrame")||!cframeComponents.TryGetValue(value.Table,out var target)||!CFrameDirection.IsRigid(target)||
                    target.Take(3).Any(n=>Math.Abs(n)>1000000))throw new ScriptRuntimeException("Expected finite rigid CFrame.");
                var position=target[..3];var rotation=PivotToMath.Degrees(target);
                if(!InstancePivotMath.TryFrame(position,rotation,out var recomposed)||target.Zip(recomposed,(a,b)=>Math.Abs(a-b)).Any(d=>d>.00002))
                    throw new ScriptRuntimeException("Invalid local camera transform.");
                if(node.Type=="Camera")
                {
                    SynchronizeInstances();
                    if(!IsLiveInstance(node,instance)||node.CameraMode!="Custom")throw new ScriptRuntimeException("Local Camera CFrame writes require Custom mode.");
                    if(InstancePivotMath.TryFrame(node.Position,node.Rotation,out var previous)&&previous.SequenceEqual(target))return DynValue.Nil;
                }
                bool moved=!node.Position.SequenceEqual(position),turned=!node.Rotation.SequenceEqual(rotation);
                node.Position=position;node.Rotation=rotation;
                instance.Set("Position",VectorValue(position));instance.Set("Rotation",VectorValue(rotation));
                if(moved)NotifyPropertyChanged(node,"Position",VectorValue(position));
                if(turned)NotifyPropertyChanged(node,"Rotation",VectorValue(rotation));
                if(moved||turned)NotifyPropertyChanged(node,"CFrame",MakeCFrame(recomposed));
                break;
        }
        return DynValue.Nil;
    }

    private void InstallLocalViewportCamera(SceneNode node,Table instance)
    {
        RegisterLocalCameraZoomToExtents(node, instance);
        instance.Set("GetRenderCFrame",DynValue.NewCallback((_,args)=>
        {
            if(args.Count!=SearchArgumentIndex(instance,args)||!TryReadLiveAttachmentFrame(node,out var frame))
                throw new ScriptRuntimeException("Expected a live ViewportCamera.");
            return MakeCFrame(frame);
        }));
        instance.Set("WorldToViewportPoint",DynValue.NewCallback((_,args)=>
        {
            int i=SearchArgumentIndex(instance,args);
            if(args.Count!=i+1||!TryReadVector3(args[i],out var world)||!TryReadLiveAttachmentFrame(node,out var frame)||
                !LocalViewportCameraMath.TryProject(frame,node.FieldOfView,world,out var point,out bool visible))
                throw new ScriptRuntimeException("Invalid local viewport projection.");
            return DynValue.NewTuple(VectorValue(VectorArray(point)),DynValue.NewBoolean(visible));
        }));
    }
}
