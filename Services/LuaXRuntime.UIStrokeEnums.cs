using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalUIStrokeEnumMember(SceneNode node, string name) =>
        node.Type == "UIStroke" && name.ToLowerInvariant() is "applystrokemode" or "linejoinmode";

    private static DynValue GetLocalUIStrokeEnumMember(SceneNode node, string name) => name.ToLowerInvariant() switch
    {
        "applystrokemode" => DynValue.NewString(node.StrokeApplyMode),
        "linejoinmode" => DynValue.NewString(node.StrokeLineJoinMode),
        _ => DynValue.Nil
    };

    private DynValue SetLocalUIStrokeEnumMember(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance)) throw new ScriptRuntimeException("UIStroke is no longer live.");
        if (value.Type != DataType.String)
            throw new ScriptRuntimeException($"UIStroke {name} requires its Enum value.");
        var normalized = name.ToLowerInvariant();
        var valid = normalized == "applystrokemode"
            ? value.String is "Contextual" or "Border"
            : value.String is "Round" or "Bevel" or "Miter";
        if (!valid) throw new ScriptRuntimeException($"Invalid UIStroke {name}.");
        var current = normalized == "applystrokemode" ? node.StrokeApplyMode : node.StrokeLineJoinMode;
        if (current == value.String) return DynValue.Nil;
        if (normalized == "applystrokemode") node.StrokeApplyMode = value.String;
        else node.StrokeLineJoinMode = value.String;
        NotifyPropertyChanged(node, normalized == "applystrokemode" ? "ApplyStrokeMode" : "LineJoinMode", value);
        return DynValue.Nil;
    }
}
