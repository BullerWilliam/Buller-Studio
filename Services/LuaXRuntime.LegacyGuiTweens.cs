using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLegacyGuiTweenMember(SceneNode target,string name)=>
        (target.Type is "Frame" or "CanvasGroup" or "UICanvasGroup" or "ScrollingFrame" or "ViewportFrame" or "VideoFrame"
            or "ImageLabel" or "ImageButton" or "TextLabel" or "TextButton" or "TextBox" or "TextChannelWindow" or "InputActionLabel")
        && name is "TweenPosition" or "TweenSize" or "TweenSizeAndPosition";

    private void InstallLegacyGuiTweenStatusEnum(Table enums)
    {
        var table=new Table(script);
        foreach(var name in new[]{"Canceled","Completed"}) table.Set(name,DynValue.NewString(name));
        table.ReadOnly=true;
        enums.Set("TweenStatus",DynValue.NewTable(table));
    }

    private void InstallLegacyGuiTweens(SceneNode target,Table instance)
    {
        instance.Set("TweenPosition",DynValue.NewCallback((_,args)=>StartLegacyGuiTween(target,instance,args,["Position"])));
        instance.Set("TweenSize",DynValue.NewCallback((_,args)=>StartLegacyGuiTween(target,instance,args,["Size"])));
        instance.Set("TweenSizeAndPosition",DynValue.NewCallback((_,args)=>StartLegacyGuiTween(target,instance,args,["Size","Position"])));
    }

    private DynValue StartLegacyGuiTween(SceneNode target,Table instance,CallbackArguments args,string[] properties)
    {
        if(!IsLiveInstance(target,instance) || !IsGuiObject(target) || currentGameScript is not { } owner || !IsTaskOwnerActive(owner))
            return DynValue.False;
        var index=GetInstanceMethodArgumentIndex(target,args);
        if(args.Count<index+properties.Length || args.Count>index+properties.Length+5)
            throw new ScriptRuntimeException("Invalid legacy GUI tween arguments.");
        var goals=new Dictionary<string,DynValue>(StringComparer.Ordinal);
        foreach(var property in properties)
        {
            var value=args[index++];
            if(!IsTypedValue(value,"UDim2") || !TryReadUDim2(value,out var scale,out var offset))
                throw new ScriptRuntimeException("GUI tween goals must be finite UDim2 values.");
            goals[property]=CreateUDim2Value(scale,offset);
        }
        var direction="Out";
        var style="Quad";
        var time=1f;
        var replace=false;
        var callback=DynValue.Nil;
        if(args.Count>index && args[index].Type!=DataType.Nil)
        {
            if(args[index].Type!=DataType.String || !IsPoseEasingDirection(args[index].String))
                throw new ScriptRuntimeException("Invalid GUI tween easing direction.");
            direction=args[index].String;
        }
        index++;
        if(args.Count>index && args[index].Type!=DataType.Nil)
        {
            if(args[index].Type!=DataType.String || !IsPoseEasingStyle(args[index].String))
                throw new ScriptRuntimeException("Invalid GUI tween easing style.");
            style=args[index].String;
        }
        index++;
        if(args.Count>index && args[index].Type!=DataType.Nil)
        {
            if(args[index].Type!=DataType.Number || !double.IsFinite(args[index].Number) || args[index].Number<0 || args[index].Number>86400)
                throw new ScriptRuntimeException("Invalid GUI tween duration.");
            time=(float)args[index].Number;
        }
        index++;
        if(args.Count>index && args[index].Type!=DataType.Nil)
        {
            if(args[index].Type!=DataType.Boolean) throw new ScriptRuntimeException("GUI tween override must be a boolean.");
            replace=args[index].Boolean;
        }
        index++;
        if(args.Count>index && args[index].Type!=DataType.Nil)
        {
            if(args[index].Type!=DataType.Function) throw new ScriptRuntimeException("GUI tween callback must be a function.");
            callback=args[index];
        }

        SynchronizeInstances();
        if(!IsLiveInstance(target,instance) || !IsTaskOwnerActive(owner)) return DynValue.False;
        if(!replace && activeTweens.Any(tween=>tween.Target.Id==target.Id && (tween.Playing || tween.PlaybackState=="Paused")
            && tween.Goals.Keys.Intersect(goals.Keys,StringComparer.OrdinalIgnoreCase).Any()))
            return DynValue.False;
        var state=new TweenState(target,new TweenInfoData(time,style,direction,0,false,0),goals,owner,new Table(script))
        {
            LegacyCompletion=callback
        };
        PlayTween(state);
        return DynValue.NewBoolean(state.Playing);
    }

    private void QueueLegacyGuiTweenCompletion(TweenState state,string playbackState)
    {
        var callback=state.LegacyCompletion;
        state.LegacyCompletion=DynValue.Nil;
        if(callback.Type!=DataType.Function || !IsTaskOwnerActive(state.Owner)) return;
        var status=DynValue.NewString(playbackState=="Completed"?"Completed":"Canceled");
        scheduledTasks.Add(new ScheduledTask(state.Owner,script.CreateCoroutine(callback),[status],0,true));
    }
}
