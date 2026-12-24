using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalViewportCameraProperty(SceneNode node,string name)=>node.Type=="ViewportCamera"
        &&name.ToLowerInvariant() is "cframe" or "fieldofview" or "viewportsize"
        ||node.Type=="ViewportFrame"&&name.Equals("CurrentCamera",StringComparison.OrdinalIgnoreCase);

    private DynValue GetLocalViewportCameraProperty(SceneNode node,string name)=>name.ToLowerInvariant() switch
    {
        "cframe"=>TryReadLiveAttachmentFrame(node,out var frame)?MakeCFrame(frame):DynValue.Nil,
        "fieldofview"=>DynValue.NewNumber(node.FieldOfView),
        "viewportsize"=>Vector2Value([1,1]),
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
