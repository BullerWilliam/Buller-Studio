using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string, List<ScriptCallback>> humanoidSeatedCallbacks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SceneNode?> humanoidObservedSeats = new(StringComparer.Ordinal);

    private void RegisterHumanoidSeatedSignal(SceneNode humanoid, Table instance)
    {
        if (IsHumanoidInWorkspace(humanoid))
            humanoidObservedSeats[humanoid.Id] = CharacterQuery.FindSeat(GameProjectStore.Flatten(project.Workspace.Children), humanoid);
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(signal, args);
            return IsLiveInstance(humanoid, instance) && args.Count == index + 1
                ? ConnectScriptCallback(humanoidSeatedCallbacks, humanoid.Id, args[index], "Humanoid.Seated")
                : DynValue.Nil;
        }));
        signal.ReadOnly = true;
        instance.Set("Seated", DynValue.NewTable(signal));
    }

    private Dictionary<string, SceneNode> CaptureLocalHumanoidSeats(SceneNode[] workspaceNodes)
    {
        var ids = workspaceNodes.Where(node => node.Type == "Humanoid").Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in humanoidObservedSeats.Keys.Where(id => !ids.Contains(id)).ToArray())
            humanoidObservedSeats.Remove(id);
        var seats = new Dictionary<string, SceneNode>(StringComparer.Ordinal);
        foreach (var node in workspaceNodes)
            if (node.Type is ("Seat" or "VehicleSeat") && ids.Contains(node.Occupant) && instances.ContainsKey(node.Id))
                seats.TryAdd(node.Occupant, node);
        return seats;
    }

    private bool TryGetLiveHumanoidSeat(SceneNode humanoid, SceneNode? seat, out Table seatInstance)
    {
        seatInstance = null!;
        if (seat is not { Type: "Seat" or "VehicleSeat" } || seat.Occupant != humanoid.Id
            || !instances.TryGetValue(seat.Id, out var current)
            || !GameProjectStore.Flatten(project.Workspace.Children).Any(node => ReferenceEquals(node, seat))) return false;
        seatInstance = current;
        return true;
    }

    private void ObserveHumanoidSeat(SceneNode humanoid, bool wasInWorld, SceneNode? sampledSeat)
    {
        if (!wasInWorld || !instances.TryGetValue(humanoid.Id, out var instance))
        {
            humanoidObservedSeats.Remove(humanoid.Id);
            return;
        }
        if (simulationPaused) return;
        var hasPrevious = humanoidObservedSeats.TryGetValue(humanoid.Id, out var previous);
        if (hasPrevious && ReferenceEquals(previous, sampledSeat)) return;
        if (!IsHumanoidInWorkspace(humanoid))
        {
            humanoidObservedSeats.Remove(humanoid.Id);
            return;
        }
        var seat = TryGetLiveHumanoidSeat(humanoid, sampledSeat, out _) ? sampledSeat : null;
        if (!hasPrevious)
        {
            humanoidObservedSeats[humanoid.Id] = seat;
            return;
        }
        if (ReferenceEquals(previous, seat)) return;
        humanoidObservedSeats[humanoid.Id] = null;
        if (previous is not null) EmitHumanoidSeated(humanoid, false, DynValue.Nil);
        if (seat is null || !IsLiveInstance(humanoid, instance) || !IsHumanoidInWorkspace(humanoid)
            || !TryGetLiveHumanoidSeat(humanoid, seat, out var seatTable)) return;
        humanoidObservedSeats[humanoid.Id] = seat;
        EmitHumanoidSeated(humanoid, true, DynValue.NewTable(seatTable));
    }

    private void EmitHumanoidSeated(SceneNode humanoid, bool active, DynValue seat)
    {
        if (!humanoidSeatedCallbacks.TryGetValue(humanoid.Id, out var callbacks)) return;
        foreach (var callback in callbacks.ToArray())
            StartConnectedInteractionCallback(callback, DynValue.NewBoolean(active), seat);
    }

    private void ResetHumanoidSeatedSignals()
    {
        DisconnectCallbacksInRegistry(humanoidSeatedCallbacks);
        humanoidSeatedCallbacks.Clear();
        humanoidObservedSeats.Clear();
    }

    private void DisconnectHumanoidSeatedSignals(string id)
    {
        DisconnectCallbacksForNode(humanoidSeatedCallbacks, id);
        humanoidObservedSeats.Remove(id);
    }
}
