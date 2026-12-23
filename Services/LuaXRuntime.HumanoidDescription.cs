using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? HumanoidDescriptionProperty(SceneNode node, string name) =>
        node.Type == "HumanoidDescription" ? HumanoidDescriptionData.Properties.FirstOrDefault(p => p.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue GetHumanoidDescriptionProperty(SceneNode node, string name)
    {
        var data = node.HumanoidDescription ?? new HumanoidDescriptionData();
        if (HumanoidDescriptionData.Assets.Contains(name) || HumanoidDescriptionData.Scales.Contains(name)) return DynValue.NewNumber(data.GetNumber(name));
        if (HumanoidDescriptionData.Accessories.Contains(name)) return DynValue.NewString(data.GetAccessory(name));
        if (HumanoidDescriptionData.Booleans.Contains(name)) return DynValue.NewBoolean(data.GetBoolean(name));
        var color = data.GetColor(name);
        return CreateColor(color[0], color[1], color[2]);
    }

    private DynValue SetHumanoidDescriptionProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.HumanoidDescription ?? new HumanoidDescriptionData();
        var before = GetHumanoidDescriptionProperty(node, name);
        if (before.Type != value.Type) throw new ScriptRuntimeException("HumanoidDescription property has the wrong type.");
        if (before.Type == DataType.Number)
        {
            if (!data.TrySetNumber(name, value.Number)) throw new ScriptRuntimeException("Invalid HumanoidDescription number.");
            if (before.Number == data.GetNumber(name)) return DynValue.Nil;
        }
        else if (before.Type == DataType.String)
        {
            if (before.String == value.String) return DynValue.Nil;
            data.AccessoryValues[name] = value.String;
        }
        else if (before.Type == DataType.Boolean)
        {
            if (before.Boolean == value.Boolean) return DynValue.Nil;
            data.BooleanValues[name] = value.Boolean;
        }
        else
        {
            if (!TryReadContrastColor(value, out var color)) throw new ScriptRuntimeException("Expected a Color3.");
            if (data.GetColor(name).SequenceEqual(color)) return DynValue.Nil;
            data.ColorValues[name] = color;
        }
        node.HumanoidDescription = data;
        NotifyPropertyChanged(node, name, GetHumanoidDescriptionProperty(node, name));
        return DynValue.Nil;
    }
}
