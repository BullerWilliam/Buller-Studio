using BullerStudio.Models;
using WattleScript.Interpreter;
namespace BullerStudio.Services;
public sealed partial class LuaXRuntime
{
    private static bool IsAnimationBindingProperty(string name) => name is "SlotName" or "Target";
    private void InstallAnimationBinding(SceneNode node, Table instance)
    {
        node.AnimationBinding ??= new AnimationBindingData();
    }
    private DynValue GetAnimationBindingProperty(SceneNode node, string property) => property switch
    {
        "SlotName" => DynValue.NewString((node.AnimationBinding ??= new()).SlotName),
        "Target" => GetAnimationBindingTarget(node),
        _ => DynValue.Nil
    };
    private DynValue GetAnimationBindingTarget(SceneNode node)
    {
        var id = node.AnimationBinding?.TargetId;
        if (string.IsNullOrEmpty(id)) return DynValue.Nil;
        if (FindNode(id) is { } target && instances.TryGetValue(target.Id, out var instance) && IsLiveInstance(target, instance)) return DynValue.NewTable(instance);
        node.AnimationBinding!.TargetId = null;
        return DynValue.Nil;
    }
    private void ClearAnimationBindingTargets(IReadOnlySet<string> removedIds)
    {
        foreach (var binding in KnownNodes().Where(n => n.Type == "AnimationBinding" && !removedIds.Contains(n.Id) && n.AnimationBinding?.TargetId is { Length: > 0 } && removedIds.Contains(n.AnimationBinding.TargetId)).ToArray())
        {
            if (!instances.TryGetValue(binding.Id, out var instance) || !IsLiveInstance(binding, instance)) continue;
            if (binding.AnimationBinding?.TargetId is not { } targetId || !removedIds.Contains(targetId)) continue;
            binding.AnimationBinding.TargetId = null;
            NotifyPropertyChanged(binding, "Target", DynValue.Nil);
        }
    }
    private DynValue SetAnimationBinding(SceneNode node, string property, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance)) throw new ScriptRuntimeException("AnimationBinding is no longer live.");
        var data = node.AnimationBinding ??= new AnimationBindingData();
        if (property == "SlotName")
        {
            if (value.Type != DataType.String) throw new ScriptRuntimeException("AnimationBinding.SlotName expects string.");
            if (data.SlotName == value.String) return DynValue.Nil;
            data.SlotName = value.String;
            NotifyPropertyChanged(node, "SlotName", value);
            return DynValue.Nil;
        }
        var target = value.IsNil() ? null : ReadLiveInstance(value);
        if (!value.IsNil() && target is null) throw new ScriptRuntimeException("AnimationBinding.Target expects live Instance or nil.");
        var nextId = target?.Id;
        if (string.Equals(data.TargetId, nextId, StringComparison.Ordinal)) return DynValue.Nil;
        data.TargetId = nextId;
        var reference = GetAnimationBindingTarget(node);
        NotifyPropertyChanged(node, "Target", reference);
        return DynValue.Nil;
    }
}
