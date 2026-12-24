using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly HashSet<string> sensingControllerParts = new(StringComparer.Ordinal);

    private void InstallControllerSensorEnums(Table enums)
    {
        foreach (var (name, values) in new[] { ("SensorMode", ControllerPartSensorData.Modes), ("SensorUpdateType", ControllerPartSensorData.UpdateTypes) })
        {
            var items = new Table(script);
            foreach (var value in values) items.Set(value, DynValue.NewString(value));
            enums.Set(name, DynValue.NewTable(items));
        }
    }

    private static string? ControllerSensorProperty(SceneNode node, string name) =>
        node.Type == "ControllerPartSensor" ? ControllerPartSensorData.Properties.FirstOrDefault(property => property.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue ReadControllerSensorProperty(SceneNode node, string name)
    {
        var data = node.ControllerPartSensor ?? new ControllerPartSensorData();
        return name switch
        {
            "SensorMode" => DynValue.NewString(data.SensorMode),
            "UpdateType" => DynValue.NewString(data.UpdateType),
            "SearchDistance" => DynValue.NewNumber(data.SearchDistance),
            "LadderSearchHeight" => DynValue.NewNumber(data.LadderSearchHeight),
            "LadderSearchOffset" => DynValue.NewNumber(data.LadderSearchOffset),
            "SensedPart" => FindNode(node.ObjectValueId) is { } part && IsBasePart(part) ? GetObjectValueReference(node.ObjectValueId) : DynValue.Nil,
            "SensedMaterial" => DynValue.NewString(data.SensedMaterial),
            "HitFrame" => MakeCFrame([.. data.HitFrame]),
            "HitNormal" => VectorValue([.. data.HitNormal]),
            _ => DynValue.Nil
        };
    }

    private DynValue GetControllerSensorProperty(SceneNode node, string name)
    {
        if (ControllerPartSensorData.OutputProperties.Contains(name)) UpdateLocalControllerSensor(node);
        return ReadControllerSensorProperty(node, name);
    }

    private void NotifyControllerSensorOutputs(SceneNode node, IReadOnlyList<string> changed)
    {
        if (changed.Count == 0) return;
        foreach (var property in changed)
            if (instances.ContainsKey(node.Id)) NotifyPropertyChanged(node, property, ReadControllerSensorProperty(node, property));
        if (instances.ContainsKey(node.Id)) FirePropertyChangedSignal(node, "OnSensorOutputChanged");
    }

    private void UpdateLocalControllerSensor(SceneNode node)
    {
        if (!instances.ContainsKey(node.Id) || !sensingControllerParts.Add(node.Id)) return;
        try
        {
            var data = node.ControllerPartSensor ?? new ControllerPartSensorData();
            if (data.UpdateType != "OnRead") return;
            if (data.SensorMode is "Ladder" or "ClassicLadder") throw new ScriptRuntimeException("Automatic ladder detection is not supported locally. Use SensorUpdateType.Manual.");
            SynchronizeInstances();
            if (!instances.ContainsKey(node.Id)) return;
            SceneNode? bestPart = null;
            CollisionGeometry.RayHit? bestHit = null;
            if (FindParentNode(node) is { } parent && IsBasePart(parent) && data.SearchDistance > 0 && float.IsFinite(data.SearchDistance))
            {
                SceneNode? world = parent;
                while (world is not null && world.Type is not ("Workspace" or "WorldModel")) world = FindParentNode(world);
                if (world is not null && IsAttached(world))
                {
                    var origin = new Vector3(parent.Position[0], parent.Position[1], parent.Position[2]);
                    var direction = new Vector3(0, -data.SearchDistance, 0);
                    var ownParts = GetConnectedParts(parent, recursive: true).Select(part => part.Id).Append(parent.Id).ToHashSet(StringComparer.Ordinal);
                    foreach (var part in GetWorldRootParts(world))
                    {
                        if (ownParts.Contains(part.Id) || !part.CanCollide || !GameProjectStore.CanCollisionGroupsCollide(project, parent.CollisionGroup, part.CollisionGroup) || !instances.ContainsKey(part.Id)) continue;
                        var hit = CollisionGeometry.Raycast(part, origin, direction);
                        if (hit is null || hit.Value.Normal.Y <= 0 || bestHit is { } previous && hit.Value.Distance >= previous.Distance) continue;
                        bestPart = part; bestHit = hit;
                    }
                }
            }
            var partId = bestPart?.Id ?? string.Empty;
            var material = bestPart?.Material ?? "Air";
            var frame = SceneNode.IdentityCFrame();
            var normal = new float[3];
            if (bestHit is { } contact)
            {
                frame[0] = contact.Position.X; frame[1] = contact.Position.Y; frame[2] = contact.Position.Z;
                normal = [contact.Normal.X, contact.Normal.Y, contact.Normal.Z];
            }
            var changed = new List<string>();
            if (node.ObjectValueId != partId) { node.ObjectValueId = partId; changed.Add("SensedPart"); }
            if (data.SensedMaterial != material) { data.SensedMaterial = material; changed.Add("SensedMaterial"); }
            if (!data.HitFrame.SequenceEqual(frame)) { data.HitFrame = frame; changed.Add("HitFrame"); }
            if (!data.HitNormal.SequenceEqual(normal)) { data.HitNormal = normal; changed.Add("HitNormal"); }
            node.ControllerPartSensor = data;
            NotifyControllerSensorOutputs(node, changed);
        }
        finally { sensingControllerParts.Remove(node.Id); }
    }

    private DynValue SetControllerSensorProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.ControllerPartSensor ?? new ControllerPartSensorData();
        switch (name)
        {
            case "SensorMode" or "UpdateType":
                if (value.Type != DataType.String || !(name == "SensorMode" ? ControllerPartSensorData.Modes : ControllerPartSensorData.UpdateTypes).Contains(value.String))
                    throw new ScriptRuntimeException("Expected a sensor enum.");
                if ((name == "SensorMode" ? data.SensorMode : data.UpdateType) == value.String) return DynValue.Nil;
                if (name == "SensorMode") data.SensorMode = value.String; else data.UpdateType = value.String;
                break;
            case "LadderSearchHeight" or "LadderSearchOffset" or "SearchDistance":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number)) throw new ScriptRuntimeException("Expected a finite sensor distance.");
                var number = (float)Math.Clamp(value.Number, 0, 1000000);
                var old = name == "SearchDistance" ? data.SearchDistance : name == "LadderSearchHeight" ? data.LadderSearchHeight : data.LadderSearchOffset;
                if (old == number) return DynValue.Nil;
                if (name == "SearchDistance") data.SearchDistance = number;
                else if (name == "LadderSearchHeight") data.LadderSearchHeight = number; else data.LadderSearchOffset = number;
                break;
            case "SensedPart":
                var reference = value.IsNil() ? null : ReadLiveInstance(value);
                if (!value.IsNil() && !IsBasePart(reference)) throw new ScriptRuntimeException("Expected a live BasePart or nil.");
                var id = reference?.Id ?? string.Empty;
                if (node.ObjectValueId == id) return DynValue.Nil;
                node.ObjectValueId = id; break;
            case "SensedMaterial":
                if (value.Type != DataType.String || !SceneNodeTypes.EnumMaterials.Contains(value.String)) throw new ScriptRuntimeException("Expected a Material enum.");
                if (data.SensedMaterial == value.String) return DynValue.Nil;
                data.SensedMaterial = value.String; break;
            case "HitFrame":
                if (!IsTypedValue(value, "CFrame") || !cframeComponents.TryGetValue(value.Table, out var components) || components.Length != 12 || !components.All(float.IsFinite))
                    throw new ScriptRuntimeException("Expected a finite CFrame.");
                if (data.HitFrame.SequenceEqual(components)) return DynValue.Nil;
                data.HitFrame = [.. components]; break;
            case "HitNormal":
                if (!TryReadVector3(value, out var vector)) throw new ScriptRuntimeException("Expected a finite Vector3.");
                float[] normal = [vector.X, vector.Y, vector.Z];
                if (data.HitNormal.SequenceEqual(normal)) return DynValue.Nil;
                data.HitNormal = normal; break;
            default: throw new ScriptRuntimeException("Invalid controller sensor property.");
        }
        node.ControllerPartSensor = data;
        if (ControllerPartSensorData.OutputProperties.Contains(name)) NotifyControllerSensorOutputs(node, [name]);
        else NotifyPropertyChanged(node, name, ReadControllerSensorProperty(node, name));
        return DynValue.Nil;
    }

    private void InstallControllerPartSensor(SceneNode node, Table instance)
    {
        instance.Set("Sense", DynValue.NewCallback((_, args) =>
        {
            if (IsLiveInstance(node, instance) && args.Count == GetInstanceMethodArgumentIndex(node, args)) UpdateLocalControllerSensor(node);
            return DynValue.Nil;
        }));
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(signal, args);
            return args.Count == i + 1 && args[i].Type == DataType.Function && IsLiveInstance(node, instance)
                ? ConnectScriptCallback(propertyChangedSignalCallbacks, $"{node.Id}::property::OnSensorOutputChanged", args[i], "OnSensorOutputChanged") : DynValue.Nil;
        }));
        instance.Set("OnSensorOutputChanged", DynValue.NewTable(signal));
    }
}
