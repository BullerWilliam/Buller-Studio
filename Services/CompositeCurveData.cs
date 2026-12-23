using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class CompositeCurveData
{
    internal static string[] Names(CompositeCurveType type) => type switch
    {
        CompositeCurveType.ColorRGB => ["R", "G", "B"],
        CompositeCurveType.ColorHSV => ["H", "S", "V"],
        CompositeCurveType.NumberRange => ["Min", "Max"],
        CompositeCurveType.Rect => ["MinX", "MaxX", "MinY", "MaxY"],
        CompositeCurveType.UDim => ["Scale", "Offset"],
        CompositeCurveType.UDim2 => ["ScaleX", "OffsetX", "ScaleY", "OffsetY"],
        CompositeCurveType.Vector2 => ["X", "Y"],
        CompositeCurveType.Vector3 => ["X", "Y", "Z"],
        _ => []
    };

    internal static float[] Sample(CompositeCurveType type, Func<string, SceneNode?> find, double time)
    {
        return Names(type).Select(name => (float)(find(name)?.FloatCurveKeys is { } keys
            ? FloatCurveEvaluator.Sample(keys, time) ?? 0 : 0)).ToArray();
    }
}
