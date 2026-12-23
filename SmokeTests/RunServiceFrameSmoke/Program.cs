using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var frameProject = new GameProject();
frameProject.Workspace.Gravity = 0;
var frameProbe = new SceneNode { Type = "Part", Name = "FrameProbe", Position = [0, 2, 0], Anchored = false };
frameProject.Workspace.Children.Add(frameProbe);
var frameScriptNode = new SceneNode { Type = "Script", Name = "FrameListener" };
frameProject.ServerScriptService.Children.Add(frameScriptNode);
frameProject.Scripts.Add(new GameScript
{
    Id = frameScriptNode.Id,
    Name = frameScriptNode.Name,
    Source = """
        local rs = game:GetService('RunService')
        print('frame-service', rs == game.RunService, typeof(rs), rs:IsRunning(), rs:IsStudio(), rs:IsEdit())
        local pre
        pre = rs.PreSimulation:Connect(function(dt)
            print('frame-pre', dt)
            workspace.FrameProbe.Velocity = Vector3.new(0, 10, 0)
            pre:Disconnect()
        end)
        rs.PostSimulation:Connect(function(dt) print('frame-post', dt, workspace.FrameProbe.Position.Y) end)
        rs.Heartbeat:Connect(function(dt) print('frame-heartbeat', dt) end)
        rs.PreRender:Connect(function(dt) print('frame-render', dt) end)
        """
});
var frameOutput = new List<string>();
var frameRuntime = new LuaXRuntime(frameProject, output: frameOutput.Add);
frameRuntime.Run(frameScriptNode.Id);
var framePhysics = new PhysicsSimulationService(frameProject, node =>
{
    frameRuntime.SynchronizeExternalProperty(node, "Position");
    frameRuntime.SynchronizeExternalProperty(node, "Velocity");
});
frameRuntime.UpdateBeforePhysics(.1f);
if (frameProbe.Velocity[1] != 10) throw new Exception("PreSimulation did not run before physics.");
framePhysics.Step(.1f);
frameRuntime.UpdateTouched(.1f);
var postLine = frameOutput.FirstOrDefault(line => line.StartsWith("frame-post\t", StringComparison.Ordinal));
if (Math.Abs(frameProbe.Position[1] - 3) > .001f
    || !frameOutput.Contains("frame-service\ttrue\tRunService\ttrue\ttrue\tfalse")
    || postLine is null
    || !double.TryParse(postLine.Split('\t')[^1], System.Globalization.CultureInfo.InvariantCulture, out var postPosition)
    || Math.Abs(postPosition - 3) > .001)
    throw new Exception("RunService context or post-physics position failed: " + string.Join(" | ", frameOutput));
var preIndex = frameOutput.FindIndex(line => line.StartsWith("frame-pre\t", StringComparison.Ordinal));
var postIndex = frameOutput.FindIndex(line => line.StartsWith("frame-post\t", StringComparison.Ordinal));
var heartbeatIndex = frameOutput.FindIndex(line => line.StartsWith("frame-heartbeat\t", StringComparison.Ordinal));
var renderIndex = frameOutput.FindIndex(line => line.StartsWith("frame-render\t", StringComparison.Ordinal));
if (preIndex < 0 || postIndex <= preIndex || heartbeatIndex <= postIndex || renderIndex <= heartbeatIndex)
    throw new Exception("RunService frame phases fired out of order: " + string.Join(" | ", frameOutput));
frameRuntime.UpdateBeforePhysics(.1f);
framePhysics.Step(.1f);
frameRuntime.UpdateTouched(.1f);
if (frameOutput.Count(line => line.StartsWith("frame-pre\t", StringComparison.Ordinal)) != 1
    || frameOutput.Count(line => line.StartsWith("frame-heartbeat\t", StringComparison.Ordinal)) != 2)
    throw new Exception("RunService connection lifecycle failed: " + string.Join(" | ", frameOutput));
var frameDisabler = new GameScript { Source = "game.ServerScriptService.FrameListener.Enabled = false" };
frameProject.Scripts.Add(frameDisabler);
frameRuntime.Run(frameDisabler.Id);
frameRuntime.UpdateBeforePhysics(.1f);
framePhysics.Step(.1f);
frameRuntime.UpdateTouched(.1f);
if (frameOutput.Count(line => line.StartsWith("frame-heartbeat\t", StringComparison.Ordinal)) != 2)
    throw new Exception("A disabled Script kept receiving RunService signals: " + string.Join(" | ", frameOutput));

Console.WriteLine("RunService logical frame phases passed.");
