using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalUIStrokeProperty(SceneNode node, string name) =>
        node.Type == "UIStroke" && name.ToLowerInvariant() is "color" or "transparency" or "thickness";

    private DynValue GetLocalUIStrokeProperty(SceneNode node, string name) => name.ToLowerInvariant() switch
    {
        "color" => ColorValue(node.StrokeColor),
        "transparency" => DynValue.NewNumber(node.Transparency),
        "thickness" => DynValue.NewNumber(node.StrokeThickness),
        _ => DynValue.Nil
    };

    private DynValue SetLocalUIStrokeProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) throw new ScriptRuntimeException("UIStroke is no longer live.");
        var normalized = name.ToLowerInvariant();
        switch (normalized)
        {
            case "color":
                if (!TryReadContrastColor(value, out _))
                    throw new ScriptRuntimeException("UIStroke Color requires a finite Color3.");
                // SceneNode persists colors as #RRGGBB, so Color3 writes use the
                // existing local 8-bit channel representation rather than full float parity.
                var color = ReadColor(value, node.StrokeColor);
                if (string.Equals(node.StrokeColor, color, StringComparison.OrdinalIgnoreCase)) return DynValue.Nil;
                node.StrokeColor = color;
                RemoveRawUIStrokeProperty(node, "Color");
                NotifyPropertyChanged(node, "Color", ColorValue(color));
                return DynValue.Nil;
            case "transparency":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number))
                    throw new ScriptRuntimeException("UIStroke Transparency requires a finite number.");
                var transparency = (float)Math.Clamp(value.Number, 0, 1);
                if (node.Transparency == transparency) return DynValue.Nil;
                node.Transparency = transparency;
                RemoveRawUIStrokeProperty(node, "Transparency");
                NotifyPropertyChanged(node, "Transparency", DynValue.NewNumber(transparency));
                return DynValue.Nil;
            case "thickness":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number))
                    throw new ScriptRuntimeException("UIStroke Thickness requires a finite number.");
                var thickness = (float)Math.Clamp(value.Number, 0, 100);
                if (node.StrokeThickness == thickness) return DynValue.Nil;
                node.StrokeThickness = thickness;
                RemoveRawUIStrokeProperty(node, "Thickness");
                NotifyPropertyChanged(node, "Thickness", DynValue.NewNumber(thickness));
                return DynValue.Nil;
            default:
                return DynValue.Nil;
        }
    }

    private void RemoveRawUIStrokeProperty(SceneNode node, string name)
    {
        if (instances.TryGetValue(node.Id, out var instance)) instance.Set(name, DynValue.Nil);
    }
}
