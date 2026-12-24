using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? MaterialAuthoringProperty(SceneNode node, string name) =>
        MaterialAuthoringData.IsMaterialNode(node) ? MaterialAuthoringData.Properties(node).FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private void InstallMaterialAuthoringEnums(Table enums)
    {
        foreach (var (name, values) in new[] { ("AlphaMode", MaterialAuthoringData.AlphaModes), ("MaterialPattern", MaterialAuthoringData.Patterns), ("TerrainFace", MaterialAuthoringData.Faces) })
        {
            var valuesTable = new Table(script);
            foreach (var value in values) valuesTable.Set(value, DynValue.NewString(value));
            enums.Set(name, DynValue.NewTable(valuesTable));
        }
    }

    private DynValue GetMaterialAuthoringProperty(SceneNode node, string name)
    {
        var data = node.MaterialAuthoring ?? new MaterialAuthoringData();
        if (MaterialAuthoringData.IsMap(name))
        {
            var uri = data.GetUri(name);
            return name.EndsWith("Content", StringComparison.Ordinal) ? MakeUriContent(uri) : DynValue.NewString(uri);
        }
        return name switch
        {
            "BaseMaterial" => DynValue.NewString(data.BaseMaterial),
            "AlphaMode" => DynValue.NewString(data.AlphaMode),
            "Face" => DynValue.NewString(data.Face),
            "MaterialPattern" => DynValue.NewString(data.MaterialPattern),
            "EmissiveStrength" => DynValue.NewNumber(data.EmissiveStrength),
            "StudsPerTile" => DynValue.NewNumber(data.StudsPerTile),
            "EmissiveTint" => CreateColor(data.EmissiveTint[0], data.EmissiveTint[1], data.EmissiveTint[2]),
            "CustomPhysicalProperties" => data.CustomPhysicalProperties is { } physical ? PhysicalPropertiesValue(physical) : DynValue.Nil,
            _ => DynValue.Nil
        };
    }

    private DynValue SetMaterialAuthoringProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.MaterialAuthoring ?? new MaterialAuthoringData();
        if (MaterialAuthoringData.IsMap(name))
        {
            string uri;
            if (name.EndsWith("Content", StringComparison.Ordinal))
            {
                if (value.Type != DataType.Table || !uriContents.TryGetValue(value.Table, out var content)) throw new ScriptRuntimeException("Expected URI or empty Content.");
                uri = content.Uri;
            }
            else
            {
                if (value.Type != DataType.String || !CharacterMeshData.IsUri(value.String)) throw new ScriptRuntimeException("Expected valid texture URI.");
                uri = value.String;
            }
            if (data.GetUri(name) == uri) return DynValue.Nil;
            data.SetUri(name, uri);
            node.MaterialAuthoring = data;
            var key = MaterialAuthoringData.MapKey(name);
            if (key != "EmissiveMaskContent") NotifyPropertyChanged(node, key, GetMaterialAuthoringProperty(node, key));
            var contentName = key == "EmissiveMaskContent" ? key : key + "Content";
            NotifyPropertyChanged(node, contentName, GetMaterialAuthoringProperty(node, contentName));
            return DynValue.Nil;
        }
        switch (name)
        {
            case "BaseMaterial":
                if (value.Type != DataType.String || !SceneNodeTypes.IsMaterial(value.String)) throw new ScriptRuntimeException("Expected a base Material enum.");
                if (data.BaseMaterial == value.String) return DynValue.Nil;
                data.BaseMaterial = value.String; break;
            case "AlphaMode":
                if (value.Type != DataType.String || !MaterialAuthoringData.AlphaModes.Contains(value.String)) throw new ScriptRuntimeException("Expected AlphaMode.");
                if (data.AlphaMode == value.String) return DynValue.Nil;
                data.AlphaMode = value.String; break;
            case "Face":
                if (value.Type != DataType.String || !MaterialAuthoringData.Faces.Contains(value.String)) throw new ScriptRuntimeException("Expected TerrainFace.");
                if (data.Face == value.String) return DynValue.Nil;
                data.Face = value.String; break;
            case "MaterialPattern":
                if (value.Type != DataType.String || !MaterialAuthoringData.Patterns.Contains(value.String)) throw new ScriptRuntimeException("Expected MaterialPattern.");
                if (data.MaterialPattern == value.String) return DynValue.Nil;
                data.MaterialPattern = value.String; break;
            case "EmissiveStrength":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number < 0 || value.Number > float.MaxValue) throw new ScriptRuntimeException("Expected nonnegative finite emissive strength.");
                if (data.EmissiveStrength == (float)value.Number) return DynValue.Nil;
                data.EmissiveStrength = (float)value.Number; break;
            case "StudsPerTile":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number <= 0 || value.Number > float.MaxValue || (float)value.Number == 0) throw new ScriptRuntimeException("Expected positive finite tile scale.");
                if (data.StudsPerTile == (float)value.Number) return DynValue.Nil;
                data.StudsPerTile = (float)value.Number; break;
            case "EmissiveTint":
                if (!TryReadContrastColor(value, out var color)) throw new ScriptRuntimeException("Expected Color3.");
                if (data.EmissiveTint.SequenceEqual(color)) return DynValue.Nil;
                data.EmissiveTint = color; break;
            case "CustomPhysicalProperties":
                if (value.IsNil())
                {
                    if (data.CustomPhysicalProperties is null) return DynValue.Nil;
                    data.CustomPhysicalProperties = null;
                }
                else
                {
                    if (!TryReadPhysicalProperties(value, out var properties)) throw new ScriptRuntimeException("Expected PhysicalProperties or nil.");
                    if (data.CustomPhysicalProperties is { } previous && PhysicalPropertiesEqual(previous, properties)) return DynValue.Nil;
                    data.CustomPhysicalProperties = properties;
                }
                break;
            default: return DynValue.Nil;
        }
        node.MaterialAuthoring = data;
        NotifyPropertyChanged(node, name, GetMaterialAuthoringProperty(node, name));
        return DynValue.Nil;
    }

    private void InstallLocalMaterialService(SceneNode node, Table instance)
    {
        string ReadMaterial(CallbackArguments args, int count)
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + count || args[index].Type != DataType.String || !SceneNodeTypes.IsMaterial(args[index].String))
                throw new ScriptRuntimeException("Expected a supported base Material.");
            return args[index].String;
        }
        string ReadName(CallbackArguments args)
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args[index + 1].Type != DataType.String) throw new ScriptRuntimeException("Expected a variant name.");
            return args[index + 1].String;
        }
        instance.Set("GetMaterialVariant", DynValue.NewCallback((_, args) =>
        {
            var material = ReadMaterial(args, 2);
            var name = ReadName(args);
            var match = GameProjectStore.Flatten(node.Children).FirstOrDefault(candidate => candidate.Type == "MaterialVariant"
                && (candidate.MaterialAuthoring?.BaseMaterial ?? "Plastic") == material && ReadPendingAnimationString(candidate, "Name", candidate.Name) == name);
            return match is not null && instances.TryGetValue(match.Id, out var child) ? DynValue.NewTable(child) : DynValue.Nil;
        }));
        instance.Set("GetBaseMaterialOverride", DynValue.NewCallback((_, args) =>
        {
            var material = ReadMaterial(args, 1);
            return DynValue.NewString(node.MaterialOverrides?.GetValueOrDefault(material, string.Empty) ?? string.Empty);
        }));
        instance.Set("SetBaseMaterialOverride", DynValue.NewCallback((_, args) =>
        {
            var material = ReadMaterial(args, 2);
            var name = ReadName(args);
            var overrides = node.MaterialOverrides ??= new(StringComparer.Ordinal);
            if (name.Length == 0) overrides.Remove(material); else overrides[material] = name;
            return DynValue.Nil;
        }));
    }
}
