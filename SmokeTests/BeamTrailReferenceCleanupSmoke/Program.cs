using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var part = new SceneNode { Type = "Part", Name = "EmitterPart" };
var a0 = new SceneNode { Type = "Attachment", Name = "A0" };
var a1 = new SceneNode { Type = "Attachment", Name = "A1" };
part.Children.AddRange([a0, a1]);
var beam = new SceneNode { Type = "Beam", Name = "Beam" , Attachment0 = a0.Id, Attachment1 = a1.Id };
var trail = new SceneNode { Type = "Trail", Name = "Trail", Attachment0 = a0.Id, Attachment1 = a1.Id };
part.Children.AddRange([beam, trail]);
scene.Workspace.Children.Add(part);
var output = new List<string>();
var runtime = new LuaXRuntime(scene, output: output.Add);
var script = new GameScript { Source = """
    local part = workspace.EmitterPart
    local beam, trail = part.Beam, part.Trail
    assert(beam.Attachment0 == part.A0 and beam.Attachment1 == part.A1)
    assert(trail.Attachment0 == part.A0 and trail.Attachment1 == part.A1)
    local beamChanges, trailChanges = 0, 0
    beam:GetPropertyChangedSignal("Attachment0"):Connect(function() beamChanges = beamChanges + 1 end)
    trail:GetPropertyChangedSignal("Attachment0"):Connect(function() trailChanges = trailChanges + 1 end)
    part.A0:Destroy()
    assert(beam.Attachment0 == nil and trail.Attachment0 == nil)
    assert(beam.Attachment1 == part.A1 and trail.Attachment1 == part.A1)
    assert(beamChanges == 1 and trailChanges == 1)
    print("BEAM_TRAIL_ATTACHMENT_CLEANUP_OK")
    """ };
scene.Scripts.Add(script);
runtime.Run(script.Id);
if (!output.Contains("BEAM_TRAIL_ATTACHMENT_CLEANUP_OK")) throw new Exception(string.Join(" | ", output));
if (beam.Attachment0.Length != 0 || trail.Attachment0.Length != 0) throw new Exception("Destroyed attachment ids were retained.");
Console.WriteLine("Beam and Trail attachment cleanup smoke passed.");
