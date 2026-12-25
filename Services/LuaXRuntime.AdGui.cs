using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? LocalAdGuiProperty(SceneNode node, string name) =>
        node.Type == "AdGui" ? new[] { "AdShape", "EnableVideoAds", "FallbackImage" }.FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue GetLocalAdGuiProperty(SceneNode node, string name)
    {
        var data = node.LocalAdGui ?? new LocalAdGuiData();
        return name.ToLowerInvariant() switch
        {
            "adshape" => DynValue.NewString(data.AdShape),
            "enablevideoads" => DynValue.NewBoolean(data.EnableVideoAds),
            "fallbackimage" => DynValue.NewString(data.FallbackImage),
            _ => DynValue.Nil
        };
    }

    private DynValue SetLocalAdGuiProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance))
            throw new ScriptRuntimeException("AdGui is not live.");
        var data = node.LocalAdGui ?? new LocalAdGuiData();
        var key = name.ToLowerInvariant();
        var changed = key switch
        {
            "adshape" when value.Type == DataType.String && value.String == "HorizontalRectangle" => data.AdShape != value.String,
            "enablevideoads" when value.Type == DataType.Boolean => data.EnableVideoAds != value.Boolean,
            "fallbackimage" when value.Type == DataType.String => data.FallbackImage != value.String,
            _ => throw new ScriptRuntimeException($"Invalid AdGui.{name} value.")
        };
        switch (key)
        {
            case "adshape": data.AdShape = value.String; break;
            case "enablevideoads": data.EnableVideoAds = value.Boolean; break;
            case "fallbackimage": data.FallbackImage = value.String; break;
        }
        node.LocalAdGui = data;
        var canonical = LocalAdGuiProperty(node, name)!;
        instance.Set(canonical, DynValue.Nil);
        if (changed) NotifyPropertyChanged(node, canonical, GetLocalAdGuiProperty(node, canonical));
        return DynValue.Nil;
    }

    private void InstallLocalAdGui(SceneNode node, Table instance)
    {
        foreach (var property in new[] { "AdShape", "EnableVideoAds", "FallbackImage" })
            instance.Set(property, DynValue.Nil);
    }
}
