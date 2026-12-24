using System.Runtime.CompilerServices;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class LocalInputState(double[] value) { public double[] Value = value; }
    private readonly ConditionalWeakTable<SceneNode, LocalInputState> localInputStates = new();

    private void InstallInputActionEnums(Table enums)
    {
        foreach (var (name, values) in new[] { ("InputActionType", InputActionData.ActionTypes), ("InputBindingType", InputActionData.BindingTypes) })
        {
            var table = new Table(script);
            foreach (var value in values) table.Set(value, DynValue.NewString(value));
            enums.Set(name, DynValue.NewTable(table));
        }
    }

    private static string? InputActionProperty(SceneNode node, string name) =>
        (node.Type switch
        {
            "InputContext" => InputActionData.ContextProperties,
            "InputAction" => InputActionData.ActionProperties,
            "InputBinding" => InputActionData.BindingProperties,
            _ => []
        }).FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase));

    private DynValue GetInputActionProperty(SceneNode node, string name)
    {
        var data = node.InputAction ?? new InputActionData();
        return name switch
        {
            "Enabled" => DynValue.NewBoolean(node.Enabled),
            "Priority" => DynValue.NewNumber(data.Priority),
            "Sink" => DynValue.NewBoolean(data.Sink),
            "Type" => DynValue.NewString(data.GetTypeName(node)),
            "DisplayName" => DynValue.NewString(data.DisplayName),
            "KeyCode" => DynValue.NewString(data.KeyCode),
            "DisplayImage" => MakeUriContent(data.DisplayImageUri),
            "PreferredBinding" => GetObjectValueReference(LocalPreferredBinding(node)?.Id ?? string.Empty),
            _ => DynValue.Nil
        };
    }

    private static double[] NeutralInputState(string type) => type switch
    {
        "Direction2D" or "ViewportPosition" => [0, 0],
        "Direction3D" => [0, 0, 0],
        "CFrame" => SceneNode.IdentityCFrame().Select(v => (double)v).ToArray(),
        _ => [0]
    };

    private string InputStateType(SceneNode node) => (node.InputAction ?? new InputActionData()).GetTypeName(node);
    private LocalInputState InputState(SceneNode node) => localInputStates.GetValue(node, _ => new LocalInputState(NeutralInputState(InputStateType(node))));
    private DynValue InputStateValue(string type, double[] state) => type switch
    {
        "Bool" => DynValue.NewBoolean(state[0] != 0),
        "Direction1D" => DynValue.NewNumber(state[0]),
        "Direction2D" or "ViewportPosition" => Vector2Value(state.Select(v => (float)v).ToArray()),
        "Direction3D" => VectorValue(state.Select(v => (float)v).ToArray()),
        "CFrame" => MakeCFrame(state.Select(v => (float)v).ToArray()),
        _ => DynValue.Nil
    };

    private double[] ReadInputState(string type, DynValue value) => type switch
    {
        "Bool" when value.Type == DataType.Boolean => [value.Boolean ? 1 : 0],
        "Direction1D" when value.Type == DataType.Number && double.IsFinite(value.Number) => [value.Number],
        "Direction2D" or "ViewportPosition" when TryReadVector2(value, out var vector) => vector.Select(v => (double)v).ToArray(),
        "Direction3D" when TryReadVector3(value, out var vector) => [(double)vector.X, (double)vector.Y, (double)vector.Z],
        "CFrame" when IsTypedValue(value, "CFrame") && cframeComponents.TryGetValue(value.Table, out var components) && components.All(float.IsFinite) => components.Select(v => (double)v).ToArray(),
        _ => throw new ScriptRuntimeException("InputAction state type mismatch.")
    };

    private SceneNode? InputContextFor(SceneNode action)
    {
        for (var parent = FindParentNode(action); parent is not null; parent = FindParentNode(parent))
            if (parent.Type == "InputContext") return parent;
        return null;
    }

    private void FireInputStateSignal(SceneNode action, string eventName, params DynValue[] args)
    {
        if (propertyChangedSignalCallbacks.TryGetValue($"{action.Id}::property::{eventName}", out var callbacks))
            foreach (var callback in callbacks.ToArray()) StartConnectedInteractionCallback(callback, args);
    }

    private void UpdateInputState(SceneNode action, double[] next)
    {
        if (!instances.ContainsKey(action.Id)) return;
        var state = InputState(action);
        if (state.Value.SequenceEqual(next)) return;
        var type = InputStateType(action);
        state.Value = next;
        var value = InputStateValue(type, next);
        FireInputStateSignal(action, "StateChanged", value);
        if (type == "Bool" && state.Value.SequenceEqual(next))
            FireInputStateSignal(action, next[0] != 0 ? "Pressed" : "Released");
    }

    private void ResetInputState(SceneNode action) => UpdateInputState(action, NeutralInputState(InputStateType(action)));

    private DynValue SetInputActionProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.InputAction ?? new InputActionData();
        var before = GetInputActionProperty(node, name);
        var prompts = node.Type == "InputBinding" ? CaptureLocalInputPrompts() : null;
        switch (name)
        {
            case "Enabled" when value.Type == DataType.Boolean:
                if (before.Boolean == value.Boolean) return DynValue.Nil;
                node.Enabled = value.Boolean;
                if (!node.Enabled)
                {
                    if (node.Type == "InputAction") ResetInputState(node);
                    else
                        foreach (var action in GameProjectStore.Flatten(node.Children).Where(child => child.Type == "InputAction" && InputContextFor(child)?.Id == node.Id).ToArray())
                            ResetInputState(action);
                }
                break;
            case "Sink" when value.Type == DataType.Boolean:
                if (before.Boolean == value.Boolean) return DynValue.Nil;
                data.Sink = value.Boolean; break;
            case "Priority" when value.Type == DataType.Number && double.IsFinite(value.Number) && value.Number >= int.MinValue && value.Number <= int.MaxValue && Math.Truncate(value.Number) == value.Number:
                if (before.Number == value.Number) return DynValue.Nil;
                data.Priority = (int)value.Number; break;
            case "Type" when value.Type == DataType.String && (node.Type == "InputBinding" ? InputActionData.BindingTypes : InputActionData.ActionTypes).Contains(value.String):
                if (before.String == value.String) return DynValue.Nil;
                data.Type = value.String;
                localInputStates.Remove(node);
                break;
            case "DisplayName" when value.Type == DataType.String:
                if (before.String == value.String) return DynValue.Nil;
                data.DisplayName = value.String; break;
            case "KeyCode" when value.Type == DataType.String && SceneNodeTypes.KeyCodes.Contains(value.String):
                if (before.String == value.String) return DynValue.Nil;
                data.KeyCode = value.String; break;
            case "DisplayImage":
                if (value.Type != DataType.Table || !uriContents.TryGetValue(value.Table, out var content)) throw new ScriptRuntimeException("Expected empty or URI Content.");
                if (data.DisplayImageUri == content.Uri) return DynValue.Nil;
                data.DisplayImageUri = content.Uri;
                break;
            default: throw new ScriptRuntimeException("Invalid or read-only input action property.");
        }
        node.InputAction = data;
        NotifyPropertyChanged(node, name, GetInputActionProperty(node, name));
        if (prompts is not null) NotifyLocalInputPromptChanges(prompts);
        return DynValue.Nil;
    }

    private void InstallInputActions(SceneNode node, Table instance)
    {
        if (node.Type == "InputContext") return;
        if (node.Type == "InputAction")
        {
            foreach (var name in new[] { "Pressed", "Released", "StateChanged" })
            {
                var signal = new Table(script);
                runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
                signal.Set("Connect", DynValue.NewCallback((_, args) =>
                {
                    var i = args.Count > 0 && args[0].Type == DataType.Table && ReferenceEquals(args[0].Table, signal) ? 1 : 0;
                    return args.Count == i + 1 && args[i].Type == DataType.Function && IsLiveInstance(node, instance)
                        ? ConnectScriptCallback(propertyChangedSignalCallbacks, $"{node.Id}::property::{name}", args[i], name)
                        : DynValue.Nil;
                }));
                instance.Set(name, DynValue.NewTable(signal));
            }
            instance.Set("GetState", DynValue.NewCallback((_, _) => IsLiveInstance(node, instance)
                ? InputStateValue(InputStateType(node), InputState(node).Value) : DynValue.Nil));
        }
        instance.Set("Fire", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + 1) throw new ScriptRuntimeException("Fire expects one state.");
            var action = node;
            if (node.Type == "InputBinding")
            {
                if ((node.InputAction ?? new InputActionData()).GetTypeName(node) != "Scriptable") throw new ScriptRuntimeException("Only Scriptable bindings can Fire.");
                if (FindParentNode(node) is not { Type: "InputAction" } parent) throw new ScriptRuntimeException("InputBinding must be under InputAction.");
                action = parent;
            }
            var next = ReadInputState(InputStateType(action), args[index]);
            if (action.Enabled && InputContextFor(action)?.Enabled != false) UpdateInputState(action, next);
            return DynValue.Nil;
        }));
    }
}
