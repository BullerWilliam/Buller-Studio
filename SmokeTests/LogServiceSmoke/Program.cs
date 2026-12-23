using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local service = game:GetService("LogService")
        assert(service == game:FindService("LogService") and service == game.LogService)
        assert(typeof(service) == "LogService" and service.Name == "LogService" and service.ClassName == "LogService")
        assert(typeof(service.MessageOut) == "RBXScriptSignal")
        assert(#service:GetLogHistory() == 0)
        local later
        local first = service.MessageOut:Connect(function(message, severity, context)
            assert(context == nil)
            later:Disconnect()
            if message == "hello\t42" then
                assert(severity == Enum.MessageType.MessageOutput)
                print("nested")
            else
                assert(message == "careful" and severity == Enum.MessageType.MessageWarning)
            end
        end)
        later = service.MessageOut:Connect(function() error("STALE_LOG") end)
        assert(typeof(first) == "RBXScriptConnection" and first.Connected)
        print("hello",42)
        warn("careful")
        assert(not later.Connected)
        local snapshot = service:GetLogHistory()
        assert(#snapshot == 3)
        assert(snapshot[1].message == "hello\t42" and snapshot[1].messageType == Enum.MessageType.MessageOutput)
        assert(snapshot[2].message == "nested" and snapshot[2].messageType == Enum.MessageType.MessageOutput)
        assert(snapshot[3].message == "careful" and snapshot[3].messageType == Enum.MessageType.MessageWarning)
        assert(type(snapshot[1].timestamp) == "number" and snapshot[1].timestamp > 0)
        snapshot[1].message = "mutated"
        assert(service:GetLogHistory()[1].message == "hello\t42")
        first:Disconnect()
        first:Disconnect()
        for i = 1, 520 do print(i) end
        local history = service:GetLogHistory()
        assert(#history == 512 and history[1].message == "9" and history[512].message == "520")
        assert(not first.Connected)
        print("LOG_SERVICE_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LOG_SERVICE_OK") || !logs.Contains("Warning: careful") || logs.Any(line => line.Contains("STALE_LOG") || line.Contains("assertion failed")))
    throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("Local LogService lookup, history and message connection passed.");
