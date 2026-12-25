using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalAudioEdge(SceneNode Wire, SceneNode Source, SceneNode Target, string SourcePin, string TargetPin, Table WireTable, Table SourceTable, Table TargetTable);
    private Dictionary<string, LocalAudioEdge> localAudioEdges = new(StringComparer.Ordinal);

    private static string? LocalAudioProperty(SceneNode node, string name) =>
        LocalAudioGraphData.Properties(node)
        .FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase));

    private void RefreshLocalAudioEdges(bool notify = false)
    {
        var before = localAudioEdges;
        var nodes = KnownNodes().Where(item => LocalAudioGraphData.IsGraphNode(item) && instances.ContainsKey(item.Id)).ToDictionary(item => item.Id);
        var next = new Dictionary<string, LocalAudioEdge>(StringComparer.Ordinal);
        var adjacency = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        bool WouldCycle(string source, string target)
        {
            var pending = new Stack<string>(); pending.Push(target);
            var seen = new HashSet<string>();
            while (pending.TryPop(out var id))
            {
                if (id == source) return true;
                if (!seen.Add(id) || !adjacency.TryGetValue(id, out var children)) continue;
                foreach (var child in children) pending.Push(child);
            }
            return false;
        }
        foreach (var id in before.Keys.Concat(nodes.Keys).Distinct())
        {
            if (!nodes.TryGetValue(id, out var wire) || wire.Type != "Wire" || wire.LocalAudioGraph is not { } config
                || !nodes.TryGetValue(config.SourceId, out var source) || !LocalAudioGraphData.IsEffect(source) || !LocalAudioGraphData.OutputPins(source).Contains(config.SourceName)
                || !nodes.TryGetValue(config.TargetId, out var target) || !LocalAudioGraphData.IsEffect(target) || !LocalAudioGraphData.InputPins(target).Contains(config.TargetName)
                || WouldCycle(source.Id, target.Id)) continue;
            next[id] = new LocalAudioEdge(wire, source, target, config.SourceName, config.TargetName, instances[id], instances[source.Id], instances[target.Id]);
            if (!adjacency.TryGetValue(source.Id, out var children)) adjacency[source.Id] = children = new HashSet<string>();
            children.Add(target.Id);
        }
        localAudioEdges = next;
        PruneLocalAudioAnalyzers();
        if (!notify) return;
        foreach (var (id, edge) in before)
            if (!next.TryGetValue(id, out var replacement) || edge != replacement) DispatchLocalAudioEdge(edge, false);
        foreach (var (id, edge) in next)
            if (!before.TryGetValue(id, out var previous) || edge != previous) DispatchLocalAudioEdge(edge, true);
        foreach (var id in before.Keys.Concat(next.Keys).Distinct())
            if (before.ContainsKey(id) != next.ContainsKey(id) && nodes.TryGetValue(id, out var wire))
                NotifyPropertyChanged(wire, "Connected", DynValue.NewBoolean(next.ContainsKey(id)));
    }

    private void DispatchLocalAudioEdge(LocalAudioEdge edge, bool connected)
    {
        void Dispatch(SceneNode node, string pin, Table other)
        {
            if (!instances.ContainsKey(node.Id)) return;
            if (propertyChangedSignalCallbacks.TryGetValue($"{node.Id}::property::WiringChanged", out var callbacks))
                foreach (var callback in callbacks.ToArray())
                    StartConnectedInteractionCallback(callback, DynValue.NewBoolean(connected), DynValue.NewString(pin), DynValue.NewTable(edge.WireTable), DynValue.NewTable(other));
        }
        Dispatch(edge.Source, edge.SourcePin, edge.TargetTable);
        Dispatch(edge.Target, edge.TargetPin, edge.SourceTable);
    }

    private DynValue GetLocalAudioProperty(SceneNode node, string name)
    {
        var data = node.LocalAudioGraph ?? new LocalAudioGraphData();
        if (LocalSpatialAudioData.IsSpatial(node)) return GetLocalSpatialAudioProperty(node,name);
        if (name == "Connected")
        {
            RefreshLocalAudioEdges();
            return DynValue.NewBoolean(localAudioEdges.ContainsKey(node.Id));
        }
        return name switch
        {
            "SourceInstance" => GetObjectValueReference(data.SourceId),
            "TargetInstance" => GetObjectValueReference(data.TargetId),
            "SourceName" => DynValue.NewString(data.SourceName),
            "TargetName" => DynValue.NewString(data.TargetName),
            "Bypass" => DynValue.NewBoolean(data.Bypass),
            "FilterType" => DynValue.NewString(data.FilterType),
            "WindowSize" => DynValue.NewString(data.WindowSize),
            "PeakLevel" when node.Type=="AudioAnalyzer"=>DynValue.NewNumber(ReadLocalAudioAnalyzer(node)?.Peak??0),
            "RmsLevel" when node.Type=="AudioAnalyzer"=>DynValue.NewNumber(ReadLocalAudioAnalyzer(node)?.Rms??0),
            "SpectrumEnabled" when node.Type=="AudioAnalyzer"=>DynValue.NewBoolean(data.SpectrumEnabled),

            "SampleFormat" when LocalAudioGraphData.IsStreamNode(node)=>DynValue.NewString("Float32"),
            "SampleRate" when LocalAudioGraphData.IsStreamNode(node)=>DynValue.NewNumber(LocalStreamSampleRate),
            "Player" when node.Type == "AudioDeviceOutput" => GetObjectValueReference(node.ObjectValueId),
            "Player" when node.Type == "AudioDeviceInput" => GetObjectValueReference(node.ObjectValueId),
            "AccessType" when node.Type == "AudioDeviceInput" => DynValue.NewString(data.AccessType),
            "Active" or "IsReady" when node.Type == "AudioDeviceInput" => DynValue.False,
            "Muted" when node.Type == "AudioDeviceInput" => DynValue.NewBoolean(data.Muted),
            "Layout" => DynValue.NewString(data.Layout),
            "Volume" => DynValue.NewNumber(data.Volume),
            "Level" => DynValue.NewNumber(data.Level),
            "Threshold" when node.Type == "AudioGate" => NumberRangeValue([.. data.GateThreshold]),
            "MidRange" when node.Type == "AudioEqualizer" => NumberRangeValue([.. data.EqualizerMidRange]),
            _ when LocalAudioGraphData.IsDynamics(node) => DynValue.NewNumber(data.GetDynamicsNumber(node.Type, name)),
            _ => DynValue.Nil
        };
    }

    private DynValue SetLocalAudioProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        if (LocalSpatialAudioData.IsSpatial(node)) return SetLocalSpatialAudioProperty(node,name,value);
        var data = node.LocalAudioGraph ?? new LocalAudioGraphData();
        if (node.Type == "Wire") RefreshLocalAudioEdges();
        switch (name)
        {
            case "SourceInstance" or "TargetInstance":
                var reference = value.IsNil() ? null : ReadLiveInstance(value);
                if (!value.IsNil() && !LocalAudioGraphData.IsEffect(reference)) throw new ScriptRuntimeException("Expected a supported live audio graph node.");
                var id = reference?.Id ?? string.Empty;
                if (name == "SourceInstance")
                { if (data.SourceId == id) return DynValue.Nil; data.SourceId = id; }
                else
                { if (data.TargetId == id) return DynValue.Nil; data.TargetId = id; }
                break;
            case "SourceName" or "TargetName" when value.Type == DataType.String:
                if (name == "SourceName")
                { if (data.SourceName == value.String) return DynValue.Nil; data.SourceName = value.String; }
                else
                { if (data.TargetName == value.String) return DynValue.Nil; data.TargetName = value.String; }
                break;
            case "Layout" when LocalAudioGraphData.IsChannelNode(node)||LocalAudioGraphData.IsStreamNode(node):
                if (value.Type != DataType.String || !LocalAudioGraphData.Layouts.Contains(value.String))
                    throw new ScriptRuntimeException("Expected AudioChannelLayout.");
                if (data.Layout == value.String) return DynValue.Nil;
                data.Layout = value.String; if(LocalAudioGraphData.IsStreamNode(node))localAudioStreamBuffers.Remove(node.Id);break;
            case "FilterType" when node.Type == "AudioFilter":
                if(value.Type!=DataType.String||!LocalAudioGraphData.FilterTypes.Contains(value.String))
                    throw new ScriptRuntimeException("Expected AudioFilterType.");
                if(data.FilterType==value.String)return DynValue.Nil;
                data.FilterType=value.String;break;
            case "WindowSize" when node.Type is "AudioPitchShifter" or "AudioAnalyzer"||LocalAudioGraphData.IsStreamNode(node):
                if(value.Type!=DataType.String||!LocalAudioGraphData.WindowSizes.Contains(value.String))
                    throw new ScriptRuntimeException("Expected AudioWindowSize.");
                if(data.WindowSize==value.String)return DynValue.Nil;
                data.WindowSize=value.String;if(LocalAudioGraphData.IsStreamNode(node))localAudioStreamBuffers.Remove(node.Id);
                if(node.Type=="AudioAnalyzer")localAudioAnalyzers.Remove(node.Id);break;
            case "SpectrumEnabled" when node.Type=="AudioAnalyzer":
                if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Expected a boolean.");
                if(data.SpectrumEnabled==value.Boolean)return DynValue.Nil;
                data.SpectrumEnabled=value.Boolean;ReconfigureLocalAnalyzerSpectrum(node,value.Boolean);break;
            case "Player" when node.Type == "AudioDeviceOutput":
                var player=value.IsNil()?null:ReadLiveInstance(value);
                if(!value.IsNil()&&player?.Type!="Player")throw new ScriptRuntimeException("Expected live Player or nil.");
                var playerId=player?.Id??string.Empty;
                if(node.ObjectValueId==playerId)return DynValue.Nil;
                node.ObjectValueId=playerId;break;
            case "Player" when node.Type == "AudioDeviceInput":
                var inputPlayer=value.IsNil()?null:ReadLiveInstance(value);
                if(!value.IsNil()&&inputPlayer?.Type!="Player")throw new ScriptRuntimeException("Expected live Player or nil.");
                var inputPlayerId=inputPlayer?.Id??string.Empty;
                if(node.ObjectValueId==inputPlayerId)return DynValue.Nil;
                node.ObjectValueId=inputPlayerId;break;
            case "AccessType" when node.Type == "AudioDeviceInput":
                if(value.Type!=DataType.String||value.String is not ("Allow" or "Deny"))throw new ScriptRuntimeException("Expected AccessModifierType.");
                if(data.AccessType==value.String)return DynValue.Nil;
                data.AccessType=value.String;break;
            case "Muted" when node.Type == "AudioDeviceInput":
                if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Expected a boolean.");
                if(data.Muted==value.Boolean)return DynValue.Nil;
                data.Muted=value.Boolean;break;
            case "Volume" when node.Type == "AudioDeviceInput":
                if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number<0||value.Number>3)throw new ScriptRuntimeException("AudioDeviceInput.Volume must be between 0 and 3.");
                var inputVolume=(float)value.Number;
                if(data.Volume==inputVolume)return DynValue.Nil;
                data.Volume=inputVolume;break;
            case "Active" or "IsReady" when node.Type == "AudioDeviceInput":
                throw new ScriptRuntimeException("AudioDeviceInput state is read-only.");
            case "Bypass" when value.Type == DataType.Boolean:
                if (data.Bypass == value.Boolean) return DynValue.Nil;
                data.Bypass = value.Boolean; break;
            case "Volume" or "Level" when value.Type == DataType.Number && double.IsFinite(value.Number):
                var number = (float)Math.Clamp(value.Number, 0, name == "Volume" ? 10 : 1);
                if (name == "Volume")
                { if (data.Volume == number) return DynValue.Nil; data.Volume = number; }
                else
                { if (data.Level == number) return DynValue.Nil; data.Level = number; }
                break;
            case "Threshold" when node.Type == "AudioGate":
                if (!TryReadNumberRange(value, out var range)) throw new ScriptRuntimeException("Expected a finite NumberRange.");
                var beforeRange = data.GateThreshold;
                if (!data.TrySetGateThreshold(range)) throw new ScriptRuntimeException("Invalid gate threshold range.");
                if (beforeRange.SequenceEqual(data.GateThreshold)) return DynValue.Nil;
                break;
            case "MidRange" when node.Type == "AudioEqualizer":
                if (!TryReadNumberRange(value, out var midRange)) throw new ScriptRuntimeException("Expected a finite NumberRange.");
                var beforeMidRange = data.EqualizerMidRange;
                if (!data.TrySetEqualizerMidRange(midRange)) throw new ScriptRuntimeException("Invalid equalizer crossover range.");
                if (beforeMidRange.SequenceEqual(data.EqualizerMidRange)) return DynValue.Nil;
                break;
            default:
                if (LocalAudioGraphData.IsDynamics(node) && value.Type == DataType.Number)
                {
                    var beforeNumber = data.GetDynamicsNumber(node.Type, name);
                    if (data.TrySetDynamicsNumber(node.Type, name, value.Number))
                    {
                        if (beforeNumber == data.GetDynamicsNumber(node.Type, name)) return DynValue.Nil;
                        break;
                    }
                }
                throw new ScriptRuntimeException("Invalid or read-only graph property.");
        }
        node.LocalAudioGraph = data;
        if (node.Type == "Wire") RefreshLocalAudioEdges(true);
        NotifyPropertyChanged(node, name, GetLocalAudioProperty(node, name));
        return DynValue.Nil;
    }

    private void InstallLocalAudioLayoutEnum(Table enums)
    {
        var access=new Table(script);access.Set("Allow",DynValue.NewString("Allow"));access.Set("Deny",DynValue.NewString("Deny"));access.ReadOnly=true;enums.Set("AccessModifierType",DynValue.NewTable(access));
        var items = new Table(script);
        foreach (var layout in LocalAudioGraphData.Layouts) items.Set(layout, DynValue.NewString(layout));
        enums.Set("AudioChannelLayout", DynValue.NewTable(items));
        var filters = new Table(script);
        foreach(var filter in LocalAudioGraphData.FilterTypes)filters.Set(filter,DynValue.NewString(filter));
        enums.Set("AudioFilterType",DynValue.NewTable(filters));
        var windows=new Table(script);
        foreach(var window in LocalAudioGraphData.WindowSizes)windows.Set(window,DynValue.NewString(window));
        enums.Set("AudioWindowSize",DynValue.NewTable(windows));
        var format=new Table(script);format.Set("Float32",DynValue.NewString("Float32"));enums.Set("AudioSampleFormat",DynValue.NewTable(format));
    }

    private void InstallLocalAudioGraph(SceneNode node, Table instance)
    {
        if (!LocalAudioGraphData.IsEffect(node)) return;
        foreach (var method in new[] { "GetInputPins", "GetOutputPins" })
            instance.Set(method, DynValue.NewCallback((_, _) =>
            {
                if (!IsLiveInstance(node, instance)) return DynValue.Nil;
                var pins = new Table(script);
                var names = method == "GetInputPins" ? LocalAudioGraphData.InputPins(node) : LocalAudioGraphData.OutputPins(node);
                for (int i = 0; i < names.Length; i++) pins.Set(i + 1, DynValue.NewString(names[i]));
                return DynValue.NewTable(pins);
            }));
        instance.Set("GetConnectedWires", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + 1 || args[index].Type != DataType.String) throw new ScriptRuntimeException("Expected an audio pin name.");
            var pin = args[index].String;
            RefreshLocalAudioEdges();
            var result = new Table(script);
            int i = 1;
            foreach (var edge in localAudioEdges.Values)
                if (pin == edge.TargetPin && edge.Target.Id == node.Id || pin == edge.SourcePin && edge.Source.Id == node.Id)
                    result.Set(i++, DynValue.NewTable(edge.WireTable));
            return DynValue.NewTable(result);
        }));
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var index = args.Count > 0 && args[0].Type == DataType.Table && ReferenceEquals(args[0].Table, signal) ? 1 : 0;
            return args.Count == index + 1 && args[index].Type == DataType.Function && IsLiveInstance(node, instance)
                ? ConnectScriptCallback(propertyChangedSignalCallbacks, $"{node.Id}::property::WiringChanged", args[index], "WiringChanged") : DynValue.Nil;
        }));
        instance.Set("WiringChanged", DynValue.NewTable(signal));
        if (LocalSpatialAudioData.IsSpatial(node)) InstallLocalSpatialAudioMethods(node,instance);
        if(LocalAudioGraphData.IsStreamNode(node))InstallLocalAudioStreamMethods(node,instance);
        if(node.Type=="AudioAnalyzer")InstallLocalAudioAnalyzer(node,instance);
        if(node.Type=="AudioFilter")
            instance.Set("GetGainAt",DynValue.NewCallback((_,args)=>
            {
                if(!IsLiveInstance(node,instance))return DynValue.Nil;
                int index=GetInstanceMethodArgumentIndex(node,args);
                if(args.Count!=index+1||args[index].Type!=DataType.Number||!double.IsFinite(args[index].Number)||args[index].Number<0)
                    throw new ScriptRuntimeException("Expected finite nonnegative frequency.");
                return DynValue.NewNumber(LocalAudioFilterMath.GainAt(node.LocalAudioGraph??new LocalAudioGraphData(),args[index].Number));
            }));
        if(node.Type=="AudioDeviceInput")
        {
            instance.Set("GetUserIdAccessList",DynValue.NewCallback((_,args)=>
            {
                if(!IsLiveInstance(node,instance))return DynValue.Nil;
                var index=GetInstanceMethodArgumentIndex(node,args); if(args.Count!=index)return DynValue.Nil;
                var result=new Table(script);var list=node.LocalAudioGraph?.AccessList??[];
                for(var i=0;i<list.Count;i++)result.Set(i+1,DynValue.NewNumber(list[i]));return DynValue.NewTable(result);
            }));
            instance.Set("SetUserIdAccessList",DynValue.NewCallback((_,args)=>
            {
                if(!IsLiveInstance(node,instance))return DynValue.Nil;
                var index=GetInstanceMethodArgumentIndex(node,args);if(args.Count!=index+1||args[index].Type!=DataType.Table||GetLuaXTypeName(args[index])!="table")throw new ScriptRuntimeException("Expected a dense user ID array.");
                var table=args[index].Table;if(table.Length>10000||table.Pairs.Any(pair=>pair.Key.Type!=DataType.Number||pair.Key.Number<1||pair.Key.Number>table.Length||Math.Truncate(pair.Key.Number)!=pair.Key.Number))throw new ScriptRuntimeException("Expected a dense user ID array.");
                var ids=new List<long>();for(var i=1;i<=table.Length;i++){var value=table.Get(i);if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number<0||value.Number>9007199254740991d||Math.Truncate(value.Number)!=value.Number)throw new ScriptRuntimeException("Expected finite integral user IDs.");ids.Add((long)value.Number);}
                var data=node.LocalAudioGraph??new LocalAudioGraphData();data.AccessList=ids;node.LocalAudioGraph=data;return DynValue.Nil;
            }));
        }
    }
}
