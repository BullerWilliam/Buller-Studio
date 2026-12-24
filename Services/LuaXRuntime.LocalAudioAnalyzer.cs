using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalAnalyzerState(string SourceId,string SourceLayout,string SourceWindow,string Window,bool SpectrumEnabled,LocalAudioAnalyzerMeter Meter);
    private readonly Dictionary<string,LocalAnalyzerState> localAudioAnalyzers=new(StringComparer.Ordinal);
    private const int LocalAnalyzerLimit=16;
    private static int LocalAnalyzerWindow(string name)=>name switch {"Small"=>256,"Large"=>4096,_=>1024};
    private bool IsLocalAnalyzerClient()=>currentGameScript is {} scriptContext&&IsClientScriptContext(FindScriptNode(scriptContext.Id));
    private SceneNode? LocalAnalyzerSource(SceneNode analyzer)
    {
        var sources=localAudioEdges.Values.Where(edge=>edge.Target.Id==analyzer.Id&&edge.TargetPin=="Input")
            .Select(edge=>edge.Source).DistinctBy(source=>source.Id).Take(2).ToArray();
        return sources.Length==1&&sources[0].Type=="AudioStreamWriter"?sources[0]:null;
    }
    private static bool AnalyzerMatches(LocalAnalyzerState state,SceneNode source,SceneNode analyzer)
    {
        var config=analyzer.LocalAudioGraph??new();var writer=source.LocalAudioGraph??new();
        return state.SourceId==source.Id&&state.SourceLayout==writer.Layout&&state.SourceWindow==writer.WindowSize&&
            state.Window==config.WindowSize&&state.SpectrumEnabled==config.SpectrumEnabled;
    }
    private void PruneLocalAudioAnalyzers()
    {
        foreach(var (id,state) in localAudioAnalyzers.ToArray())
            if(!instances.ContainsKey(id)||FindNode(id) is not {Type:"AudioAnalyzer"} analyzer||LocalAnalyzerSource(analyzer) is not {} writer||!AnalyzerMatches(state,writer,analyzer))
                localAudioAnalyzers.Remove(id);
    }
    private bool FeedLocalAudioAnalyzer(SceneNode target,SceneNode source,byte[][] buffers,int count)
    {
        var config=target.LocalAudioGraph??new();var writer=source.LocalAudioGraph??new();
        if(!localAudioAnalyzers.TryGetValue(target.Id,out var state)||!AnalyzerMatches(state,source,target))
        {
            localAudioAnalyzers.Remove(target.Id);
            if(localAudioAnalyzers.Count>=LocalAnalyzerLimit)return false;
            state=new(source.Id,writer.Layout,writer.WindowSize,config.WindowSize,config.SpectrumEnabled,
                new LocalAudioAnalyzerMeter(buffers.Length,LocalAnalyzerWindow(config.WindowSize),config.SpectrumEnabled));
            localAudioAnalyzers[target.Id]=state;
        }
        state.Meter.Receive(buffers,count);return true;
    }
    private void ReconfigureLocalAnalyzerSpectrum(SceneNode node,bool enabled)
    {
        if(!localAudioAnalyzers.TryGetValue(node.Id,out var prior))return;
        int channels=LocalAudioGraphData.LayoutChannels(prior.SourceLayout).Length;
        if(channels==0){localAudioAnalyzers.Remove(node.Id);return;}
        localAudioAnalyzers[node.Id]=prior with {SpectrumEnabled=enabled,
            Meter=new LocalAudioAnalyzerMeter(channels,LocalAnalyzerWindow(prior.Window),enabled,prior.Meter.Peak,prior.Meter.Rms)};
    }
    private LocalAudioAnalyzerMeter? ReadLocalAudioAnalyzer(SceneNode node)
    {
        if(!IsLocalAnalyzerClient())return null;
        RefreshLocalAudioEdges();
        return localAudioAnalyzers.GetValueOrDefault(node.Id)?.Meter;
    }
    private void InstallLocalAudioAnalyzer(SceneNode node,Table instance)
    {
        instance.Set("GetSpectrum",DynValue.NewCallback((_,args)=>
        {
            if(!IsLiveInstance(node,instance)||args.Count!=GetInstanceMethodArgumentIndex(node,args))
                throw new ScriptRuntimeException("GetSpectrum requires a live AudioAnalyzer and no arguments.");
            var result=new Table(script);
            if(ReadLocalAudioAnalyzer(node) is {} meter&&(node.LocalAudioGraph?.SpectrumEnabled??true))
            {
                int i=1;foreach(var value in meter.Spectrum())result.Set(i++,DynValue.NewNumber(value));
            }
            return DynValue.NewTable(result);
        }));
    }
}
