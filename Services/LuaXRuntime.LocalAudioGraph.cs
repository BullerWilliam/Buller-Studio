using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalAudioEdge(SceneNode Wire, SceneNode Source, SceneNode Target, Table WireTable, Table SourceTable, Table TargetTable);
    private Dictionary<string, LocalAudioEdge> localAudioEdges = new(StringComparer.Ordinal);

    private static string? LocalAudioProperty(SceneNode node, string name) =>
        (node.Type == "Wire" ? LocalAudioGraphData.WireProperties : node.Type == "AudioFader" ? ["Bypass", "Volume"] : node.Type == "AudioDistortion" ? ["Bypass", "Level"] : [])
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
                || config.SourceName != "Output" || config.TargetName != "Input"
                || !nodes.TryGetValue(config.SourceId, out var source) || !LocalAudioGraphData.IsEffect(source)
                || !nodes.TryGetValue(config.TargetId, out var target) || !LocalAudioGraphData.IsEffect(target)
                || WouldCycle(source.Id, target.Id)) continue;
            next[id] = new LocalAudioEdge(wire, source, target, instances[id], instances[source.Id], instances[target.Id]);
            if (!adjacency.TryGetValue(source.Id, out var children)) adjacency[source.Id] = children = new HashSet<string>();
            children.Add(target.Id);
        }
        localAudioEdges = next;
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
        Dispatch(edge.Source, "Output", edge.TargetTable);
        Dispatch(edge.Target, "Input", edge.SourceTable);
    }

    private DynValue GetLocalAudioProperty(SceneNode node, string name)
    {
        var data = node.LocalAudioGraph ?? new LocalAudioGraphData();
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
            "Volume" => DynValue.NewNumber(data.Volume),
            "Level" => DynValue.NewNumber(data.Level),
            _ => DynValue.Nil
        };
    }

    private DynValue SetLocalAudioProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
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
            default: throw new ScriptRuntimeException("Invalid or read-only graph property.");
        }
        node.LocalAudioGraph = data;
        if (node.Type == "Wire") RefreshLocalAudioEdges(true);
        NotifyPropertyChanged(node, name, GetLocalAudioProperty(node, name));
        return DynValue.Nil;
    }

    private void InstallLocalAudioGraph(SceneNode node, Table instance)
    {
        if (!LocalAudioGraphData.IsEffect(node)) return;
        foreach (var method in new[] { "GetInputPins", "GetOutputPins" })
            instance.Set(method, DynValue.NewCallback((_, _) =>
            {
                if (!IsLiveInstance(node, instance)) return DynValue.Nil;
                var pins = new Table(script);
                pins.Set(1, DynValue.NewString(method == "GetInputPins" ? "Input" : "Output"));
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
                if (pin == "Input" && edge.Target.Id == node.Id || pin == "Output" && edge.Source.Id == node.Id)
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
    }
}
