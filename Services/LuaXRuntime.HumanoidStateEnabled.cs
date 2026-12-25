using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly HashSet<string> LocalHumanoidStateNames = new(StringComparer.Ordinal)
    { "FallingDown", "Ragdoll", "GettingUp", "Jumping", "Swimming", "Freefall", "Flying", "Landed", "Running", "RunningNoPhysics", "StrafingNoPhysics", "Climbing", "Seated", "PlatformStanding", "Dead", "Physics", "None" };
    private readonly Dictionary<string, HashSet<string>> disabledHumanoidStates = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<ScriptCallback>> humanoidStateEnabledChangedCallbacks = new(StringComparer.Ordinal);

    private void InstallHumanoidStateEnabledMethods(SceneNode node, Table instance)
    {
        instance.Set("GetStateEnabled", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (!IsLiveInstance(node, instance) || args.Count != index + 1 || !ReadHumanoidStateEnum(args[index], out var state))
                return DynValue.Nil;
            return DynValue.NewBoolean(!disabledHumanoidStates.TryGetValue(node.Id, out var disabled) || !disabled.Contains(state));
        }));
        instance.Set("SetStateEnabled", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (!IsLiveInstance(node, instance) || args.Count != index + 2 || !ReadHumanoidStateEnum(args[index], out var state) || args[index + 1].Type != DataType.Boolean)
                return DynValue.Nil;
            var enabled = args[index + 1].Boolean;
            var previous = IsLocalHumanoidStateEnabled(node, state);
            if (previous == enabled) return DynValue.Nil;
            if (enabled)
            {
                if (disabledHumanoidStates.TryGetValue(node.Id, out var disabled))
                {
                    disabled.Remove(state);
                    if (disabled.Count == 0) disabledHumanoidStates.Remove(node.Id);
                }
            }
            else
            {
                if (!disabledHumanoidStates.TryGetValue(node.Id, out var disabled)) disabledHumanoidStates[node.Id] = disabled = new HashSet<string>(StringComparer.Ordinal);
                disabled.Add(state);
                if (state == "Jumping" && node.Jump) SetPropertyValue(node, "Jump", DynValue.False);
            }
            if (humanoidStateEnabledChangedCallbacks.TryGetValue(node.Id, out var callbacks))
                foreach (var callback in callbacks.ToArray()) StartConnectedInteractionCallback(callback, DynValue.NewString(state), DynValue.NewBoolean(enabled));
            return DynValue.Nil;
        }));
        var enabledChanged = new Table(script);
        runtimeTypeTags.Add(enabledChanged, new LuaXTypeTag("RBXScriptSignal"));
        enabledChanged.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var index = args.Count > 0 && args[0].Type == DataType.Table && ReferenceEquals(args[0].Table, enabledChanged) ? 1 : 0;
            return args.Count == index + 1 && args[index].Type == DataType.Function && IsLiveInstance(node, instance)
                ? ConnectScriptCallback(humanoidStateEnabledChangedCallbacks, node.Id, args[index], "StateEnabledChanged") : DynValue.Nil;
        }));
        instance.Set("StateEnabledChanged", DynValue.NewTable(enabledChanged));
    }

    private static bool ReadHumanoidStateEnum(DynValue value, out string state)
    {
        state = value.Type == DataType.String ? value.String : string.Empty;
        return value.Type == DataType.String && LocalHumanoidStateNames.Contains(state);
    }

    private bool IsLocalHumanoidStateEnabled(SceneNode node, string state) =>
        !disabledHumanoidStates.TryGetValue(node.Id, out var disabled) || !disabled.Contains(state);

    private DynValue SetLocalHumanoidJump(SceneNode node, DynValue value)
    {
        if (value.Type != DataType.Boolean || !ReferenceEquals(FindNode(node.Id), node)) return DynValue.Nil;
        var requested = value.Boolean;
        if (requested && (node.PlatformStand || !IsLocalHumanoidStateEnabled(node, "Jumping")))
            requested = false;
        if (node.Jump == requested) return DynValue.Nil;
        node.Jump = requested;
        NotifyPropertyChanged(node, "Jump", DynValue.NewBoolean(requested));
        return DynValue.Nil;
    }
}
