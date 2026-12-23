namespace BullerStudio.Services;

internal static class AnimationTrackQueries
{
    internal static IEnumerable<T> Active<T>(IEnumerable<T> tracks, string controllerId, Func<T, string> controller, Func<T, bool> playing) =>
        tracks.Where(track => playing(track) && string.Equals(controller(track), controllerId, StringComparison.Ordinal));

    internal static T? ById<T>(IEnumerable<T> active, string animationId, Func<T, string> id) where T : class =>
        active.FirstOrDefault(track => string.Equals(id(track), animationId, StringComparison.Ordinal));
}
