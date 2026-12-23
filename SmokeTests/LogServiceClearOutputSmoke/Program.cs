using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local service = game:GetService("LogService")
    print("before")
    local snapshot=service:GetLogHistory()
    assert(#snapshot==1 and snapshot[1].message=="before")
    service:ClearOutput()
    assert(#service:GetLogHistory()==0 and snapshot[1].message=="before")
    local hits=0
    local listener=service.MessageOut:Connect(function(message, severity, context)
        hits=hits+1
        if message=="clear trigger" then
            assert(severity==Enum.MessageType.MessageWarning and context==nil)
            service:ClearOutput()
            print("nested after clear")
        end
    end)
    warn("clear trigger")
    assert(listener.Connected and hits==1)
    local history=service:GetLogHistory()
    assert(#history==1 and history[1].message=="nested after clear")
    assert(not pcall(function() service:ClearOutput(1) end))
    assert(#service:GetLogHistory()==1)
    assert(not pcall(function() service.ClearOutput({}) end))
    assert(#service:GetLogHistory()==1)
    service.ClearOutput()
    assert(#service:GetLogHistory()==0 and listener.Connected)
    print("after")
    assert(hits==2 and #service:GetLogHistory()==1 and service:GetLogHistory()[1].message=="after")
    listener:Disconnect()
    print("LOG_CLEAR_OK")
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
var visibleOutput = new List<string>();
new LuaXRuntime(scene, output: message => { logs.Add(message); visibleOutput.Add(message); },
    clearOutput: () => { logs.Add("CLEAR_HOST"); visibleOutput.Clear(); }).Run(lua.Id);
var expected = new[] { "before", "CLEAR_HOST", "Warning: clear trigger", "CLEAR_HOST", "nested after clear", "CLEAR_HOST", "after", "LOG_CLEAR_OK", $"{lua.Name} finished." };
if (!logs.SequenceEqual(expected) || !visibleOutput.SequenceEqual(expected[^3..])) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LOG_CLEAR_OK");
