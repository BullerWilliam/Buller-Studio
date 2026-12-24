using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalStreamState(string Layout,string Window,LocalAudioStreamRing Ring);
    private readonly Dictionary<string,LocalStreamState> localAudioStreamBuffers=new(StringComparer.Ordinal);
    private double localAudioStreamFraction;
    private const int LocalStreamSampleRate=48000;
    private const int LocalStreamEndpointLimit=32;
    private static int LocalStreamCapacity(string window)=>window switch {"Small"=>1024,"Large"=>16384,_=>4096};
    private LocalStreamState? GetLocalAudioStream(SceneNode node,bool throwIfLimited)
    {
        foreach(var id in localAudioStreamBuffers.Keys.Where(id=>!instances.ContainsKey(id)).ToArray())localAudioStreamBuffers.Remove(id);
        var config=node.LocalAudioGraph??new LocalAudioGraphData();
        if(localAudioStreamBuffers.TryGetValue(node.Id,out var prior)&&prior.Layout==config.Layout&&prior.Window==config.WindowSize)return prior;
        localAudioStreamBuffers.Remove(node.Id);
        if(localAudioStreamBuffers.Count>=LocalStreamEndpointLimit)
        {
            if(throwIfLimited)throw new ScriptRuntimeException("Local stream endpoint limit reached.");
            return null;
        }
        var channels=LocalAudioGraphData.LayoutChannels(config.Layout).Length;
        if(channels==0)
        {
            if(throwIfLimited)throw new ScriptRuntimeException("Invalid local stream channel layout.");
            return null;
        }
        var state=new LocalStreamState(config.Layout,config.WindowSize,new LocalAudioStreamRing(channels,LocalStreamCapacity(config.WindowSize)));
        localAudioStreamBuffers[node.Id]=state;return state;
    }
    private (byte[][] Buffers,int Frames) ReadLocalAudioStreamBuffers(DynValue value,int channels,bool destination)
    {
        if(value.Type!=DataType.Table||value.Table.Pairs.Count()!=channels)throw new ScriptRuntimeException("Expected one buffer per layout channel.");
        var buffers=new byte[channels][];
        int? bytes=null;
        for(int i=0;i<channels;i++)
        {
            var buffer=ReadBuffer(value.Table.Get(i+1));
            if(buffer.Length%LocalAudioStreamRing.BytesPerFramePerChannel!=0||bytes.HasValue&&bytes.Value!=buffer.Length)
                throw new ScriptRuntimeException("Expected equal-length Float32 channel buffers.");
            if(destination&&buffers.Take(i).Any(prior=>ReferenceEquals(prior,buffer)))
                throw new ScriptRuntimeException("Reader channel destination buffers must be distinct.");
            bytes=buffer.Length;buffers[i]=buffer;
        }
        return(buffers,(bytes??0)/4);
    }
    private void InstallLocalAudioStreamMethods(SceneNode node,Table instance)
    {
        if(!LocalAudioGraphData.IsStreamNode(node))return;
        if(node.Type=="AudioStreamWriter")
        {
            instance.Set("Space",DynValue.NewCallback((_,args)=>
            {
                if(!isStudio||!IsLiveInstance(node,instance)||args.Count!=GetInstanceMethodArgumentIndex(node,args))
                    throw new ScriptRuntimeException("Audio stream Space requires a live Studio writer and no arguments.");
                return DynValue.NewNumber(GetLocalAudioStream(node,true)!.Ring.Space);
            }));
            instance.Set("Write",DynValue.NewCallback((_,args)=>
            {
                int i=GetInstanceMethodArgumentIndex(node,args);
                if(!isStudio||!IsLiveInstance(node,instance)||args.Count!=i+1)throw new ScriptRuntimeException("Audio stream Write requires a live Studio writer and channel buffers.");
                var ring=GetLocalAudioStream(node,true)!.Ring;
                var (buffers,frames)=ReadLocalAudioStreamBuffers(args[i],ring.Channels,false);
                return DynValue.NewNumber(ring.Write(buffers,frames));
            }));
        }
        else foreach(var method in new[]{"Read","Peek"})
            instance.Set(method,DynValue.NewCallback((_,args)=>
            {
                int i=GetInstanceMethodArgumentIndex(node,args);
                if(!isStudio||!IsLiveInstance(node,instance)||args.Count!=i+1)throw new ScriptRuntimeException("Audio stream read requires a live Studio reader and channel buffers.");
                var ring=GetLocalAudioStream(node,true)!.Ring;
                var (buffers,frames)=ReadLocalAudioStreamBuffers(args[i],ring.Channels,true);
                return DynValue.NewNumber(ring.Read(buffers,frames,method=="Read"));
            }));
    }
    private void AdvanceLocalAudioStreams(float elapsed)
    {
        if(!isStudio)return;
        foreach(var id in localAudioStreamBuffers.Keys.Where(id=>!instances.ContainsKey(id)).ToArray())localAudioStreamBuffers.Remove(id);
        if(localAudioStreamBuffers.Count==0){localAudioAnalyzers.Clear();return;}
        double requested=elapsed*LocalStreamSampleRate+localAudioStreamFraction;
        int frames=(int)Math.Floor(requested);localAudioStreamFraction=requested-frames;
        if(frames<=0)return;
        RefreshLocalAudioEdges();
        var routes=localAudioEdges.Values.Where(edge=>edge.Target.Type is "AudioStreamReader" or "AudioAnalyzer")
            .GroupBy(edge=>edge.Target.Id).Where(group=>group.Select(edge=>edge.Source.Id).Distinct().Count()==1&&group.First().Source.Type=="AudioStreamWriter")
            .Select(group=>group.First()).ToLookup(edge=>edge.Source.Id);
        var reachedAnalyzers=new HashSet<string>(StringComparer.Ordinal);
        foreach(var (id,state) in localAudioStreamBuffers.ToArray())
        {
            if(FindNode(id) is not {Type:"AudioStreamWriter"} writer||state.Ring.Count==0)continue;
            int count=Math.Min(frames,state.Ring.Count);
            var targets=routes[id].Select(edge=>edge.Target).Where(target=>target.Type=="AudioAnalyzer"||(target.LocalAudioGraph??new LocalAudioGraphData()).Layout==state.Layout).ToArray();
            if(targets.Length==0)
            {
                state.Ring.Discard(count);continue;
            }
            var buffers=Enumerable.Range(0,state.Ring.Channels).Select(_=>new byte[count*4]).ToArray();
            state.Ring.Read(buffers,count,true);
            foreach(var target in targets)
                if(target.Type=="AudioAnalyzer")
                {if(FeedLocalAudioAnalyzer(target,writer,buffers,count))reachedAnalyzers.Add(target.Id);}
                else if(GetLocalAudioStream(target,false) is {} reader&&reader.Ring.Channels==state.Ring.Channels)
                    reader.Ring.Write(buffers,count,dropOldest:true);
        }
        foreach(var id in localAudioAnalyzers.Keys.Where(id=>!reachedAnalyzers.Contains(id)).ToArray())localAudioAnalyzers.Remove(id);
    }
}
