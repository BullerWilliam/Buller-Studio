using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<SceneNode, (SceneNode Root, Vector3 Input)> humanoidInputIntent = new(ReferenceEqualityComparer.Instance);

    public void SetLocalHumanoidMoveInput(SceneNode humanoid, SceneNode root, Vector3 input)
    {
        humanoidScriptMoveIntent.Remove(humanoid);
        if (humanoid.Type != "Humanoid" || !TryGetHumanoidRoot(humanoid, out var currentRoot)
            || !ReferenceEquals(root, currentRoot) || !IsHumanoidInWorkspace(humanoid) || !IsHumanoidInWorkspace(root)
            || humanoid.Health <= 0 || humanoid.PlatformStand || !IsFinite(input))
        {
            humanoidInputIntent.Remove(humanoid);
            return;
        }
        input.Y = 0;
        if (input.LengthSquared() > 1) input = Vector3.Normalize(input);
        humanoidInputIntent[humanoid] = (root, input);
    }

    private void RegisterHumanoidMoveVelocity(SceneNode humanoid, Table instance)
    {
        instance.Set("GetMoveVelocity", DynValue.NewCallback((_, args) =>
        {
            var index = SearchArgumentIndex(instance, args);
            if (!IsLiveInstance(humanoid, instance) || args.Count != index)
                throw new ScriptRuntimeException("Humanoid:GetMoveVelocity expects no arguments on a live Humanoid.");
            var speed = instance.Get("WalkSpeed");
            var walkSpeed = speed.Type == DataType.Number && double.IsFinite(speed.Number)
                ? (float)Math.Clamp(speed.Number, 0, 1000) : humanoid.WalkSpeed;
            return VectorValue(VectorArray(ReadHumanoidMoveVelocity(humanoid, walkSpeed)));
        }));
    }

    private Vector3 ReadHumanoidMoveVelocity(SceneNode humanoid, float walkSpeed)
    {
        if (!TryGetHumanoidRoot(humanoid, out var root) || !IsHumanoidInWorkspace(humanoid) || !IsHumanoidInWorkspace(root)
            || humanoid.Health <= 0 || humanoid.PlatformStand || IsHumanoidSeated(humanoid))
        {
            humanoidInputIntent.Remove(humanoid);
            humanoidScriptMoveIntent.Remove(humanoid);
            return Vector3.Zero;
        }
        Vector3 input;
        if (humanoidMoveTargets.TryGetValue(humanoid.Id, out var target))
        {
            if(!TryResolveLocalWalkTarget(target,out var destination))return Vector3.Zero;
            var horizontal = new Vector3(destination.X - root.Position[0], 0, destination.Z - root.Position[2]);
            var verticalOffset = destination.Y + root.Size[1] * .5f - root.Position[1];
            if (!IsFinite(horizontal) || target.Elapsed >= 8 || horizontal.LengthSquared() <= .0001f
                || (horizontal.Length() <= 1 && Math.Abs(verticalOffset) <= Math.Max(2, root.Size[1] * .5f)))
                return Vector3.Zero;
            input = Vector3.Normalize(horizontal);
        }
        else if(TryGetLocalScriptMove(humanoid,root,out var scriptInput))input=scriptInput;
        else if (humanoidInputIntent.TryGetValue(humanoid, out var sample) && ReferenceEquals(sample.Root, root))
            input = sample.Input;
        else
        {
            humanoidInputIntent.Remove(humanoid);
            return Vector3.Zero;
        }
        var velocity = input * Math.Clamp(walkSpeed, 0, 1000);
        return IsFinite(velocity) ? velocity : Vector3.Zero;
    }

    private void PruneHumanoidMoveInput(HashSet<SceneNode> worldNodes)
    {
        foreach(var (humanoid,sample) in humanoidScriptMoveIntent.ToArray())
            if(!worldNodes.Contains(humanoid)||!worldNodes.Contains(sample.Root)||!TryGetLocalScriptMove(humanoid,sample.Root,out _))humanoidScriptMoveIntent.Remove(humanoid);
        foreach (var (humanoid, sample) in humanoidInputIntent.ToArray())
            if (!worldNodes.Contains(humanoid) || !worldNodes.Contains(sample.Root) || humanoid.Health <= 0 || humanoid.PlatformStand
                || !TryGetHumanoidRoot(humanoid, out var root) || !ReferenceEquals(sample.Root, root) || IsHumanoidSeated(humanoid))
                humanoidInputIntent.Remove(humanoid);
    }
}
