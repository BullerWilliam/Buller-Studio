using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private string localSoundListenerType="Camera";
    private float[]? localSoundListenerFrame;
    private SceneNode? localSoundListenerObject;
    private Table? localSoundListenerTable;

    private void InstallLocalListenerTypeEnum(Table enums)
    {
        var values=new Table(script);
        foreach(var name in new[]{"Camera","CFrame","ObjectPosition","ObjectCFrame"}) values.Set(name,DynValue.NewString(name));
        values.ReadOnly=true;
        enums.Set("ListenerType",DynValue.NewTable(values));
    }

    private void ResetLocalSoundListener()
    {
        localSoundListenerType="Camera";
        localSoundListenerFrame=null;
        localSoundListenerObject=null;
        localSoundListenerTable=null;
    }

    private void InstallLocalSoundListener(SceneNode node,Table instance)
    {
        int Args(CallbackArguments args)
        {
            if(!IsLiveInstance(node,instance) || currentGameScript is not { } owner || !IsClientScriptContext(FindScriptNode(owner.Id))
                || !IsTaskOwnerActive(owner)) throw new ScriptRuntimeException("SoundService listener selection requires a live local client script.");
            return SearchArgumentIndex(instance,args);
        }
        instance.Set("GetListener",DynValue.NewCallback((_,args) =>
        {
            var i=Args(args);
            if(args.Count!=i) throw new ScriptRuntimeException("GetListener expects no arguments.");
            DynValue listener=DynValue.Nil;
            if(localSoundListenerType=="CFrame" && localSoundListenerFrame is { } frame) listener=MakeCFrame(frame);
            else if(localSoundListenerType is "ObjectPosition" or "ObjectCFrame" && LocalSoundListenerObjectIsLive())
                listener=DynValue.NewTable(localSoundListenerTable!);
            return DynValue.NewTuple(DynValue.NewString(localSoundListenerType),listener);
        }));
        instance.Set("SetListener",DynValue.NewCallback((_,args) =>
        {
            var i=Args(args);
            if(args.Count<i+1 || args.Count>i+2 || args[i].Type!=DataType.String
                || args[i].String is not ("Camera" or "CFrame" or "ObjectPosition" or "ObjectCFrame"))
                throw new ScriptRuntimeException("SetListener expects a listener type and its corresponding listener.");
            var type=args[i].String;
            var value=args.Count>i+1?args[i+1]:DynValue.Nil;
            float[]? frame=null;
            SceneNode? target=null;
            Table? targetTable=null;
            if(type=="Camera")
            {
                if(!value.IsNil()) throw new ScriptRuntimeException("Camera listener expects nil.");
            }
            else if(type=="CFrame")
            {
                if(!IsTypedValue(value,"CFrame") || !cframeComponents.TryGetValue(value.Table,out var components) || !CFrameDirection.IsRigid(components))
                    throw new ScriptRuntimeException("CFrame listener expects a finite rigid CFrame.");
                frame=components.ToArray();
            }
            else
            {
                target=ReadLiveInstance(value);
                if(target is null || !(SceneNodeTypes.IsBasePart(target) || SceneNodeTypes.IsAttachment(target)))
                    throw new ScriptRuntimeException("Object listener expects a live BasePart or Attachment.");
                targetTable=value.Table;
            }
            localSoundListenerType=type;
            localSoundListenerFrame=frame;
            localSoundListenerObject=target;
            localSoundListenerTable=targetTable;
            return DynValue.Nil;
        }));
    }

    private bool LocalSoundListenerObjectIsLive()=>localSoundListenerObject is { } target && localSoundListenerTable is { } table
        && IsLiveInstance(target,table);

    public float[]? GetLocalSoundListenerPosition()
    {
        if(localSoundListenerType=="Camera")
        {
            if(project.Workspace.Children.FirstOrDefault(child=>child.Type=="Camera") is not { } camera) return null;
            if(localRenderedCameraPose?.Invoke(camera) is { } view && IsFinite(view.Position)) return VectorArray(view.Position);
            return ValidLocalSoundPosition(camera.Position)?camera.Position[..3]:null;
        }
        if(localSoundListenerType=="CFrame") return localSoundListenerFrame is { } frame?frame[..3]:null;
        if(!LocalSoundListenerObjectIsLive())
        {
            localSoundListenerObject=null;
            localSoundListenerTable=null;
            return null;
        }
        var target=localSoundListenerObject!;
        if(!GameProjectStore.Flatten(project.Workspace.Children).Any(child=>ReferenceEquals(child,target))) return null;
        if(SceneNodeTypes.IsAttachment(target)) return TryGetAttachmentWorldFrame(target,out var world)&&ValidLocalSoundPosition(world)?world[..3]:null;
        return ValidLocalSoundPosition(target.Position)?target.Position[..3]:null;
    }

    private static bool ValidLocalSoundPosition(float[] position)=>position.Length>=3 && position.Take(3).All(float.IsFinite);
}
