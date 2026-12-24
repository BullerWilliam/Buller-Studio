using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    assert(string.format('%* %*', 1, 2) == '1 2', 'format any')
    assert(string.format('%*|%*|%*', true, false, nil) == 'true|false|nil')
    assert(string.format('%*', '') == '')
    local count = 0
    local object = setmetatable({}, {__tostring=function() count=count+1; return 'hello%*' end})
    assert(string.format('[%*]', object) == '[hello%*]' and count == 1)
    assert(string.format('%04d %% %* %s %.2f', 7, object, 'tail', 1.25) == '0007 % hello%* tail 1.25' and count==2)
    assert(string.format('%%* %* %%', 'ok') == '%* ok %')
    assert(('value=%*'):format(true) == 'value=true')
    local binary = string.char(0,255,1)
    assert(string.format('%*', binary) == binary)
    assert(string.format('%*', 'ø😀') == 'ø😀')
    assert(string.format('%*', workspace) == tostring(workspace))
    assert(string.format('%*', Vector3.new(1,2,3)) == tostring(Vector3.new(1,2,3)))
    local function values() return nil, nil end
    assert(string.format('%* %*', values()) == 'nil nil')
    assert(not pcall(string.format, '%*'))
    assert(not pcall(string.format, '%* %* %*', values()))
    assert(not pcall(string.format, '%4*', 1))
    assert(not pcall(string.format, '%* %', 1))
    assert(not pcall(string.format, '%* %d', 1, {}))
    local bad = setmetatable({}, {__tostring=function() error('bad') end})
    assert(not pcall(string.format, '%*', bad))
    assert(string.format('%*', 'after failure') == 'after failure')
    assert(string.format('%04d %s %.2f %%', 7, 'tail', 1.25) == '0007 tail 1.25 %')
    assert(string.format('%%*') == '%*')
    print('LUAU_STRING_FORMAT_ANY_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_STRING_FORMAT_ANY_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_STRING_FORMAT_ANY_OK");
