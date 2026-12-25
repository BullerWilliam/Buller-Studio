using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] LocalAnimationNodeTypes = ["InvalidNode", "AddNode", "OverNode", "Blend1DNode", "Blend2DNode", "ClipNode", "GraphOutput", "MaskNode", "PrioritySelectNode", "RandomSequenceNode", "SelectNode", "SequenceNode", "SpeedNode", "SubtractNode", "OneShotNode", "CompositeNode", "StateMachineNode"];

    private static bool IsLocalAnimationValueProperty(SceneNode node,string name) => node.Type == "AnimationValueNodeDefinition" && (name.ToLowerInvariant() is "nodeid" or "nodetype");
    private static DynValue GetLocalAnimationValueProperty(SceneNode node,string name) => DynValue.NewString(name.Equals("NodeId",StringComparison.OrdinalIgnoreCase)?node.AnimationNodeId??"":node.AnimationNodeType??"Invalid");
    private DynValue SetLocalAnimationValueProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))throw new ScriptRuntimeException("AnimationValueNodeDefinition is not live.");
        if(value.Type!=DataType.String)throw new ScriptRuntimeException("AnimationValueNodeDefinition expects a typed string enum value.");
        var canonical=name.Equals("NodeId",StringComparison.OrdinalIgnoreCase)?"NodeId":"NodeType";
        if(canonical=="NodeId"){if(value.String.Length>128)throw new ScriptRuntimeException("NodeId exceeds local limit.");if(node.AnimationNodeId==value.String)return DynValue.Nil;node.AnimationNodeId=value.String;}
        else { if(value.String is not ("Invalid" or "Expression" or "FeatureMatching"))throw new ScriptRuntimeException("Invalid AnimationValueNodeType.");if(node.AnimationNodeType==value.String)return DynValue.Nil;node.AnimationNodeType=value.String;}
        NotifyPropertyChanged(node,canonical,GetLocalAnimationValueProperty(node,canonical));return DynValue.Nil;
    }

    private static bool IsLocalAnimationNodeProperty(SceneNode node,string name) =>
        node.Type=="AnimationNodeDefinition" && name.ToLowerInvariant() is "nodeid" or "nodetype";

    private static DynValue GetLocalAnimationNodeProperty(SceneNode node,string name) =>
        DynValue.NewString(name.Equals("NodeId",StringComparison.OrdinalIgnoreCase)?node.AnimationNodeId??string.Empty:node.AnimationNodeType??"InvalidNode");

    private DynValue SetLocalAnimationNodeProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))throw new ScriptRuntimeException("AnimationNodeDefinition is not live.");
        if(value.Type!=DataType.String)throw new ScriptRuntimeException("Animation node authoring expects string.");
        var canonical=name.Equals("NodeId",StringComparison.OrdinalIgnoreCase)?"NodeId":"NodeType";
        if(canonical=="NodeId")
        {
            if(value.String.Length>128)throw new ScriptRuntimeException("Animation node ID exceeds local limit.");
            if(node.AnimationNodeId==value.String)return DynValue.Nil;
            node.AnimationNodeId=value.String;
        }
        else
        {
            if(!LocalAnimationNodeTypes.Contains(value.String,StringComparer.Ordinal))throw new ScriptRuntimeException("Invalid AnimationNodeType.");
            if(node.AnimationNodeType==value.String)return DynValue.Nil;
            node.AnimationNodeType=value.String;
        }
        NotifyPropertyChanged(node,canonical,GetLocalAnimationNodeProperty(node,canonical));return DynValue.Nil;
    }

    private void InstallLocalAnimationNodeDefinition(SceneNode node, Table instance)
    {
        if (node.Type == "AnimationValueNodeDefinition") { node.AnimationNodeId ??= ""; node.AnimationNodeType ??= "Invalid"; return; }
        node.AnimationNodeId ??= string.Empty;
        node.AnimationNodeType ??= "InvalidNode"; node.AnimationInputPins ??= [];
        instance.Set("InputPinsChanged", DynValue.NewTable(CreateRemoteSignal(node, "InputPinsChanged")));
        instance.Set("AddInputPin", DynValue.NewCallback((_, args) =>
        {
            var i = GetInstanceMethodArgumentIndex(node, args); RequireAnimationNodeLive(node, instance, args, i, 1);
            var pin = args[i].String; if ((node.AnimationInputPins ??= []).Contains(pin, StringComparer.Ordinal)) return DynValue.Nil;
            if (string.IsNullOrWhiteSpace(pin) || pin.Length > 128 || (node.AnimationInputPins ??= []).Count >= 128) throw new ScriptRuntimeException("AnimationNodeDefinition input pin is invalid or exceeds local limits.");
            (node.AnimationInputPins ??= []).Add(pin); FireAnimationNodeSignal(node); return DynValue.Nil;
        }));
        instance.Set("RemoveInputPin", DynValue.NewCallback((_, args) =>
        {
            var i = GetInstanceMethodArgumentIndex(node, args); RequireAnimationNodeLive(node, instance, args, i, 1);
            if ((node.AnimationInputPins ??= []).Remove(args[i].String)) FireAnimationNodeSignal(node); return DynValue.Nil;
        }));
        instance.Set("GetOrderedInputPinNames", DynValue.NewCallback((_, args) =>
        {
            var i = GetInstanceMethodArgumentIndex(node, args); if (!IsLiveInstance(node, instance) || args.Count != i) throw new ScriptRuntimeException("AnimationNodeDefinition:GetOrderedInputPinNames expects no arguments on a live instance.");
            var result = new Table(script); for (var n = 0; n < (node.AnimationInputPins ??= []).Count; n++) result.Set(n + 1, DynValue.NewString((node.AnimationInputPins ??= [])[n])); return DynValue.NewTable(result);
        }));
        instance.Set("SetOrderedInputPinNames", DynValue.NewCallback((_, args) =>
        {
            var i = GetInstanceMethodArgumentIndex(node, args); if (!IsLiveInstance(node, instance) || args.Count != i + 1 || args[i].Type != DataType.Table || runtimeTypeTags.TryGetValue((Table)args[i].Table, out LuaXTypeTag? ignored)) throw new ScriptRuntimeException("SetOrderedInputPinNames expects a plain dense array.");
            var pins = args[i].Table.Pairs.OrderBy(pair => pair.Key.Number).ToArray(); if (pins.Length > 128 || pins.Any(pair => pair.Key.Type != DataType.Number || pair.Key.Number != Math.Truncate(pair.Key.Number) || pair.Key.Number < 1 || pair.Key.Number > pins.Length || pair.Value.Type != DataType.String || string.IsNullOrWhiteSpace(pair.Value.String) || pair.Value.String.Length > 128 || pins.Count(p => p.Value.String == pair.Value.String) != 1)) throw new ScriptRuntimeException("SetOrderedInputPinNames expects a bounded dense unique pin array.");
            var next = pins.Select(pair => pair.Value.String!).ToList(); if ((node.AnimationInputPins ??= []).SequenceEqual(next, StringComparer.Ordinal)) return DynValue.Nil; node.AnimationInputPins = next; FireAnimationNodeSignal(node); return DynValue.Nil;
        }));
    }

    private void FireAnimationNodeSignal(SceneNode node)
    {
        var key = RemoteSignalKey(node.Id, "InputPinsChanged");
        if (!bindableEventCallbacks.TryGetValue(key, out var listeners)) return;
        foreach (var connection in listeners.ToArray())
            if (connection.Connected && IsTaskOwnerActive(connection.Owner)) scheduledTasks.Add(new ScheduledTask(connection.Owner, script.CreateCoroutine(connection.Function), [], 0, true));
    }

    private void RequireAnimationNodeLive(SceneNode node, Table instance, CallbackArguments args, int index, int count)
    {
        if (!IsLiveInstance(node, instance) || !IsAnimationNodePinString(args, index, count)) throw new ScriptRuntimeException("AnimationNodeDefinition expects a live instance and pin string.");
    }
    private static bool IsAnimationNodePinString(CallbackArguments args, int index, int count) => args.Count == index + count && args[index].Type == DataType.String;
}
