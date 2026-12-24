using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    assert(not pcall(tostring), 'missing argument rejected')
    assert(tostring(nil)=='nil' and tostring(false)=='false' and tostring(42)=='42', 'primitive values')
    local calls=0
    local t=setmetatable({}, {__tostring=function(self) calls=calls+1; return 42,'ignored' end})
    assert(tostring(t)=='42' and calls==1, 'numeric metamethod result coerced')
    assert(select('#',tostring(t))==1 and calls==2, 'one result')
    for _,value in ipairs({false,true,{}}) do
        local bad=setmetatable({}, {__tostring=function() return value end})
        assert(not pcall(tostring,bad), 'invalid metamethod result')
    end
    local none=setmetatable({}, {__tostring=function() end})
    assert(not pcall(tostring,none), 'no metamethod result rejected')
    local binary=string.char(0,128,255)
    local good=setmetatable({}, {__tostring=function() return binary end})
    assert(tostring(good)==binary and string.format('%*',good)==binary, 'binary result')
    assert(string.format('%*',t)=='42' and calls==3, 'format uses coercion')
    print(t)
    assert(calls==4 and game:GetService('LogService'):GetLogHistory()[1].message=='42','print uses coercion')
    assert(tostring(vector.create(1,2,3))=='1, 2, 3', 'vector display preserved')
    local proxy=newproxy(true)
    getmetatable(proxy).__tostring=function() return 'proxy' end
    assert(tostring(proxy)=='proxy','proxy display')
    getmetatable(proxy).__tostring=function() return 7 end
    assert(tostring(proxy)=='7','numeric proxy display')
    local protected=setmetatable({}, {__metatable=false,__tostring=function() return 8 end})
    assert(getmetatable(protected)==false and tostring(protected)=='8','protected metatable conversion')
    local failing=setmetatable({}, {__tostring=function() error('marker') end})
    local ok,message=pcall(tostring,failing)
    assert(not ok and string.find(message,'marker',1,true) and tostring(3)=='3','error propagates and recovers: '..tostring(ok)..' '..tostring(message)..' '..tostring(3))
    local f,source=debug.info(tostring,'fs')
    assert(f==tostring and source=='[C]','native callback identity')
    print('LUAU_TOSTRING_SEMANTICS_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_TOSTRING_SEMANTICS_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_TOSTRING_SEMANTICS_OK");
