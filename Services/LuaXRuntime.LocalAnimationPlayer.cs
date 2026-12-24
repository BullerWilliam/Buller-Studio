using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private LocalAnimationPlayback AnimationPlayerState(SceneNode node,bool automatic=false,bool retry=false)
    {
        var config=node.LocalAnimationPlayer??new();
        var state=node.LocalAnimationPlayback;
        if(state is null||state.Uri!=config.Uri||retry&&state.Clip is null)
        {
            state=new LocalAnimationPlayback{Uri=config.Uri,ClientClipScope=LocalAnimatedImageClientScope()};
            var used=KnownNodes().Where(n=>n.Id!=node.Id).Sum(n=>n.LocalAnimationPlayback?.SourceClip?.ByteSize??0);
            if(used<LocalGifAnimation.MaxTotalBytes&&LocalGifAnimation.ResolveRegisteredAsset(project,config.Uri) is {} asset&&
               LocalGifAnimation.Load(project,config.Uri) is {} clip&&used+clip.ByteSize<=LocalGifAnimation.MaxTotalBytes)
            {
                state.SourceClip=clip;state.SourceAsset=asset;
                state.Clip=EffectiveLocalGifClip(asset,state.ClientClipScope,"Default",clip,out var ignoredFrames);
            }
            node.LocalAnimationPlayback=state;
        }
        if(automatic&&config.AutoPlay&&node.Enabled&&!state.Started&&state.Clip is not null&&IsAttached(node)&&FindParentNode(node)?.Type=="ImageLabel")
        {
            StartAnimationPlayback(node,state);
            NotifyPropertyChanged(node,"IsPlaying",DynValue.True);
            RefreshAnimatedParent(node);
        }
        return state;
    }
    private void StartAnimationPlayback(SceneNode node,LocalAnimationPlayback state)
    {
        if(state.Clip is null||!node.Enabled)return;
        if(state.Restart)
        {
            state.Time=(node.LocalAnimationPlayer?.Speed??1)<0?state.Clip.Duration:0;
            state.Restart=false;
        }
        state.Playing=true;state.Started=true;
    }
    private void RefreshAnimatedParent(SceneNode node)
    {
        if(FindParentNode(node) is {Type:"ImageLabel"} parent&&IsAttached(parent))
            propertyChanged?.Invoke(parent,"LocalAnimationFrame",DynValue.Nil);
    }
    private DynValue GetAnimationPlayerProperty(SceneNode node,string property)
    {
        var data=node.LocalAnimationPlayer??new();
        return property switch
        {
            "AnimationContent"=>MakeUriContent(data.Uri),
            "AutoPlay"=>DynValue.NewBoolean(data.AutoPlay),
            "Enabled"=>DynValue.NewBoolean(node.Enabled),
            "Loop"=>DynValue.NewBoolean(data.Loop),
            "Speed"=>DynValue.NewNumber(data.Speed),
            "IsPlaying"=>DynValue.NewBoolean(node.LocalAnimationPlayback?.Playing==true),
            _=>DynValue.NewNumber(node.LocalAnimationPlayback?.Time??0)
        };
    }
    private DynValue SetAnimationPlayerProperty(SceneNode node,string property,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var table)||!IsLiveInstance(node,table))throw new ScriptRuntimeException("The AnimationPlayer is no longer live.");
        var data=node.LocalAnimationPlayer??=new();
        if(property=="IsPlaying")throw new ScriptRuntimeException("IsPlaying is read-only. Use Play or Pause.");
        if(property=="AnimationContent")
        {
            if(value.Type!=DataType.Table||!uriContents.TryGetValue(value.Table,out var content))throw new ScriptRuntimeException("Expected URI or empty Content.");
            if(data.Uri==content.Uri)return DynValue.Nil;
            var was=node.LocalAnimationPlayback?.Playing==true;
            data.Uri=content.Uri;node.LocalAnimationPlayback=null;
            NotifyPropertyChanged(node,property,MakeUriContent(data.Uri));
            if(was)NotifyPropertyChanged(node,"IsPlaying",DynValue.False);
            AnimationPlayerState(node,automatic:true);
            RefreshAnimatedParent(node);
            return DynValue.Nil;
        }
        if(property=="TimePosition")
        {
            if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("Expected a finite time.");
            var state=AnimationPlayerState(node);
            var position=Math.Clamp(value.Number,0,state.Clip?.Duration??0);
            if(state.Time==position){state.Restart=false;return DynValue.Nil;}
            state.Time=position;state.Restart=false;
            NotifyPropertyChanged(node,property,DynValue.NewNumber(state.Time));RefreshAnimatedParent(node);return DynValue.Nil;
        }
        if(property=="Speed")
        {
            if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||Math.Abs(value.Number)>16)throw new ScriptRuntimeException("Expected a finite speed within -16 to 16.");
            var speed=(float)value.Number;if(data.Speed==speed)return DynValue.Nil;data.Speed=speed;
        }
        else
        {
            if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Expected a boolean.");
            if(property=="Enabled")
            {
                if(node.Enabled==value.Boolean)return DynValue.Nil;
                node.Enabled=value.Boolean;
                if(!node.Enabled&&node.LocalAnimationPlayback is {Playing:true} state)
                {state.Playing=false;NotifyPropertyChanged(node,"IsPlaying",DynValue.False);}
                RefreshAnimatedParent(node);
            }
            else if(property=="AutoPlay")
            {if(data.AutoPlay==value.Boolean)return DynValue.Nil;data.AutoPlay=value.Boolean;}
            else if(property=="Loop")
            {if(data.Loop==value.Boolean)return DynValue.Nil;data.Loop=value.Boolean;}
        }
        NotifyPropertyChanged(node,property,GetAnimationPlayerProperty(node,property));
        if(node.Enabled)AnimationPlayerState(node,automatic:true);
        return DynValue.Nil;
    }
    private void InstallLocalAnimationPlayer(SceneNode node,Table instance)
    {
        foreach(var name in LocalAnimationPlayerData.Events)
            instance.Set(name,DynValue.NewTable(CreateLocalChatSignal(node,instance,name,false)));
        foreach(var method in LocalAnimationPlayerData.Methods)
            instance.Set(method,DynValue.NewCallback((_,args)=>
            {
                if(!IsLiveInstance(node,instance))throw new ScriptRuntimeException("The AnimationPlayer is no longer live.");
                int i=GetInstanceMethodArgumentIndex(node,args);
                if(method is "GetParameter" or "SetParameter")
                {
                    if(args.Count<i+1||args[i].Type!=DataType.String||args.Count>i+(method=="GetParameter"?1:2))
                        throw new ScriptRuntimeException("Expected a playback parameter name.");
                    var state=AnimationPlayerState(node);
                    var name=args[i].String;
                    if(method=="GetParameter")return state.Clip is null?DynValue.Nil:name switch
                    {"Clip"=>DynValue.NewString(state.ClipName),"CurrentFrame"=>DynValue.NewNumber(state.FrameIndex+1),_=>DynValue.Nil};
                    var value=args.Count==i+2?args[i+1]:DynValue.Nil;
                    if(name=="Clip")
                    {
                        if(!value.IsNil()&&value.Type!=DataType.String)throw new ScriptRuntimeException("Expected a local GIF clip name.");
                        var clipName=value.IsNil()?"Default":NormalizeLocalGifClipName(value.String);
                        if(state.SourceClip is null||state.SourceAsset is null)
                        {
                            if(clipName=="Default")return DynValue.Nil;
                            throw new ScriptRuntimeException("Local GIF content is not loaded.");
                        }
                        var scope=LocalAnimatedImageClientScope();
                        var selected=EffectiveLocalGifClip(state.SourceAsset,scope,clipName,state.SourceClip,out var ignoredFrames);
                        if(state.ClipName==clipName&&state.ClientClipScope==scope)return DynValue.Nil;
                        state.ClipName=clipName;state.ClientClipScope=scope;state.Clip=selected;
                        state.Time=(node.LocalAnimationPlayer?.Speed??1)<0?selected.Duration:0;
                        state.Restart=false;
                        NotifyPropertyChanged(node,"TimePosition",DynValue.NewNumber(state.Time));
                        RefreshAnimatedParent(node);
                        return DynValue.Nil;
                    }
                    if(name!="CurrentFrame")throw new ScriptRuntimeException("Unknown local GIF parameter.");
                    if(value.Type==DataType.Nil)return DynValue.Nil;
                    if(state.Clip is not {} clip||value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number!=Math.Truncate(value.Number)||value.Number<1||value.Number>clip.Frames.Length)
                        throw new ScriptRuntimeException("Expected a valid 1-based GIF frame index.");
                    return SetAnimationPlayerProperty(node,"TimePosition",DynValue.NewNumber(clip.Frames[(int)value.Number-1].Start));
                }
                if(args.Count!=i)throw new ScriptRuntimeException("This playback method accepts no arguments.");
                var playback=AnimationPlayerState(node,retry:method=="Play");
                bool wasPlaying=playback.Playing;
                if(method=="Play")
                {
                    if(playback.Clip is null||!node.Enabled)return DynValue.Nil;
                    StartAnimationPlayback(node,playback);
                }
                else if(method=="Pause")
                {
                    playback.Playing=false;playback.Started=true;
                }
                else
                {
                    bool fire=playback.Started&&!playback.Restart;
                    playback.Playing=false;playback.Started=true;playback.Restart=true;
                    if(fire)FireLocalChatSignal(node,"Stopped");
                }
                if(wasPlaying!=playback.Playing)NotifyPropertyChanged(node,"IsPlaying",DynValue.NewBoolean(playback.Playing));
                RefreshAnimatedParent(node);return DynValue.Nil;
            }));
    }
    private void AdvanceLocalAnimationPlayers(float seconds)
    {
        foreach(var node in KnownNodes().Where(n=>n.Type=="AnimationPlayer").ToArray())
        {
            if(!instances.ContainsKey(node.Id)||!IsAttached(node)||FindParentNode(node)?.Type!="ImageLabel"||!node.Enabled)continue;
            var state=AnimationPlayerState(node,automatic:true);
            if(!state.Playing||state.Clip is not {} clip)continue;
            var before=state.FrameIndex;
            var data=node.LocalAnimationPlayer??new();
            if(data.Speed==0)continue;
            var next=state.Time+seconds*data.Speed;
            bool ended=false;
            if(data.Loop)
            {
                if(next>=clip.Duration||next<0)next=(next%clip.Duration+clip.Duration)%clip.Duration;
            }
            else if(next>=clip.Duration&&data.Speed>0||next<=0&&data.Speed<0)
            {
                next=Math.Clamp(next,0,clip.Duration);state.Playing=false;state.Restart=true;ended=true;
            }
            state.Time=next;
            if(before!=state.FrameIndex||ended)RefreshAnimatedParent(node);
            if(ended){NotifyPropertyChanged(node,"IsPlaying",DynValue.False);FireLocalChatSignal(node,"Ended");}
        }
    }
}
