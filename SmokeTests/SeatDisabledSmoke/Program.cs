using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var seat = new SceneNode { Type = "Seat", Name = "ProbeSeat", Position = [0, 0, 0], Size = [4, .5f, 4], VehicleSeatDisabled = true };
scene.Workspace.Children.Add(seat);
var character = new PlayerCharacterService(scene, new SceneNode { Type = "Player", Name = "LocalPlayer" });
character.Model.Name = "ProbeCharacter";
character.Humanoid.Name = "ProbeHumanoid";
var interaction = new SeatInteractionService(scene, character);
character.Root.Position = [0, 2.05f, 0];
interaction.AfterPhysics();
if (interaction.IsSeated) throw new Exception("Disabled Seat accepted contact.");
if (interaction.Sit(seat, character.Humanoid).Count != 0) throw new Exception("Disabled Seat accepted Sit.");
var script = new GameScript { Source = """
    local seat = workspace.ProbeSeat
    assert(seat.Disabled == true and seat:GetProperty("Disabled") == true)
    local humanoid = workspace.ProbeCharacter.ProbeHumanoid
    seat:Sit(humanoid)
    local changes = 0
    seat:GetPropertyChangedSignal("Disabled"):Connect(function() changes = changes + 1 end)
    local child = Instance.new("Folder", seat)
    child:SetProperty("Name", "Disabled")
    assert(seat.Disabled == true and seat:FindFirstChild("Disabled") == child)
    seat.Disabled = false
    assert(seat.Disabled == false and seat:GetProperty("Disabled") == false)
    seat:Sit(humanoid)
    seat.Disabled = false
    seat.Disabled = "invalid"
    assert(seat.Disabled == false)
    seat:SetProperty("Disabled", true)
    assert(seat.Disabled == true and changes == 2)
    print("SEAT_DISABLED_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
var sitResults = new List<bool>();
var runtime = new LuaXRuntime(scene, output: logs.Add, sitOnSeat: (target, humanoid) =>
{
    if (target is not null) sitResults.Add(interaction.Sit(target, humanoid).Count != 0);
});
runtime.Run(script.Id);
if (!logs.Contains("SEAT_DISABLED_OK")) throw new Exception(string.Join("\n", logs));
if (!seat.VehicleSeatDisabled || !sitResults.SequenceEqual(new[] { false, true }) || !interaction.IsSeated)
    throw new Exception("Same-slice Lua Disabled/Sit did not behave correctly.");
interaction.BeforePhysics(false);
if (interaction.IsSeated) throw new Exception("Disabling did not release occupant on the next physics pass.");
seat.VehicleSeatDisabled = false;
if (interaction.Sit(seat, character.Humanoid).Count == 0 || !interaction.IsSeated) throw new Exception("Enabled Seat did not accept Sit.");
seat.VehicleSeatDisabled = true;
interaction.BeforePhysics(false);
if (interaction.IsSeated || seat.Occupant != string.Empty) throw new Exception("Disabling did not release occupant.");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
if (!restored.Workspace.Children.Single(n => n.Name == "ProbeSeat").VehicleSeatDisabled) throw new Exception("Seat Disabled was not persisted.");
Console.WriteLine("Seat disabled smoke passed.");
