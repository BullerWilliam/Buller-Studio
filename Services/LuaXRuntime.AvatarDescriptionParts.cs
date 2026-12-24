using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] AccessoryDescriptionProperties = ["AssetId", "Instance", "AccessoryType", "IsLayered", "Order", "Puffiness", "Position", "Rotation", "Scale"];
    private static readonly string[] MakeupDescriptionProperties = ["AssetId", "Instance", "MakeupType", "Order"];
    private static readonly string[] BodyPartDescriptionProperties = ["AssetId", "Instance", "BodyPart", "Color", "HeadShape"];

    private void InstallAvatarDescriptionEnums(Table enums)
    {
        foreach (var (name, values) in new[] { ("AccessoryType", AvatarDescriptionPartData.AccessoryTypes), ("BodyPart", AvatarDescriptionPartData.BodyParts), ("MakeupType", AvatarDescriptionPartData.MakeupTypes) })
        {
            var table = new Table(script);
            foreach (var value in values) table.Set(value, DynValue.NewString(value));
            enums.Set(name, DynValue.NewTable(table));
        }
    }

    private static string? AvatarPartProperty(SceneNode node, string name) =>
        (node.Type == "AccessoryDescription" ? AccessoryDescriptionProperties : node.Type == "BodyPartDescription" ? BodyPartDescriptionProperties : node.Type == "MakeupDescription" ? MakeupDescriptionProperties : [])
        .FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase));

    private DynValue GetAvatarPartProperty(SceneNode node, string name)
    {
        var data = node.AvatarDescriptionPart ?? new AvatarDescriptionPartData();
        return name switch
        {
            "AssetId" => DynValue.NewNumber(data.AssetId),
            "Instance" => GetObjectValueReference(node.ObjectValueId),
            "AccessoryType" => DynValue.NewString(data.AccessoryType),
            "BodyPart" => DynValue.NewString(data.BodyPart),
            "MakeupType" => DynValue.NewString(data.MakeupType),
            "HeadShape" => DynValue.NewString(data.HeadShape),
            "IsLayered" => DynValue.NewBoolean(data.IsLayered),
            "Order" => DynValue.NewNumber(data.Order),
            "Puffiness" => DynValue.NewNumber(data.Puffiness),
            "Position" => VectorValue(data.Position),
            "Rotation" => VectorValue(data.Rotation),
            "Scale" => VectorValue(data.Scale),
            "Color" => CreateColor(data.Color[0], data.Color[1], data.Color[2]),
            _ => DynValue.Nil
        };
    }

    private DynValue SetAvatarPartProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        if (name == "Instance")
        {
            var reference = value.IsNil() ? null : ReadLiveInstance(value);
            if (!value.IsNil() && reference is null) throw new ScriptRuntimeException("Instance requires a live instance or nil.");
            var next = reference?.Id ?? string.Empty;
            if (node.ObjectValueId == next) return DynValue.Nil;
            node.ObjectValueId = next;
            NotifyPropertyChanged(node, name, GetAvatarPartProperty(node, name));
            return DynValue.Nil;
        }
        var before = GetAvatarPartProperty(node, name);
        if (before.Type != value.Type) throw new ScriptRuntimeException("Avatar description property has the wrong type.");
        var data = node.AvatarDescriptionPart ?? new AvatarDescriptionPartData();
        if (before.Type == DataType.Number)
        {
            if (!data.TrySetNumber(name, value.Number)) throw new ScriptRuntimeException("Avatar description number is invalid.");
            if (before.Number == data.GetNumber(name)) return DynValue.Nil;
        }
        else if (name is "Position" or "Rotation" or "Scale")
        {
            if (!TryReadVector3(value, out var vector)) throw new ScriptRuntimeException("Expected a finite Vector3.");
            var next = VectorArray(vector);
            var old = name == "Position" ? data.Position : name == "Rotation" ? data.Rotation : data.Scale;
            if (old.SequenceEqual(next)) return DynValue.Nil;
            if (name == "Position") data.Position = next;
            else if (name == "Rotation") data.Rotation = next;
            else data.Scale = next;
        }
        else if (name == "Color")
        {
            if (!TryReadContrastColor(value, out var color)) throw new ScriptRuntimeException("Color requires a Color3.");
            if (data.Color.SequenceEqual(color)) return DynValue.Nil;
            data.Color = color;
        }
        else if (name == "IsLayered")
        {
            if (data.IsLayered == value.Boolean) return DynValue.Nil;
            data.IsLayered = value.Boolean;
        }
        else
        {
            if (name == "AccessoryType" && !AvatarDescriptionPartData.AccessoryTypes.Contains(value.String) ||
                name == "BodyPart" && !AvatarDescriptionPartData.BodyParts.Contains(value.String) ||
                name == "MakeupType" && !AvatarDescriptionPartData.MakeupTypes.Contains(value.String))
                throw new ScriptRuntimeException("Invalid avatar description enum.");
            if (before.String == value.String) return DynValue.Nil;
            if (name == "AccessoryType") data.AccessoryType = value.String;
            else if (name == "BodyPart") data.BodyPart = value.String;
            else if (name == "MakeupType") data.MakeupType = value.String;
            else data.HeadShape = value.String;
        }
        node.AvatarDescriptionPart = data;
        NotifyPropertyChanged(node, name, GetAvatarPartProperty(node, name));
        return DynValue.Nil;
    }

    private void InstallAccessoryDescriptionMethods(SceneNode node, Table instance)
    {
        instance.Set("GetAppliedInstance", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            throw new ScriptRuntimeException($"{node.Type} is not part of an applied HumanoidDescription.");
        }));
    }
}
