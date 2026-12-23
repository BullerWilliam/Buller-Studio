using BullerStudio.Models;
using System.Globalization;

namespace BullerStudio.Services;

internal static class AttributeComponents
{
    internal static int Count(string type) => type switch
    {
        "Vector2" or "UDim" or "NumberRange" => 2,
        "UDim2" => 4,
        "CFrame" => 12,
        _ => 0
    };

    internal static float[]? Default(string type) => type == "CFrame" ? SceneNode.IdentityCFrame() :
        Count(type) is var length && length > 0 ? new float[length] : null;

    internal static bool IsValid(string type, float[]? values) =>
        values is not null && Count(type) > 0 && values.Length == Count(type) && values.All(float.IsFinite)
        && (type != "NumberRange" || values[0] <= values[1])
        && (type != "CFrame" || CFrameDirection.IsRigid(values));

    internal static string Format(float[]? values) => values is null ? string.Empty :
        string.Join(", ", values.Select(value => value.ToString("R", CultureInfo.InvariantCulture)));

    internal static bool TryParse(string type, string text, out float[] values)
    {
        values = [];
        var fields = text.Split(',');
        if (fields.Length != Count(type)) return false;
        var parsed = new float[fields.Length];
        for (var index = 0; index < fields.Length; index++)
            if (!float.TryParse(fields[index], NumberStyles.Float, CultureInfo.InvariantCulture, out parsed[index])) return false;
        if (!IsValid(type, parsed)) return false;
        values = parsed;
        return true;
    }
}
