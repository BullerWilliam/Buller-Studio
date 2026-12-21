using System.Text.Json;

namespace BullerStudio.Services;

internal readonly record struct AnimationMarker(string Name, string Value);

internal static class AnimationMarkerJson
{
    internal const int MaxMarkersPerFrame = 128;
    internal const int MaxMarkersPerClip = 2048;

    internal static bool TryRead(JsonElement keyframe, out AnimationMarker[] markers)
    {
        markers = [];
        if (keyframe.ValueKind != JsonValueKind.Object) return false;
        if (!keyframe.TryGetProperty("markers", out var array)) return true;
        if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() > MaxMarkersPerFrame) return false;

        var parsed = new List<AnimationMarker>(array.GetArrayLength());
        foreach (var marker in array.EnumerateArray())
        {
            if (marker.ValueKind != JsonValueKind.Object
                || !marker.TryGetProperty("name", out var nameElement) || nameElement.ValueKind != JsonValueKind.String
                || nameElement.GetString() is not { Length: > 0 and <= 128 } name || string.IsNullOrWhiteSpace(name)) return false;
            var value = string.Empty;
            if (marker.TryGetProperty("value", out var valueElement))
            {
                if (valueElement.ValueKind != JsonValueKind.String || valueElement.GetString() is not { Length: <= 4096 } payload)
                    return false;
                value = payload;
            }
            parsed.Add(new AnimationMarker(name, value));
        }
        markers = parsed.ToArray();
        return true;
    }
}
