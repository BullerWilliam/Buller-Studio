using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallAvatarRuleEnums(Table enums)
    {
        foreach (var (name, values) in AvatarRuleData.EnumValues)
        {
            var table = new Table(script);
            foreach (var value in values) table.Set(value, DynValue.NewString(value));
            enums.Set(name, DynValue.NewTable(table));
        }
    }

    private DynValue GetAvatarRuleField(SceneNode node, AvatarRuleField field)
    {
        var data = node.AvatarRule ?? new AvatarRuleData();
        return field.Kind switch
        {
            "AssetId" => DynValue.NewNumber(data.GetAsset(field.Name)),
            "Boolean" => DynValue.NewBoolean(data.GetBoolean(field.Name)),
            "Enum" => DynValue.NewString(data.GetEnum(field)),
            "Vector3" => VectorValue([.. data.GetComponents(field)]),
            "NumberRange" => NumberRangeValue([.. data.GetComponents(field)]),
            _ => DynValue.Nil
        };
    }

    private DynValue SetAvatarRuleField(SceneNode node, AvatarRuleField field, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.AvatarRule ?? new AvatarRuleData();
        switch (field.Kind)
        {
            case "AssetId" when value.Type == DataType.Number && AvatarRuleData.IsAssetId(value.Number):
                if (data.GetAsset(field.Name) == (long)value.Number) return DynValue.Nil;
                data.AssetValues[field.Name] = (long)value.Number; break;
            case "Boolean" when value.Type == DataType.Boolean:
                if (data.GetBoolean(field.Name) == value.Boolean) return DynValue.Nil;
                data.BooleanValues[field.Name] = value.Boolean; break;
            case "Enum" when value.Type == DataType.String && AvatarRuleData.IsEnumValue(field, value.String):
                if (data.GetEnum(field) == value.String) return DynValue.Nil;
                data.EnumSelections[field.Name] = value.String; break;
            case "Vector3" when TryReadVector3(value, out var vector):
                var components = VectorArray(vector);
                if (!AvatarRuleData.IsValidComponents(field, components)) throw new ScriptRuntimeException("Invalid avatar rule Vector3.");
                if (data.GetComponents(field).SequenceEqual(components)) return DynValue.Nil;
                data.ComponentValues[field.Name] = components; break;
            case "NumberRange" when TryReadNumberRange(value, out var range):
                if (!AvatarRuleData.IsValidComponents(field, range)) throw new ScriptRuntimeException("Invalid avatar rule NumberRange.");
                if (data.GetComponents(field).SequenceEqual(range)) return DynValue.Nil;
                data.ComponentValues[field.Name] = range; break;
            default: throw new ScriptRuntimeException("Invalid avatar rule property value.");
        }
        node.AvatarRule = data;
        NotifyPropertyChanged(node, field.Name, GetAvatarRuleField(node, field));
        return DynValue.Nil;
    }
}
