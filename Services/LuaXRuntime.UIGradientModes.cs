using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    // UIGradient.Type and TileMode are typed enum properties. Keep them on the
    // model-backed path so direct Lua writes, SetProperty, and reads all agree
    // and equal writes do not manufacture property-changed signals.
    private static bool IsLocalGradientModeProperty(SceneNode node, string name) =>
        node.Type == "UIGradient" && name.ToLowerInvariant() is ("type" or "tilemode");

    private static string CanonicalGradientModeProperty(string name) =>
        name.ToLowerInvariant() == "type" ? "Type" : "TileMode";

    private DynValue GetLocalGradientModeProperty(SceneNode node, string name) =>
        DynValue.NewString(CanonicalGradientModeProperty(name) == "Type" ? node.GradientType : node.GradientTileMode);

    private DynValue SetLocalGradientModeProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance))
            throw new ScriptRuntimeException("UIGradient is not live.");
        if (value.Type != DataType.String)
            throw new ScriptRuntimeException($"UIGradient.{CanonicalGradientModeProperty(name)} requires an enum item.");

        var property = CanonicalGradientModeProperty(name);
        var requested = value.String;
        var valid = property == "Type"
            ? requested is "Linear" or "Radial" or "Conical" or "Elliptical"
            : requested is "Clamp" or "Repeat" or "Mirror";
        if (!valid)
            throw new ScriptRuntimeException($"Invalid UIGradient {property} enum item.");

        var current = property == "Type" ? node.GradientType : node.GradientTileMode;
        if (string.Equals(current, requested, StringComparison.Ordinal)) return DynValue.Nil;
        if (property == "Type") node.GradientType = requested;
        else node.GradientTileMode = requested;
        // Keep the property virtual: a raw key would bypass __newindex on the
        // next write and become a shadow state. The model is the source of
        // truth, and SynchronizeInstances ignores this absent raw key.
        instance.Set(property, DynValue.Nil);
        NotifyPropertyChanged(node, property, DynValue.NewString(requested));
        return DynValue.Nil;
    }
}
