namespace BullerStudio.Services;

internal readonly record struct TimedAnimationMarker(double Time, AnimationMarker Marker);

internal static class AnimationMarkerTimeline
{
    internal const int PerTrackCallbackLimit = 1024;
    internal const int PerUpdateCallbackLimit = 4096;

    internal static IEnumerable<AnimationMarker> Crossed(IReadOnlyList<TimedAnimationMarker> markers,
        double length, double from, double to, bool includeFrom, bool looped)
    {
        if (markers.Count == 0 || !double.IsFinite(length) || length < .001f || !double.IsFinite(from)
            || from < 0 || from > length || !double.IsFinite(to) || to <= from) yield break;

        to = Math.Min(to, from + 2.5);
        var lastLoop = looped ? (int)Math.Floor(to / length) : 0;
        for (var loop = 0; loop <= lastLoop; loop++)
        {
            foreach (var marker in markers)
            {
                var time = marker.Time + loop * length;
                if (time > to) break;
                if (time < from || time == from && !includeFrom) continue;
                yield return marker.Marker;
            }
        }
    }

    internal static bool TrySpend(ref int trackRemaining, ref int updateRemaining)
    {
        if (trackRemaining <= 0 || updateRemaining <= 0) return false;
        trackRemaining--;
        updateRemaining--;
        return true;
    }
}
