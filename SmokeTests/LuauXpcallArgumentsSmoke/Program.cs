using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local handlerCalls=0
    local function handler(message) handlerCalls=handlerCalls+1; return 'handled: '..message end
    local marker={}
    local values=table.pack(xpcall(function(...) assert(select('#',...)==3,'argument arity'); return ... end,handler,marker,false,nil))
    assert(values.n==4 and values[1]==true and values[2]==marker and values[3]==false and values[4]==nil and handlerCalls==0,'xpcall argument forwarding')
    local empty=table.pack(xpcall(function() end,handler))
    assert(empty.n==1 and empty[1]==true,'zero result')
    local ok,message=xpcall(function(a,b) assert(a==marker and b==7); error('marker-error',0) end,handler,marker,7)
    assert(not ok and message=='handled: marker-error' and handlerCalls==1,'handler receives error')
    local callable=setmetatable({}, {__call=function(self,x) return x*2 end})
    local pSuccess,pResult=pcall(callable,4)
    assert(pSuccess and pResult==8,'pcall callable target')
    local success,result=xpcall(callable,handler,3)
    assert(success and result==6,'callable target')
    local proxy=newproxy(true)
    getmetatable(proxy).__call=function(self,...) assert(self==proxy); return ... end
    local forwarded=table.pack(xpcall(proxy,handler,marker,nil,false))
    assert(forwarded.n==4 and forwarded[1]==true and forwarded[2]==marker and forwarded[3]==nil and forwarded[4]==false,'proxy callable')
    local bad=table.pack(xpcall({},handler))
    assert(bad.n==2 and bad[1]==false and string.find(bad[2],'handled:',1,true) and handlerCalls==2,'noncallable protected error')
    assert(not pcall(nil),'explicit nil target protected')
    assert(not pcall(pcall),'missing target rejected')
    local f,source=debug.info(xpcall,'fs')
    assert(f==xpcall and source=='[C]','builtin metadata')
    assert(not pcall(xpcall,function() end,{}) and not pcall(xpcall,function() end), 'handler required')
    print('LUAU_XPCALL_ARGUMENTS_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_XPCALL_ARGUMENTS_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_XPCALL_ARGUMENTS_OK");
