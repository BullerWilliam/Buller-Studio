using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var logs = new List<string>();
var script = new GameScript { Source = """
    local function tuple(...)
        assert(select("#",...)==3)
        local a,b,c=...
        assert(a==4 and b==nil and c=="last")
    end
    task.spawn(function(...) tuple(...); print("SPAWN_OK") end,4,nil,"last")
    task.defer(function(...) tuple(...); print("DEFER_OK") end,4,nil,"last")
    task.delay(.1,function(...) tuple(...); print("DELAY_OK") end,4,nil,"last")
    local cancelled=task.delay(.1,function() print("STALE_DELAY") end)
    task.cancel(cancelled)
    local active=task.spawn(function() task.wait(.1); print("STALE_ACTIVE") end)
    task.cancel(active)
    task.spawn(function()
        local elapsed=task.wait(.1)
        assert(elapsed>=.1)
        print("WAIT_OK")
    end)
    print("CALLER_OK")
    """ };
scene.Scripts.Add(script);
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(script.Id);
if (!logs.Contains("SPAWN_OK") || !logs.Contains("CALLER_OK") || logs.IndexOf("SPAWN_OK") >= logs.IndexOf("CALLER_OK")) throw new Exception(string.Join(" | ",logs));
if (logs.Contains("DEFER_OK") && logs.IndexOf("DEFER_OK") <= logs.IndexOf("CALLER_OK")) throw new Exception("Deferred task ran inline.");
if (logs.Contains("DELAY_OK") || logs.Contains("WAIT_OK")) throw new Exception("Delayed task ran inline.");
runtime.Update(.05f);
if (logs.Contains("DELAY_OK") || logs.Contains("WAIT_OK")) throw new Exception("Delayed task ran early.");
runtime.Update(.05f);
runtime.Update(.05f);
foreach (var entry in new[] {"SPAWN_OK", "DEFER_OK", "DELAY_OK", "WAIT_OK", "CALLER_OK"})
    if (logs.Count(line=>line==entry)!=1) throw new Exception(string.Join(" | ",logs));
if (logs.Contains("STALE_DELAY") || logs.Contains("STALE_ACTIVE") || logs.Any(line=>line.Contains("assertion failed",StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(" | ",logs));
Console.WriteLine("Task scheduling order, tuple payloads and cancellation passed.");
