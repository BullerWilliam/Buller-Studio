using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsNavigationModifierProperty(SceneNode node, string name) =>
        node.Type == "NavigationModifier" && name.ToLowerInvariant() is "clearancescale" or "label" or "mode";

    private static NavigationModifierData GetNavigationModifierData(SceneNode node) =>
        node.NavigationModifier ?? new NavigationModifierData();

    private static string CanonicalNavigationModifierProperty(string name) => name.ToLowerInvariant() switch
    {
        "clearancescale" => "ClearanceScale",
        "label" => "Label",
        "mode" => "Mode",
        _ => name
    };

    private DynValue GetNavigationModifierProperty(SceneNode node, string name)
    {
        var data = GetNavigationModifierData(node);
        return name.ToLowerInvariant() switch
        {
            "clearancescale" => DynValue.NewNumber(data.ClearanceScale),
            "label" => DynValue.NewString(data.Label),
            "mode" => DynValue.NewString(data.Mode),
            _ => DynValue.Nil
        };
    }

    private DynValue SetNavigationModifierProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance))
            throw new ScriptRuntimeException("NavigationModifier is not live.");

        var data = node.NavigationModifier ?? new NavigationModifierData();
        var canonicalName = CanonicalNavigationModifierProperty(name);
        switch (name.ToLowerInvariant())
        {
            case "clearancescale":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number < 0 || value.Number > float.MaxValue)
                    throw new ScriptRuntimeException("ClearanceScale requires a finite nonnegative float.");
                var scale = (float)value.Number;
                if (data.ClearanceScale == scale) return DynValue.Nil;
                data.ClearanceScale = scale;
                break;
            case "label":
                if (value.Type != DataType.String || value.String.Length > 4096) throw new ScriptRuntimeException("Label requires a string of at most 4096 characters.");
                if (data.Label == value.String) return DynValue.Nil;
                data.Label = value.String;
                break;
            case "mode":
                if (value.Type != DataType.String || value.String is not ("Obstacle" or "Ignored" or "Excluded"))
                    throw new ScriptRuntimeException("Mode requires Enum.NavigationModifierMode.");
                if (data.Mode == value.String) return DynValue.Nil;
                data.Mode = value.String;
                break;
            default:
                return DynValue.Nil;
        }

        node.NavigationModifier ??= data;
        NotifyPropertyChanged(node, canonicalName, GetNavigationModifierProperty(node, canonicalName));
        return DynValue.Nil;
    }
}
