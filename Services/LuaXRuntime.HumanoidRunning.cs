using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string, List<ScriptCallback>> humanoidRunningCallbacks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> humanoidRunningSpeeds = new(StringComparer.Ordinal);

    private void RegisterHumanoidRunningSignal(SceneNode humanoid, Table instance)
    {
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(signal, args);
            return IsLiveInstance(humanoid, instance) && args.Count == index + 1
                ? ConnectScriptCallback(humanoidRunningCallbacks, humanoid.Id, args[index], "Humanoid.Running")
                : DynValue.Nil;
        }));
        signal.ReadOnly = true;
        instance.Set("Running", DynValue.NewTable(signal));
    }

    private void PruneHumanoidRunningSnapshots(HashSet<SceneNode> worldNodes)
    {
        if (humanoidRunningSpeeds.Count == 0) return;
        var ids = worldNodes.Where(node => node.Type == "Humanoid").Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in humanoidRunningSpeeds.Keys.Where(id => !ids.Contains(id)).ToArray())
            humanoidRunningSpeeds.Remove(id);
    }

    private float? ReadHumanoidRunningSpeed(SceneNode humanoid, string state, HashSet<SceneNode> worldNodes)
    {
        if (!worldNodes.Contains(humanoid)) return null;
        if (state != "Running" || !TryGetHumanoidRoot(humanoid, out var root)
            || root.Anchored || !worldNodes.Contains(root)) return 0;
        if (root.Velocity.Length < 3 || !root.Velocity.All(float.IsFinite)) return null;
        var x = (double)root.Velocity[0];
        var z = (double)root.Velocity[2];
        var speed = Math.Sqrt(x * x + z * z);
        return double.IsFinite(speed) && speed <= float.MaxValue ? (float)speed : null;
    }

    private void ObserveHumanoidRunningSpeed(SceneNode humanoid, bool wasInWorld, float? sample)
    {
        if (!wasInWorld || !instances.ContainsKey(humanoid.Id))
        {
            humanoidRunningSpeeds.Remove(humanoid.Id);
            return;
        }
        if (simulationPaused || sample is not { } speed
            || humanoidRunningSpeeds.GetValueOrDefault(humanoid.Id) == speed) return;
        if (!GameProjectStore.Flatten(project.Workspace.Children).Any(node => ReferenceEquals(node, humanoid)))
        {
            humanoidRunningSpeeds.Remove(humanoid.Id);
            return;
        }
        humanoidRunningSpeeds[humanoid.Id] = speed;
        if (!humanoidRunningCallbacks.TryGetValue(humanoid.Id, out var callbacks)) return;
        foreach (var callback in callbacks.ToArray())
            StartConnectedInteractionCallback(callback, DynValue.NewNumber(speed));
    }
}
