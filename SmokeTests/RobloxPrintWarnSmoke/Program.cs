using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local service = game:GetService('LogService')
    local calls = 0
    local object = setmetatable({}, {__tostring=function(value) calls=calls+1; return 'custom' end})
    print(object)
    assert(calls == 1 and service:GetLogHistory()[1].message == 'custom', 'print metamethod')
    warn(object)
    assert(calls == 2 and service:GetLogHistory()[2].message == 'custom', 'warn metamethod')
    local old = tostring
    tostring = function() error('global tostring must not run') end
    assert(select('#', print(object, nil, false, 42)) == 0, 'print zero results')
    assert(select('#', warn(object)) == 0, 'warn zero results')
    tostring = old
    assert(calls == 4, 'metamethod exactly once')
    local history = service:GetLogHistory()
    assert(history[3].message == 'custom\tnil\tfalse\t42' and history[3].messageType == Enum.MessageType.MessageOutput)
    assert(history[4].message == 'custom' and history[4].messageType == Enum.MessageType.MessageWarning)
    print()
    warn(nil)
    history = service:GetLogHistory()
    assert(history[5].message == '' and history[6].message == 'nil', 'empty versus nil')
    local bad = setmetatable({}, {__tostring=function() error('bad string') end})
    assert(not pcall(print, bad), 'metamethod error')
    assert(#service:GetLogHistory() == 6, 'no partial message')
    print('ROBLOX_PRINT_WARN_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("ROBLOX_PRINT_WARN_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("ROBLOX_PRINT_WARN_OK");
