using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

/// <summary>
/// Local authoring for the API's creatable StateMachineTransitionDefinition.
/// This deliberately stores references and metadata only; it does not attempt
/// to run Roblox's animation state-machine solver.
/// </summary>
public sealed partial class LuaXRuntime
{
    private static bool IsStateMachineTransitionProperty(SceneNode node, string name) =>
        node.Type == "StateMachineTransitionDefinition" &&
        name.ToLowerInvariant() is "from" or "priority" or "to" or "transitionid";

    private DynValue GetStateMachineTransitionProperty(SceneNode node, string name) => name.ToLowerInvariant() switch
    {
        "from" => GetObjectValueReference(node.StateMachineFromId ?? string.Empty),
        "to" => GetObjectValueReference(node.StateMachineToId ?? string.Empty),
        "priority" => DynValue.NewNumber(node.StateMachinePriority),
        "transitionid" => DynValue.NewString(node.StateMachineTransitionId ?? string.Empty),
        _ => DynValue.Nil
    };

    private DynValue SetStateMachineTransitionProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance))
            throw new ScriptRuntimeException("StateMachineTransitionDefinition is not live.");

        var canonical = name.ToLowerInvariant() switch
        {
            "from" => "From",
            "to" => "To",
            "priority" => "Priority",
            "transitionid" => "TransitionId",
            _ => string.Empty
        };
        if (canonical is "From" or "To")
        {
            if (!value.IsNil() && (value.Type != DataType.Table || ReadLiveInstance(value) is not { } target))
                throw new ScriptRuntimeException($"StateMachineTransitionDefinition.{canonical} expects an Instance or nil.");
            var targetId = value.IsNil() ? null : ReadLiveInstance(value)!.Id;
            if (canonical == "From" && node.StateMachineFromId == targetId || canonical == "To" && node.StateMachineToId == targetId)
                return DynValue.Nil;
            if (canonical == "From") node.StateMachineFromId = targetId;
            else node.StateMachineToId = targetId;
        }
        else if (canonical == "Priority")
        {
            if (value.Type != DataType.Number || !double.IsFinite(value.Number) || Math.Truncate(value.Number) != value.Number || value.Number < int.MinValue || value.Number > int.MaxValue)
                throw new ScriptRuntimeException("StateMachineTransitionDefinition.Priority expects an integer.");
            var next = (int)value.Number;
            if (node.StateMachinePriority == next) return DynValue.Nil;
            node.StateMachinePriority = next;
        }
        else
        {
            if (value.Type != DataType.String || value.String.Length > 128)
                throw new ScriptRuntimeException("StateMachineTransitionDefinition.TransitionId expects a string up to 128 characters.");
            if ((node.StateMachineTransitionId ?? string.Empty) == value.String) return DynValue.Nil;
            node.StateMachineTransitionId = value.String;
        }
        // Keep these members on the protected __index path. Writing a raw
        // table key here would shadow the getter and bypass later reads.
        var current = GetStateMachineTransitionProperty(node, canonical);
        NotifyPropertyChanged(node, canonical, current);
        return DynValue.Nil;
    }
}
