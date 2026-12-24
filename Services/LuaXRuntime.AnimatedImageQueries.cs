using System.Globalization;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalGifDefinition(int Index,double Duration);
    private readonly Dictionary<(ProjectAsset Asset,bool Client,string Name),LocalGifDefinition[]> localGifClips=new();
    private readonly Dictionary<(ProjectAsset Asset,bool Client),(Table Signal,string Key)> localGifClipSignals=new();
    private readonly Dictionary<string,List<ScriptCallback>> localAnimatedImageClipCallbacks=new(StringComparer.Ordinal);

    private bool LocalAnimatedImageClientScope()=>currentGameScript is {} current&&IsClientScriptContext(FindScriptNode(current.Id));
    private static string NormalizeLocalGifClipName(string name)=>name=="default"?"Default":name;

    private void InstallLocalAnimatedImageQueries(Table provider)
    {
        provider.Set("GetAnimatedImageClipsAsync",DynValue.NewCallback((_,args)=>
        {
            ReadLocalGifQuery(provider,args,1,out var index,out var asset);
            return LocalGifClipNames(asset,LocalAnimatedImageClientScope());
        }));
        provider.Set("GetAnimatedImageClipFramesAsync",DynValue.NewCallback((_,args)=>
        {
            var clip=ReadLocalGifQuery(provider,args,2,out var index,out var asset);
            var name=ReadLocalGifClipName(args[index+1]);
            EffectiveLocalGifClip(asset,LocalAnimatedImageClientScope(),name,clip,out var definitions);
            var result=new Table(script);
            for(var i=0;i<definitions.Length;i++)
            {
                var frame=new Table(script);
                frame.Set("FrameName",DynValue.NewString((definitions[i].Index+1).ToString(CultureInfo.InvariantCulture)));
                frame.Set("Duration",DynValue.NewNumber(definitions[i].Duration));
                result.Set(i+1,DynValue.NewTable(frame));
            }
            return DynValue.NewTable(result);
        }));
        provider.Set("GetAnimatedImageFrameIndexAtTimeAsync",DynValue.NewCallback((_,args)=>
        {
            var source=ReadLocalGifQuery(provider,args,3,out var index,out var asset);
            var clip=EffectiveLocalGifClip(asset,LocalAnimatedImageClientScope(),ReadLocalGifClipName(args[index+1]),source,out var ignoredFrames);
            var time=args[index+2];
            if(time.Type!=DataType.Number||!double.IsFinite(time.Number))
                throw new ScriptRuntimeException("Expected a finite GIF time position.");
            return DynValue.NewNumber(clip.FrameIndex(Math.Clamp(time.Number,0,clip.Duration))+1);
        }));
        provider.Set("AddAnimatedImageClipAsync",DynValue.NewCallback((_,args)=>
        {
            var source=ReadLocalGifQuery(provider,args,3,out var i,out var asset);
            var name=ReadLocalGifClipName(args[i+1]);
            var definitions=ReadLocalGifDefinitions(args[i+2],source);
            var scope=LocalAnimatedImageClientScope();
            var key=(asset,scope,name);
            if(!localGifClips.ContainsKey(key)&&localGifClips.Count>=128)
                throw new ScriptRuntimeException("Local GIF clip registry is full.");
            localGifClips[key]=definitions;
            foreach(var node in KnownNodes().Where(n=>n.Type=="AnimationPlayer").ToArray())
            {
                if(node.LocalAnimationPlayback is not {} state||state.SourceClip is null||
                   !ReferenceEquals(state.SourceAsset,asset)||state.ClientClipScope!=scope||state.ClipName!=name)continue;
                if(definitions.Any(d=>d.Index>=state.SourceClip.Frames.Length)){node.LocalAnimationPlayback=null;continue;}
                state.Clip=EffectiveLocalGifClip(asset,scope,name,state.SourceClip,out var ignoredFrames);
                state.Time=Math.Clamp(state.Time,0,state.Clip.Duration);
                NotifyPropertyChanged(node,"TimePosition",DynValue.NewNumber(state.Time));
                RefreshAnimatedParent(node);
            }
            if(localGifClipSignals.TryGetValue((asset,scope),out var signal)&&localAnimatedImageClipCallbacks.TryGetValue(signal.Key,out var callbacks))
                foreach(var callback in callbacks.ToArray())
                    StartConnectedInteractionCallback(callback,LocalGifClipNames(asset,scope));
            return DynValue.Nil;
        }));
        provider.Set("GetAnimatedImageClipsChangedSignal",DynValue.NewCallback((_,args)=>
        {
            ReadLocalGifQuery(provider,args,1,out var i,out var asset);
            var scope=LocalAnimatedImageClientScope();
            var key=(asset,scope);
            if(localGifClipSignals.TryGetValue(key,out var existing))return DynValue.NewTable(existing.Signal);
            if(localGifClipSignals.Count>=128)throw new ScriptRuntimeException("Local GIF signal limit reached.");
            var signal=new Table(script);
            var callbackKey=Guid.NewGuid().ToString("N");
            runtimeTypeTags.Add(signal,new LuaXTypeTag("RBXScriptSignal"));
            signal.Set("Connect",DynValue.NewCallback((_,a)=>
            {
                var index=GetServiceMethodArgumentIndex(signal,a);
                if(index+1!=a.Count||a[index].Type!=DataType.Function||LocalAnimatedImageClientScope()!=scope||
                   !localGifClipSignals.TryGetValue(key,out var current)||!ReferenceEquals(current.Signal,signal))
                    return DynValue.Nil;
                return ConnectScriptCallback(localAnimatedImageClipCallbacks,callbackKey,a[index],"AnimationClipProvider.AnimatedImageClipsChanged");
            }));
            signal.ReadOnly=true;
            localGifClipSignals.Add(key,(signal,callbackKey));
            return DynValue.NewTable(signal);
        }));
    }

    private DynValue LocalGifClipNames(ProjectAsset asset,bool scope)
    {
        var result=new Table(script);
        result.Set(1,DynValue.NewString("Default"));
        var i=2;
        foreach(var name in localGifClips.Keys.Where(k=>ReferenceEquals(k.Asset,asset)&&k.Client==scope&&k.Name!="Default").Select(k=>k.Name).OrderBy(n=>n,StringComparer.Ordinal))
            result.Set(i++,DynValue.NewString(name));
        return DynValue.NewTable(result);
    }

    private LocalGifClip ReadLocalGifQuery(Table provider,CallbackArguments args,int count,out int index,out ProjectAsset asset)
    {
        index=GetServiceMethodArgumentIndex(provider,args);
        if(args.Count!=index+count||args[index].Type!=DataType.Table||
           !uriContents.TryGetValue(args[index].Table,out var content)||
           LocalGifAnimation.ResolveRegisteredAsset(project,content.Uri) is not {} registered)
            throw new ScriptRuntimeException("Animated image queries require a registered local GIF Content.");
        asset=registered;
        return LocalGifAnimation.Load(project,content.Uri)
            ??throw new ScriptRuntimeException("The registered local GIF could not be decoded; remote content is unsupported.");
    }

    private static string ReadLocalGifClipName(DynValue name)
    {
        if(name.Type!=DataType.String||string.IsNullOrWhiteSpace(name.String)||name.String.Length>128||name.String.Any(char.IsControl))
            throw new ScriptRuntimeException("Invalid local GIF clip name.");
        return NormalizeLocalGifClipName(name.String);
    }

    private static LocalGifDefinition[] ReadLocalGifDefinitions(DynValue value,LocalGifClip source)
    {
        if(value.Type!=DataType.Table)throw new ScriptRuntimeException("Expected an array of local GIF frames.");
        var pairs=value.Table.Pairs.Take(257).ToArray();
        if(pairs.Length is <1 or >256||pairs.Any(p=>p.Key.Type!=DataType.Number||p.Key.Number!=Math.Truncate(p.Key.Number)||p.Key.Number<1||p.Key.Number>pairs.Length))
            throw new ScriptRuntimeException("Expected 1 to 256 densely indexed local GIF frames.");
        var result=new LocalGifDefinition[pairs.Length];
        double total=0;
        for(var i=0;i<result.Length;i++)
        {
            var entry=value.Table.Get(i+1);
            if(entry.Type!=DataType.Table)throw new ScriptRuntimeException("Invalid GIF frame definition.");
            var frame=entry.Table.Get("FrameName");var duration=entry.Table.Get("Duration");
            if(frame.Type!=DataType.String||!int.TryParse(frame.String,NumberStyles.None,CultureInfo.InvariantCulture,out var index)||
               (index<1||index>source.Frames.Length)||frame.String!=index.ToString(CultureInfo.InvariantCulture)||
               duration.Type!=DataType.Number||!double.IsFinite(duration.Number)||duration.Number<.001||duration.Number>60)
                throw new ScriptRuntimeException("Invalid local GIF source frame or duration.");
            total+=duration.Number;
            if(total>3600)throw new ScriptRuntimeException("Local GIF clip duration exceeds one hour.");
            result[i]=new(index-1,duration.Number);
        }
        return result;
    }

    private LocalGifClip EffectiveLocalGifClip(ProjectAsset asset,bool scope,string name,LocalGifClip source,out LocalGifDefinition[] definitions)
    {
        if(!localGifClips.TryGetValue((asset,scope,name),out var selected))
        {
            if(name!="Default")throw new ScriptRuntimeException("Unknown local GIF clip.");
            definitions=source.Frames.Select((frame,index)=>new LocalGifDefinition(index,frame.Duration)).ToArray();
            return source;
        }
        definitions=selected;
        double time=0;
        var frames=new LocalGifFrame[selected.Length];
        for(var i=0;i<selected.Length;i++)
        {
            var item=selected[i];
            if(item.Index>=source.Frames.Length)throw new ScriptRuntimeException("The custom local GIF clip no longer matches the source.");
            frames[i]=new LocalGifFrame(time,item.Duration,source.Frames[item.Index].Bgra);
            time+=item.Duration;
        }
        return new LocalGifClip(source.Width,source.Height,frames,time);
    }

    private void ClearLocalAnimatedImageClips()
    {
        DisconnectCallbacksInRegistry(localAnimatedImageClipCallbacks);
        localAnimatedImageClipCallbacks.Clear();localGifClipSignals.Clear();localGifClips.Clear();
    }
}
