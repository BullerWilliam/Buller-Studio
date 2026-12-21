using System.Text.Json;
using BullerStudio.Services;

if (Read("""{"time":0,"poses":{}}""").Length != 0)
    throw new Exception("Legacy keyframes must not acquire markers.");
var markers = Read("""{"markers":[{"name":"Step","value":"left"},{"name":"Step","value":"right"},{"name":"End"}]}""");
AnimationMarker[] expected = [new("Step", "left"), new("Step", "right"), new("End", "")];
if (!markers.SequenceEqual(expected))
    throw new Exception("Duplicate marker names, order, or payloads changed.");

Reject("""{"markers":{}}""");
Reject("""{"markers":[42]}""");
Reject("""{"markers":[{"name":"   "}]}""");
Reject("""{"markers":[{"name":"Step","value":42}]}""");
Reject("""{"markers":[{"name":"Step","value":null}]}""");
Reject(JsonSerializer.Serialize(new { markers = new[] { new { name = new string('n', 129) } } }));
Reject(JsonSerializer.Serialize(new { markers = new[] { new { name = "Step", value = new string('x', 4097) } } }));
Reject(JsonSerializer.Serialize(new { markers = Enumerable.Repeat(new { name = "Step" }, 129) }));
TimedAnimationMarker[] timeline =
[
    new(0, new("Start", "")), new(.125, new("Step", "a")),
    new(.125, new("Step", "b")), new(.25, new("End", ""))
];
var wrapped = AnimationMarkerTimeline.Crossed(timeline, .25, 0, .25, true, true).ToArray();
if (!wrapped.SequenceEqual(new AnimationMarker[] { new("Start", ""), new("Step", "a"), new("Step", "b"), new("End", ""), new("Start", "") }))
    throw new Exception("Equal-time order or loop boundary ordering changed.");
if (AnimationMarkerTimeline.Crossed(timeline, .25, .125, .125, false, false).Any()
    || AnimationMarkerTimeline.Crossed(timeline, .25, .125, .2, false, false).Any()
    || AnimationMarkerTimeline.Crossed(timeline, .25, 0, double.PositiveInfinity, true, true).Any()
    || AnimationMarkerTimeline.Crossed(timeline, .25, 1000000000, 1000000001, true, true).Any())
    throw new Exception("A pause, seek boundary or invalid interval produced events.");

var remaining = AnimationMarkerTimeline.PerUpdateCallbackLimit;
for (var track = 0; track < 5; track++)
{
    var local = AnimationMarkerTimeline.PerTrackCallbackLimit;
    var dispatched = 0;
    foreach (var _ in AnimationMarkerTimeline.Crossed([new(0, new("Rapid", ""))], .001f, 0, 1_000_000, true, true))
    {
        if (!AnimationMarkerTimeline.TrySpend(ref local, ref remaining)) break;
        dispatched++;
    }
    if (dispatched != (track < 4 ? 1024 : 0)) throw new Exception("Per-track or per-update dispatch budget failed.");
}
Console.WriteLine("Animation marker JSON parser and timeline passed.");

static AnimationMarker[] Read(string json)
{
    using var document = JsonDocument.Parse(json);
    if (!AnimationMarkerJson.TryRead(document.RootElement, out var markers))
        throw new Exception("Expected a valid marker list.");
    return markers;
}

static void Reject(string json)
{
    using var document = JsonDocument.Parse(json);
    if (AnimationMarkerJson.TryRead(document.RootElement, out _))
        throw new Exception("Expected invalid marker data to be rejected.");
}
