using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string, List<ScriptCallback>> humanoidJumpingCallbacks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<ScriptCallback>> humanoidFreeFallingCallbacks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<ScriptCallback>> humanoidPlatformStandingCallbacks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> humanoidAirObservedStates = new(StringComparer.Ordinal);

    private bool IsHumanoidInWorkspace(SceneNode humanoid) =>
        GameProjectStore.Flatten(project.Workspace.Children).Any(node => ReferenceEquals(node, humanoid));

    private void RegisterHumanoidAirStateSignals(SceneNode humanoid, Table instance)
    {
        if (IsHumanoidInWorkspace(humanoid) && humanoidStates.TryGetValue(humanoid.Id, out var initial))
            humanoidAirObservedStates[humanoid.Id] = initial;
        instance.Set("Jumping", DynValue.NewTable(CreateHumanoidAirStateSignal(humanoid, instance, "Jumping", humanoidJumpingCallbacks)));
        instance.Set("FreeFalling", DynValue.NewTable(CreateHumanoidAirStateSignal(humanoid, instance, "FreeFalling", humanoidFreeFallingCallbacks)));
        instance.Set("PlatformStanding", DynValue.NewTable(CreateHumanoidAirStateSignal(humanoid, instance, "PlatformStanding", humanoidPlatformStandingCallbacks)));
    }

    private Table CreateHumanoidAirStateSignal(SceneNode humanoid, Table instance, string name, Dictionary<string, List<ScriptCallback>> registry)
    {
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(signal, args);
            return IsLiveInstance(humanoid, instance) && args.Count == index + 1
                ? ConnectScriptCallback(registry, humanoid.Id, args[index], $"Humanoid.{name}")
                : DynValue.Nil;
        }));
        signal.ReadOnly = true;
        return signal;
    }

    private void PruneHumanoidAirStateSnapshots(HashSet<SceneNode> worldNodes)
    {
        if (humanoidAirObservedStates.Count == 0) return;
        var ids = worldNodes.Where(node => node.Type == "Humanoid").Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in humanoidAirObservedStates.Keys.Where(id => !ids.Contains(id)).ToArray())
            humanoidAirObservedStates.Remove(id);
    }

    private void ObserveHumanoidAirState(SceneNode humanoid, bool wasInWorld, string state)
    {
        if (!wasInWorld || !instances.TryGetValue(humanoid.Id, out var instance))
        {
            humanoidAirObservedStates.Remove(humanoid.Id);
            return;
        }
        if (simulationPaused) return;
        var hasPrevious = humanoidAirObservedStates.TryGetValue(humanoid.Id, out var previous);
        if (hasPrevious && previous == state) return;
        if (!IsHumanoidInWorkspace(humanoid))
        {
            humanoidAirObservedStates.Remove(humanoid.Id);
            return;
        }
        humanoidAirObservedStates[humanoid.Id] = state;
        if (!hasPrevious) return;
        EmitHumanoidAirState(humanoid, instance, previous!, false);
        EmitHumanoidAirState(humanoid, instance, state, true);
    }

    private void EmitHumanoidAirState(SceneNode humanoid, Table instance, string state, bool active)
    {
        var registry = state switch
        {
            "Jumping" => humanoidJumpingCallbacks,
            "Freefall" => humanoidFreeFallingCallbacks,
            "PlatformStanding" => humanoidPlatformStandingCallbacks,
            _ => null
        };
        if (registry is null || !registry.TryGetValue(humanoid.Id, out var callbacks)
            || !IsLiveInstance(humanoid, instance) || !IsHumanoidInWorkspace(humanoid)) return;
        foreach (var callback in callbacks.ToArray())
            StartConnectedInteractionCallback(callback, DynValue.NewBoolean(active));
    }

    private void ResetHumanoidAirStateSignals()
    {
        DisconnectCallbacksInRegistry(humanoidJumpingCallbacks);
        DisconnectCallbacksInRegistry(humanoidFreeFallingCallbacks);
        DisconnectCallbacksInRegistry(humanoidPlatformStandingCallbacks);
        humanoidJumpingCallbacks.Clear();
        humanoidFreeFallingCallbacks.Clear();
        humanoidPlatformStandingCallbacks.Clear();
        humanoidAirObservedStates.Clear();
    }

    private void DisconnectHumanoidAirStateSignals(string id)
    {
        DisconnectCallbacksForNode(humanoidJumpingCallbacks, id);
        DisconnectCallbacksForNode(humanoidFreeFallingCallbacks, id);
        DisconnectCallbacksForNode(humanoidPlatformStandingCallbacks, id);
        humanoidAirObservedStates.Remove(id);
    }

    private void RemoveHumanoidAirStateCallbacksOwnedBy(HashSet<string> scriptIds)
    {
        RemoveCallbacksOwnedBy(scriptIds, humanoidJumpingCallbacks);
        RemoveCallbacksOwnedBy(scriptIds, humanoidFreeFallingCallbacks);
        RemoveCallbacksOwnedBy(scriptIds, humanoidPlatformStandingCallbacks);
    }
}
