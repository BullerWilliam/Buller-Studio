using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
GameScript Module(string name, string source)
{
    var node = new SceneNode { Type = "ModuleScript", Name = name };
    scene.ReplicatedStorage.Children.Add(node);
    var script = new GameScript { Id = node.Id, Name = node.Name, Source = source };
    scene.Scripts.Add(script);
    return script;
}
var shared = Module("Shared", "print('SHARED_EXECUTED'); return { Count = 1 }");
Module("Delayed", "task.wait(0.1); print('DELAYED_EXECUTED'); return { Value = 9 }");
Module("Recursive", "return require(script)");
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
void Run(string source)
{
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    runtime.Run(script.Id);
}
void Require(params string[] expected)
{
    foreach (var line in expected)
        if (logs.Count(item => item == line) != 1)
            throw new Exception("Missing or duplicate " + line + ": " + string.Join(" | ", logs));
}
runtime.Run(shared.Id);
if (logs.Contains("SHARED_EXECUTED")) throw new Exception("Unrequired module ran.");
Run("""
    local shared = require(game.ReplicatedStorage.Shared)
    assert(shared.Count == 1)
    shared.Count = 7
    print("FIRST_REQUIRE_OK")
    """);
Run("""
    local shared = require(game.ReplicatedStorage.Shared)
    assert(shared.Count == 7)
    print("CACHED_REQUIRE_OK")
    """);
Require("SHARED_EXECUTED", "FIRST_REQUIRE_OK", "CACHED_REQUIRE_OK");
Run("""
    assert(require(game.ReplicatedStorage.Delayed).Value == 9)
    print("DELAYED_FIRST_OK")
    """);
Run("""
    assert(require(game.ReplicatedStorage.Delayed).Value == 9)
    print("DELAYED_SECOND_OK")
    """);
if (logs.Contains("DELAYED_FIRST_OK") || logs.Contains("DELAYED_SECOND_OK")) throw new Exception("Concurrent require did not yield.");
runtime.Update(.05f);
runtime.Update(.05f);
Require("DELAYED_EXECUTED", "DELAYED_FIRST_OK", "DELAYED_SECOND_OK");
Run("""
    local ok = pcall(function() require(game.ReplicatedStorage.Recursive) end)
    assert(not ok)
    print("RECURSION_REJECTED_OK")
    """);
Require("RECURSION_REJECTED_OK");
if (logs.Any(line => line.Contains("assertion failed", StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(" | ", logs));
Console.WriteLine("Module cache, concurrent require, and recursion passed.");
