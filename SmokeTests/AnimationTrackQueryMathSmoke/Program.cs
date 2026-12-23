using BullerStudio.Services;

var stopped = new Track("a", "Walk", false);
var first = new Track("a", "Walk", true);
var second = new Track("a", "Walk", true);
var foreign = new Track("b", "Walk", true);
var run = new Track("a", "Run", true);
Track[] tracks = [stopped, first, second, foreign, run];
var active = AnimationTrackQueries.Active(tracks, "a", t => t.Controller, t => t.Playing).ToArray();
if (!active.SequenceEqual([first, second, run]) ||
    !ReferenceEquals(AnimationTrackQueries.ById(active, "Walk", t => t.Id), first) ||
    !ReferenceEquals(AnimationTrackQueries.ById(active, "Run", t => t.Id), run) ||
    AnimationTrackQueries.ById(active, "walk", t => t.Id) is not null ||
    AnimationTrackQueries.ById(active, "Unknown", t => t.Id) is not null)
    throw new Exception("Animation track queries failed.");
Console.WriteLine("ANIMATION_TRACK_QUERY_OK");

record Track(string Controller, string Id, bool Playing);
