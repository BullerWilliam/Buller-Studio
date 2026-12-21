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
Console.WriteLine("Animation marker JSON parser passed.");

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
