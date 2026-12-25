using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] LocalCornerProperties = ["CornerRadius", "TopLeftRadius", "TopRightRadius", "BottomRightRadius", "BottomLeftRadius"];

    private static bool IsLocalCornerProperty(SceneNode node, string name) =>
        node.Type == "UICorner" && LocalCornerProperties.Any(property => property.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static string CanonicalCornerProperty(string name) =>
        LocalCornerProperties.First(property => property.Equals(name, StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalCornerProperty(SceneNode node, string name) =>
        CornerUDim(node, CanonicalCornerProperty(name));

    private DynValue SetLocalCornerProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance))
            throw new ScriptRuntimeException("UICorner is not live.");
        if (!TryReadUDim(value, out var requested))
            throw new ScriptRuntimeException("UICorner radius requires a valid UDim.");
        var canonical = CanonicalCornerProperty(name);
        var previous = LocalCornerProperties.ToDictionary(key => key, key => UICornerRadiusService.Get(node, key).ToArray());
        UICornerRadiusService.Set(node, canonical, requested[0], requested[1]);
        var changed = LocalCornerProperties.Where(key => !previous[key].SequenceEqual(UICornerRadiusService.Get(node, key)))
            .Select(key => (Name: key, Value: GetLocalCornerProperty(node, key))).ToArray();
        foreach (var property in changed)
            NotifyPropertyChanged(node, property.Name, property.Value);
        return DynValue.Nil;
    }
}
