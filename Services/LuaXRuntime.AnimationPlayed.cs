using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record AnimationPlayedOwner(SceneNode Node, Table Animator, bool Fallback);

    private bool IsAnimationPlayedOwnerLive(AnimationPlayedOwner owner) => owner.Fallback
        ? owner.Node.Type == "Humanoid" && instances.ContainsKey(owner.Node.Id)
            && fallbackAnimatorTables.TryGetValue(owner.Node.Id, out var current) && ReferenceEquals(current, owner.Animator)
        : owner.Node.Type == "Animator" && IsLiveInstance(owner.Node, owner.Animator);

    private Table CreateAnimationPlayedSignal(SceneNode node, Table animator, bool fallback = false)
    {
        var owner = new AnimationPlayedOwner(node, animator, fallback);
        var signal = CreateRemoteSignal(node, "AnimationPlayed", () => IsAnimationPlayedOwnerLive(owner));
        signal.ReadOnly = true;
        return signal;
    }

    private AnimationPlayedOwner? ResolveAnimationPlayedOwner(SceneNode controller, Table receiver)
    {
        if (fallbackAnimatorTables.TryGetValue(controller.Id, out var fallback) && ReferenceEquals(receiver, fallback))
        {
            var owner = new AnimationPlayedOwner(controller, receiver, true);
            return IsAnimationPlayedOwnerLive(owner) ? owner : null;
        }
        if (ReadLiveInstance(DynValue.NewTable(receiver)) is { Type: "Animator" } animator)
            return new AnimationPlayedOwner(animator, receiver, false);
        if (!IsLiveInstance(controller, receiver)) return null;
        foreach (var child in controller.Children.Where(node => node.Type == "Animator"))
            if (instances.TryGetValue(child.Id, out var childAnimator))
                return new AnimationPlayedOwner(child, childAnimator, false);
        if (fallback is not null)
        {
            var owner = new AnimationPlayedOwner(controller, fallback, true);
            return IsAnimationPlayedOwnerLive(owner) ? owner : null;
        }
        return null;
    }

    private void FireAnimationPlayed(AnimationTrackState state)
    {
        if (state.AnimatorOwner is not { } owner || !IsAnimationPlayedOwnerLive(owner)
            || !bindableEventCallbacks.TryGetValue(RemoteSignalKey(owner.Node.Id, "AnimationPlayed"), out var listeners)) return;
        foreach (var connection in listeners.ToArray())
        {
            if (!connection.Connected || !IsTaskOwnerActive(connection.Owner)) continue;
            scheduledTasks.Add(new ScheduledTask(connection.Owner, script.CreateCoroutine(connection.Function),
                [DynValue.NewTable(state.Instance)], 0, true) { SourceConnection = connection });
        }
    }
}
