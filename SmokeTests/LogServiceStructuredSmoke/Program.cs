using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var lua = new GameScript { Source = """
local svc = game:GetService("LogService")
assert(type(svc.Output) == "function" and type(svc.Info) == "function" and type(svc.Warn) == "function", "structured logging missing")
local model = Instance.new("Model", workspace)
model.Name = "Model"
local part = Instance.new("Part", model)
part.Name = "Original"
local firstHits, secondHits = 0, 0
local first = svc.MessageOut:Connect(function(message, severity, context)
    firstHits = firstHits + 1
    if context then
        context.val = 999
        if type(context.nested) == "table" then context.nested.flag = false end
    end
end)
local second = svc.MessageOut:Connect(function(message, severity, context)
    secondHits = secondHits + 1
    if message == "Value = {result}: 42, string, {missing}" then
        assert(severity == Enum.MessageType.MessageOutput)
        assert(context.val == 42 and context["1"] == "string" and context.nested.flag == true and context.nested["2"] == 10)
        assert(context.part == "Workspace.Model.Original" and context.fn == "<function>")
        assert(context.vector == "1, 2, 3")
        context.nested.flag = false
    elseif message == "Health false" then
        assert(severity == Enum.MessageType.MessageWarning and context.ok == false)
    elseif message == "cycle" then
        assert(context.self == "<cycle>")
    else
        assert(context == nil)
    end
end)
local context = {val = 42, [1] = "number", ["1"] = "string", nested = {flag = true, [2] = 10}, part = part, fn = function() end, vector = Vector3.new(1,2,3)}
svc:Output("Value = {{result}}: {val}, {1}, {missing}", context)
context.val = -1
context.nested.flag = false
part.Name = "Renamed"
local history = svc:GetLogHistory()
assert(#history == 1 and history[1].context.val == 42 and history[1].context.nested.flag == true)
assert(history[1].context.part == "Workspace.Model.Original")
history[1].context.val = 0
history[1].context.nested.flag = false
assert(svc:GetLogHistory()[1].context.val == 42 and svc:GetLogHistory()[1].context.nested.flag == true)
svc.Info("literal {{a}} {x}")
svc:Warn("Health {ok}", {ok = false})
local cycle = {}
cycle.self = cycle
svc:Info("cycle", cycle)
print("legacy", 3)
warn("legacy warning")
assert(firstHits == 6 and secondHits == 6)
history = svc:GetLogHistory()
assert(#history == 6 and history[2].message == "literal {{a}} {x}" and history[2].messageType == Enum.MessageType.MessageInfo and history[2].context == nil)
assert(history[3].messageType == Enum.MessageType.MessageWarning and history[3].context.ok == false)
assert(history[4].context.self == "<cycle>" and history[5].context == nil and history[6].context == nil)
assert(not pcall(function() svc:Output(123) end))
assert(not pcall(function() svc:Warn("bad", true) end))
assert(not pcall(function() svc:Info("bad", part) end))
assert(not pcall(function() svc:Output("bad", {}, "extra") end))
assert(#svc:GetLogHistory() == 6 and firstHits == 6)
first:Disconnect()
second:Disconnect()
local large = {}
for i=1,400 do large[tostring(i)] = i end
svc:Output("bounded", large)
local count = 0
for _ in pairs(svc:GetLogHistory()[7].context) do count = count + 1 end
assert(count <= 256 and count > 0)
svc:ClearOutput()
assert(#svc:GetLogHistory() == 0 and history[1].context.val == 42)
print("STRUCTURED_LOG_OK")
""" };
project.Scripts.Add(lua);
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(lua.Id);
string[] expected = ["Value = {result}: 42, string, {missing}", "literal {{a}} {x}", "Warning: Health false", "cycle", "legacy\t3", "Warning: legacy warning", "bounded", "STRUCTURED_LOG_OK", $"{lua.Name} finished."];
if (!logs.SequenceEqual(expected)) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("STRUCTURED_LOG_OK");
