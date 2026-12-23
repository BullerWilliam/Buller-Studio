namespace BullerStudio.Services;

internal static class LuaXCurveCompletion
{
    private static readonly Dictionary<string, string[]> Methods = new(StringComparer.Ordinal)
    {
        ["ValueCurve"] = ["GetKeyAtIndex", "GetKeys", "GetKeyIndicesAtTime", "GetValueAtTime", "InsertKey", "InsertKeyValue", "RemoveKeyAtIndex", "SetKeys"],
        ["FloatCurve"] = ["GetKeyAtIndex", "GetKeys", "GetKeyIndicesAtTime", "GetValueAtTime", "InsertKey", "RemoveKeyAtIndex", "SetKeys"],
        ["RotationCurve"] = ["GetKeyAtIndex", "GetKeys", "GetKeyIndicesAtTime", "GetValueAtTime", "InsertKey", "RemoveKeyAtIndex", "SetKeys"],
        ["MarkerCurve"] = ["GetMarkerAtIndex", "GetMarkers", "InsertMarkerAtTime", "RemoveMarkerAtIndex"],
        ["CompositeValueCurve"] = ["GetComponentCurves", "GetValueAtTime"],
        ["Vector3Curve"] = ["X", "Y", "Z", "GetValueAtTime"],
        ["EulerRotationCurve"] = ["X", "Y", "Z", "GetAnglesAtTime", "GetRotationAtTime"],
    };


    internal static IEnumerable<string> ClassNames => Methods.Keys;

    internal static string[] GetMembers(string type)
    {
        if (!Methods.TryGetValue(type, out var methods)) return [];
        return type switch
        {
            "ValueCurve" => [.. methods, "Length", "ValueType"],
            "FloatCurve" or "RotationCurve" or "MarkerCurve" => [.. methods, "Length"],
            "EulerRotationCurve" => [.. methods, "RotationOrder"],
            "CompositeValueCurve" => [.. methods, "CurveType"],
            _ => [.. methods],
        };
    }

    internal static string[]? GetMethods(string? resolvedType, string? inferredType, string[] instanceMethods)
    {
        return Methods.TryGetValue(resolvedType ?? inferredType ?? string.Empty, out var methods)
            ? [.. instanceMethods, .. methods]
            : null;
    }
}
