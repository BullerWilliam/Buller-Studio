using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local current=coroutine.running()
    assert(type(current)=='thread' and select('#',coroutine.running())==1,'running one thread: '..type(current)..' '..select('#',coroutine.running()))
    assert(coroutine.status(current)=='running','running status')
    local c=coroutine.create(function(value)
        assert(coroutine.status(current)=='normal','parent normal')
        assert(coroutine.running()~=current and select('#',coroutine.running())==1,'nested identity')
        local a,b=coroutine.yield(value,nil,false)
        assert(a==9 and b==nil,'resume inputs')
        return nil,8,nil
    end)
    assert(coroutine.status(c)=='suspended')
    local result=table.pack(coroutine.resume(c,4))
    assert(result.n==4 and result[1]==true and result[2]==4 and result[3]==nil and result[4]==false,'yield result arity')
    assert(coroutine.status(c)=='suspended')
    result=table.pack(coroutine.resume(c,9,nil))
    assert(result.n==4 and result[1]==true and result[2]==nil and result[3]==8 and result[4]==nil,'return arity')
    assert(coroutine.status(c)=='dead')
    local ok,message=coroutine.resume(c)
    assert(ok==false and type(message)=='string','resume dead false')
    local w=coroutine.wrap(function()
        local thread=coroutine.running()
        assert(type(thread)=='thread' and select('#',coroutine.running())==1)
        assert(coroutine.status(thread)=='running')
        coroutine.yield(thread)
        assert(coroutine.running()==thread)
        return thread
    end)
    local wrapped=w()
    assert(type(wrapped)=='thread' and wrapped~=current and coroutine.status(wrapped)=='suspended')
    assert(w()==wrapped and coroutine.status(wrapped)=='dead')
    print('LUAU_COROUTINE_RESULT_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_COROUTINE_RESULT_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_COROUTINE_RESULT_OK");
