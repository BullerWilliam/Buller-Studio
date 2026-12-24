using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string, (SceneNode Root, Vector3 Velocity)> humanoidFloorVelocityCache = new(StringComparer.Ordinal);

    private void RegisterHumanoidRelativeFloorVelocity(SceneNode humanoid, Table instance, SceneNode? floor)
    {
        if (TryGetHumanoidRoot(humanoid, out var initialRoot)
            && IsHumanoidInWorkspace(humanoid) && IsHumanoidInWorkspace(initialRoot))
            CaptureHumanoidFloorVelocity(humanoid, initialRoot, humanoidStates.GetValueOrDefault(humanoid.Id), floor);

        instance.Set("GetRelativeVelocityAtFloor", DynValue.NewCallback((_, args) =>
        {
            var index = SearchArgumentIndex(instance, args);
            if (!IsLiveInstance(humanoid, instance) || args.Count != index)
                throw new ScriptRuntimeException("Humanoid:GetRelativeVelocityAtFloor expects no arguments on a live Humanoid.");
            if (!TryGetHumanoidRoot(humanoid, out var root) || !IsHumanoidInWorkspace(humanoid) || !IsHumanoidInWorkspace(root))
            {
                humanoidFloorVelocityCache.Remove(humanoid.Id);
                return VectorValue([0, 0, 0]);
            }
            CaptureHumanoidFloorVelocity(humanoid, root, GetHumanoidStateName(humanoid), GetHumanoidFloorPart(humanoid));
            var floorVelocity = humanoidFloorVelocityCache.TryGetValue(humanoid.Id, out var cached)
                && ReferenceEquals(cached.Root, root) ? cached.Velocity : Vector3.Zero;
            if (!TryReadLocalFloorLinearVelocity(root, out var rootVelocity)) return VectorValue([0, 0, 0]);
            var relative = rootVelocity - floorVelocity;
            return VectorValue(IsFinite(relative) ? VectorArray(relative) : [0, 0, 0]);
        }));
    }

    private static bool TryReadLocalFloorLinearVelocity(SceneNode part, out Vector3 velocity)
    {
        velocity = Vector3.Zero;
        if (part.Anchored) return true;
        if (part.Velocity.Length < 3 || !part.Velocity.All(float.IsFinite)) return false;
        velocity = new Vector3(part.Velocity[0], part.Velocity[1], part.Velocity[2]);
        return true;
    }

    private void CaptureHumanoidFloorVelocity(SceneNode humanoid, SceneNode root, string? state, SceneNode? floor)
    {
        if (humanoidFloorVelocityCache.TryGetValue(humanoid.Id, out var previous) && !ReferenceEquals(previous.Root, root))
            humanoidFloorVelocityCache.Remove(humanoid.Id);
        if (state is not ("Running" or "Landed") || floor is null || !TryReadLocalFloorLinearVelocity(floor, out var velocity)) return;
        humanoidFloorVelocityCache[humanoid.Id] = (root, velocity);
    }

    private void ObserveHumanoidFloorVelocity(SceneNode humanoid, string state, SceneNode? floor, HashSet<SceneNode> worldNodes)
    {
        if (!worldNodes.Contains(humanoid) || !TryGetHumanoidRoot(humanoid, out var root) || !worldNodes.Contains(root))
        {
            humanoidFloorVelocityCache.Remove(humanoid.Id);
            return;
        }
        if (simulationPaused) return;
        CaptureHumanoidFloorVelocity(humanoid, root, state, floor);
    }

    private void PruneHumanoidFloorVelocitySnapshots(HashSet<SceneNode> worldNodes)
    {
        if (humanoidFloorVelocityCache.Count == 0) return;
        var ids = worldNodes.Where(node => node.Type == "Humanoid").Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in humanoidFloorVelocityCache.Keys.Where(id => !ids.Contains(id)).ToArray())
            humanoidFloorVelocityCache.Remove(id);
    }
}
