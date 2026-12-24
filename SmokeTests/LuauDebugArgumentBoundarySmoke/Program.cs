using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local nul=string.char(0)
    local f,name=debug.info(-0.9,'fn')
    assert(f==debug.info and name=='info','negative fraction truncates to zero')
    assert(select('#',debug.info(2147483647.9,'f'))==0,'maximum level fraction truncates')
    assert(not pcall(debug.info,-1.1,'n') and not pcall(debug.info,2147483648,'n'),'out of range levels rejected')
    assert(debug.info(0,'n'..nul..'invalid')=='info','NUL ends options')
    assert(select('#',debug.info(0,nul..'n'))==0,'empty options before NUL')
    assert(not pcall(debug.info,0,'nn'..nul),'duplicate options before NUL rejected')
    local trace=debug.traceback('marker'..nul..'ignored',-0.9)
    assert(string.find(trace,'marker',1,true) and not string.find(trace,'ignored',1,true),'traceback message terminates at NUL')
    assert(type(debug.traceback(nil,2147483647.9))=='string','traceback maximum level')
    local env=getfenv()
    assert(getfenv(1.9)==env and getfenv('1.9')==env,'current caller level conversion')
    assert(not pcall(getfenv,0.9) and not pcall(getfenv,2.1) and not pcall(getfenv,math.huge),'unavailable level forms remain rejected')
    assert(not pcall(getfenv,print),'host environments remain unavailable')
    print('LUAU_DEBUG_ARGUMENT_BOUNDARY_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_DEBUG_ARGUMENT_BOUNDARY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_DEBUG_ARGUMENT_BOUNDARY_OK");
