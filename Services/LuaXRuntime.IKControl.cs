using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallIKControlTypes(Table enums)
    {
        var table = new Table(script);
        foreach (var type in IKControlData.Types) table.Set(type, DynValue.NewString(type));
        enums.Set("IKControlType", DynValue.NewTable(table));
    }

    private static string? IKControlProperty(SceneNode node, string name) =>
        node.Type == "IKControl" ? IKControlData.Properties.FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue GetIKControlProperty(SceneNode node, string name)
    {
        var data = node.IKControl ?? new IKControlData();
        if (IKControlData.References.Contains(name)) return GetObjectValueReference(data.ReferenceIds.GetValueOrDefault(name, string.Empty));
        return name switch
        {
            "Enabled" => DynValue.NewBoolean(node.Enabled),
            "Priority" => DynValue.NewNumber(data.Priority),
            "SmoothTime" => DynValue.NewNumber(data.SmoothTime),
            "Weight" => DynValue.NewNumber(data.Weight),
            "Type" => DynValue.NewString(data.Type),
            "Offset" => MakeCFrame([.. data.Offset]),
            "EndEffectorOffset" => MakeCFrame([.. data.EndEffectorOffset]),
            _ => DynValue.Nil
        };
    }

    private DynValue SetIKControlProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.IKControl ?? new IKControlData();
        if (IKControlData.References.Contains(name))
        {
            var reference = value.IsNil() ? null : ReadLiveInstance(value);
            if (!value.IsNil() && (reference is null || !IKControlData.ValidReference(name, reference)))
                throw new ScriptRuntimeException("Invalid IKControl reference type.");
            var id = reference?.Id ?? string.Empty;
            if (data.ReferenceIds.GetValueOrDefault(name, string.Empty) == id) return DynValue.Nil;
            data.ReferenceIds[name] = id;
        }
        else
        {
            switch (name)
            {
                case "Enabled" when value.Type == DataType.Boolean:
                    if (node.Enabled == value.Boolean) return DynValue.Nil;
                    node.Enabled = value.Boolean; break;
                case "Type" when value.Type == DataType.String && IKControlData.Types.Contains(value.String):
                    if (data.Type == value.String) return DynValue.Nil;
                    data.Type = value.String; break;
                case "Priority" when value.Type == DataType.Number && double.IsFinite(value.Number) && value.Number >= int.MinValue && value.Number <= int.MaxValue && Math.Truncate(value.Number) == value.Number:
                    if (data.Priority == (int)value.Number) return DynValue.Nil;
                    data.Priority = (int)value.Number; break;
                case "SmoothTime" when value.Type == DataType.Number && double.IsFinite(value.Number) && value.Number >= 0 && value.Number <= float.MaxValue:
                    if (data.SmoothTime == (float)value.Number) return DynValue.Nil;
                    data.SmoothTime = (float)value.Number; break;
                case "Weight" when value.Type == DataType.Number && double.IsFinite(value.Number):
                    var weight = (float)Math.Clamp(value.Number, 0, 1);
                    if (data.Weight == weight) return DynValue.Nil;
                    data.Weight = weight; break;
                case "Offset" or "EndEffectorOffset" when IsTypedValue(value, "CFrame") && cframeComponents.TryGetValue(value.Table, out var components) && components.All(float.IsFinite):
                    var previous = name == "Offset" ? data.Offset : data.EndEffectorOffset;
                    if (previous.SequenceEqual(components)) return DynValue.Nil;
                    if (name == "Offset") data.Offset = [.. components]; else data.EndEffectorOffset = [.. components]; break;
                default: throw new ScriptRuntimeException("Invalid IKControl property value.");
            }
        }
        node.IKControl = data;
        NotifyPropertyChanged(node, name, GetIKControlProperty(node, name));
        return DynValue.Nil;
    }

    private SceneNode[] LocalIKChain(SceneNode node)
    {
        if (node.IKControl is not { } config || FindParentNode(node) is not { } controller
            || controller.Type is not ("Humanoid" or "AnimationController") || !controller.Children.Any(child => child.Type == "Animator" && instances.ContainsKey(child.Id))
            || FindParentNode(controller) is not { Type: "Model" } rig) return [];
        SceneNode? Resolve(string name) => FindNode(config.ReferenceIds.GetValueOrDefault(name, string.Empty)) is { } item && instances.ContainsKey(item.Id) ? item : null;
        var root = Resolve("ChainRoot");
        var end = Resolve("EndEffector");
        if (root is null || end is null || Resolve("Target") is null) return [];
        var rigNodes = GameProjectStore.Flatten(rig.Children).Where(item => instances.ContainsKey(item.Id)).ToArray();
        var ids = rigNodes.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        if (!ids.Contains(root.Id) || !ids.Contains(end.Id)) return [];
        var incoming = rigNodes.Where(item => item.Type == "Motor6D" && item.Enabled && item.Part0.Length > 0 && item.Part1.Length > 0)
            .GroupBy(item => item.Part1).ToDictionary(group => group.Key, group => group.Select(item => item.Part0).Distinct().ToArray());
        if (end.Type == "Motor6D") end = FindNode(end.Part1);
        var chain = new List<SceneNode>();
        var seen = new HashSet<string>();
        for (var current = end; current is not null && ids.Contains(current.Id) && seen.Add(current.Id);)
        {
            chain.Add(current);
            if (current.Id == root.Id) { chain.Reverse(); return chain.ToArray(); }
            if (SceneNodeTypes.IsAttachment(current)) current = FindParentNode(current);
            else if (IsBasePart(current) && incoming.TryGetValue(current.Id, out var parents) && parents.Length == 1) current = FindNode(parents[0]);
            else return [];
        }
        return [];
    }

    private void InstallIKControl(SceneNode node, Table instance)
    {
        instance.Set("GetChainCount", DynValue.NewCallback((_, _) => DynValue.NewNumber(IsLiveInstance(node, instance) ? Math.Max(0, LocalIKChain(node).Length - 1) : 0)));
        instance.Set("GetChainLength", DynValue.NewCallback((_, _) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.NewNumber(0);
            var chain = LocalIKChain(node);
            double distance = 0;
            float[]? previous = null;
            foreach (var item in chain)
            {
                var success = SceneNodeTypes.IsAttachment(item) ? TryGetAttachmentWorldFrame(item, out var frame) : TryReadLiveAttachmentFrame(item, out frame);
                if (!success) return DynValue.NewNumber(0);
                if (previous is not null)
                {
                    double x = (double)frame[0] - previous[0], y = (double)frame[1] - previous[1], z = (double)frame[2] - previous[2];
                    distance += Math.Sqrt(x * x + y * y + z * z);
                }
                previous = frame;
            }
            return DynValue.NewNumber(distance);
        }));
    }
}
