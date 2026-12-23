using System.Diagnostics;
using System.Globalization;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var shadow = new SceneNode { Type = "Folder", Name = "GetServerTimeNow" };
scene.Workspace.Children.Add(shadow);
var serverNode = new SceneNode { Type = "Script", Name = "ClockServer" };
var clientNode = new SceneNode { Type = "LocalScript", Name = "ClockClient" };
scene.ServerScriptService.Children.Add(serverNode);
scene.ReplicatedFirst.Children.Add(clientNode);
var server = new GameScript { Id = serverNode.Id, Name = serverNode.Name, Source = """
    local run=game:GetService("RunService")
    assert(run:IsServer() and not run:IsClient())
    assert(workspace:FindFirstChild("GetServerTimeNow").ClassName=="Folder")
    assert(type(workspace.GetServerTimeNow)=="function")
    local t=workspace:GetServerTimeNow()
    assert(type(t)=="number" and t>0 and t<math.huge)
    local last=t
    for i=1,100 do
        local nextTime=workspace:GetServerTimeNow()
        assert(nextTime>=last)
        last=nextTime
    end
    assert(workspace.GetServerTimeNow()>=last)
    assert(not pcall(function() workspace:GetServerTimeNow(123) end))
    assert(not pcall(function() workspace.GetServerTimeNow({Id=workspace.Id}) end))
    print("CLOCK_SERVER:"..string.format("%.6f",t))
    """ };
var client = new GameScript { Id = clientNode.Id, Name = clientNode.Name, Source = """
    local run=game:GetService("RunService")
    assert(run:IsClient() and not run:IsServer())
    local t=game:GetService("Workspace"):GetServerTimeNow()
    print("CLOCK_CLIENT:"..string.format("%.6f",t))
    """ };
scene.Scripts.AddRange([server, client]);
var logs = new List<string>();
var before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d;
var elapsed = Stopwatch.StartNew();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(server.Id);
runtime.SetSimulationPaused(true);
Thread.Sleep(60);
runtime.Run(client.Id);
var after = before + elapsed.Elapsed.TotalSeconds;
if (!logs.SequenceEqual([logs.FirstOrDefault(line => line.StartsWith("CLOCK_SERVER:")) ?? "missing server clock", "ClockServer finished.", logs.FirstOrDefault(line => line.StartsWith("CLOCK_CLIENT:")) ?? "missing client clock", "ClockClient finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
var serverTime = double.Parse(logs[0]["CLOCK_SERVER:".Length..], CultureInfo.InvariantCulture);
var clientTime = double.Parse(logs[2]["CLOCK_CLIENT:".Length..], CultureInfo.InvariantCulture);
if (!double.IsFinite(serverTime) || !double.IsFinite(clientTime) || serverTime < before - .1 || clientTime > after + .1 || clientTime - serverTime < .04)
    throw new Exception($"Expected monotonic shared local epoch across pause: {serverTime}, {clientTime}, bounds [{before}, {after}]");
Console.WriteLine("WORKSPACE_SERVER_CLOCK_OK");
