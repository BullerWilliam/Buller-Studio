using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local t={x=1}
    assert(not pcall(rawset,t,'x') and t.x==1,'missing rawset value')
    assert(rawset(t,'x',nil)==t and t.x==nil,'explicit nil removal')
    assert(rawset(t,'false',false,'ignored')==t and rawget(t,'false')==false,'rawset return')
    assert(not pcall(rawget,t),'rawget missing key')
    assert(not pcall(rawequal,1) and not pcall(rawequal),'rawequal missing args')
    assert(rawequal(nil,nil) and not rawequal(nil,false),'raw equality nil')
    assert(not pcall(rawlen) and not pcall(rawlen,1),'rawlen types')
    assert(rawlen('ab')==2 and rawlen({1,2})==2,'rawlen lengths')
    assert(not pcall(setmetatable,t),'setmetatable missing second')
    assert(not pcall(getmetatable),'getmetatable missing arg')
    local calls=0
    local meta={__index=function() calls=calls+1;return 8 end,__newindex=function()calls=calls+1 end,__len=function()calls=calls+1;return 99 end}
    assert(setmetatable(t,meta)==t and getmetatable(t)==meta,'actual metatable')
    assert(rawget(t,'missing')==nil and rawset(t,'other',5)==t and rawlen(t)==0 and calls==0,'metamethod bypass')
    assert(setmetatable(t,nil)==t and getmetatable(t)==nil,'explicit metatable clear')
    local protected=setmetatable({}, {__metatable=false})
    assert(getmetatable(protected)==false and not pcall(setmetatable,protected,nil),'false protected metatable')
    assert(not pcall(rawset,table.freeze({}),'x',1),'frozen guard')
    assert(not pcall(rawget,vector.zero,'x') and not pcall(rawset,vector.zero,'x',1),'vector guards')
    local nanv=vector.create(0/0,0,0)
    assert(not rawequal(nanv,nanv),'vector raw equality')
    print('LUAU_RAW_ARGUMENT_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_RAW_ARGUMENT_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_RAW_ARGUMENT_OK");
