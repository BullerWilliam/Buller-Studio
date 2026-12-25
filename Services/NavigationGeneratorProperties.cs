using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsNavigationGeneratorProperty(SceneNode node, string name) =>
        node.Type == "NavigationGenerator" && name.ToLowerInvariant() is "cframe" or "enabled" or "generationscope" or "position" or "radius" or "worldcframe" or "worldposition";

    private static string CanonicalNavigationGeneratorProperty(string name) => name.ToLowerInvariant() switch
    {
        "cframe" => "CFrame", "enabled" => "Enabled", "generationscope" => "GenerationScope", "position" => "Position",
        "radius" => "Radius", "worldcframe" => "WorldCFrame", "worldposition" => "WorldPosition", _ => name
    };

    private NavigationGeneratorData GetNavigationGeneratorData(SceneNode node) => node.NavigationGenerator ??= new NavigationGeneratorData();

    private float[] GetNavigationGeneratorWorldFrame(SceneNode node)
    {
        var local = GetNavigationGeneratorData(node).CFrame;
        // Instance.Parent is the authoritative live relationship during script execution;
        // the scene tree can lag transiently while a parent write is being synchronized.
        var parent = instances.TryGetValue(node.Id, out var liveInstance)
            ? ReadNodeArgument(liveInstance.Get("Parent")) : FindParentNode(node);
        if (parent is not null && SceneNodeTypes.IsModel(parent) && SceneModelService.TryGetPivotFrame(parent, out var pivot)
            && CFrameDirection.TryCompose(pivot, local, false, out var world)) return world;
        return [.. local];
    }

    private DynValue GetNavigationGeneratorProperty(SceneNode node, string name)
    {
        var d = GetNavigationGeneratorData(node);
        d.Normalize();
        return name.ToLowerInvariant() switch
        {
            "cframe" => MakeCFrame(d.CFrame),
            "enabled" => DynValue.NewBoolean(d.Enabled),
            "generationscope" => DynValue.NewString(d.GenerationScope),
            "position" => VectorValue(d.CFrame[..3]),
            "radius" => DynValue.NewNumber(d.Radius),
            "worldcframe" => MakeCFrame(GetNavigationGeneratorWorldFrame(node)),
            "worldposition" => VectorValue(GetNavigationGeneratorWorldFrame(node)[..3]),
            _ => DynValue.Nil
        };
    }

    private DynValue SetNavigationGeneratorProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance))
            throw new ScriptRuntimeException("NavigationGenerator is not live.");
        var d = GetNavigationGeneratorData(node);
        var canonical = CanonicalNavigationGeneratorProperty(name);
        switch (name.ToLowerInvariant())
        {
            case "cframe":
                if (!IsTypedValue(value, "CFrame") || !cframeComponents.TryGetValue(value.Table, out var frame) || !CFrameDirection.IsRigid(frame) || frame.Any(v => !float.IsFinite(v)))
                    throw new ScriptRuntimeException("CFrame requires a finite rigid CFrame.");
                if (d.CFrame.SequenceEqual(frame)) return DynValue.Nil;
                d.CFrame = [.. frame]; node.Position = d.CFrame[..3];
                node.NavigationGenerator = d;
                NotifyPropertyChanged(node, "CFrame", GetNavigationGeneratorProperty(node, "CFrame"));
                NotifyPropertyChanged(node, "Position", GetNavigationGeneratorProperty(node, "Position"));
                return DynValue.Nil;
            case "enabled":
                if (value.Type != DataType.Boolean) throw new ScriptRuntimeException("Enabled requires a boolean.");
                if (d.Enabled == value.Boolean) return DynValue.Nil;
                d.Enabled = value.Boolean; break;
            case "generationscope":
                if (value.Type != DataType.String || value.String is not ("All" or "Include" or "Agent")) throw new ScriptRuntimeException("GenerationScope requires Enum.NavigationGenerationScope.");
                if (d.GenerationScope == value.String) return DynValue.Nil;
                d.GenerationScope = value.String; break;
            case "position":
                if (!TryReadVector3(value, out var position) || !IsFiniteVector(position)) throw new ScriptRuntimeException("Position requires a finite Vector3.");
                if (d.CFrame.Take(3).SequenceEqual(VectorArray(position))) return DynValue.Nil;
                d.CFrame[0] = position.X; d.CFrame[1] = position.Y; d.CFrame[2] = position.Z; node.Position = d.CFrame[..3];
                node.NavigationGenerator = d;
                NotifyPropertyChanged(node, "Position", GetNavigationGeneratorProperty(node, "Position"));
                NotifyPropertyChanged(node, "CFrame", GetNavigationGeneratorProperty(node, "CFrame"));
                return DynValue.Nil;
            case "radius":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number < 0 || value.Number > 2048 || value.Number != Math.Truncate(value.Number)) throw new ScriptRuntimeException("Radius requires an integer from 0 to 2048.");
                var radius = (int)value.Number; if (d.Radius == radius) return DynValue.Nil; d.Radius = radius; break;
            case "worldcframe" or "worldposition":
                throw new ScriptRuntimeException($"{canonical} is read-only.");
            default: return DynValue.Nil;
        }
        node.NavigationGenerator = d;
        NotifyPropertyChanged(node, canonical, GetNavigationGeneratorProperty(node, canonical));
        return DynValue.Nil;
    }

    private static bool IsFiniteVector(Vector3 value) => float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
}
