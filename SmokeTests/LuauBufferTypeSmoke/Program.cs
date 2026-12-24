using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local a=buffer.create(4)
    local b=buffer.fromstring(string.char(0,0,0,0))
    assert(type(a)=='buffer' and typeof(a)=='buffer','buffer primitive type')
    assert(type(b)=='buffer' and buffer.len(b)==4,'fromstring type')
    assert(rawequal(a,a) and not rawequal(a,b) and not rawequal(a,{}),'buffer reference equality')
    assert(not pcall(rawget,a,'x') and not pcall(rawset,a,'x',9) and not pcall(rawlen,a),'buffer raw table guards')
    assert(not pcall(next,a) and not pcall(pairs,a) and not pcall(ipairs,a),'buffer iterator guards')
    assert(not pcall(table.clone,a) and not pcall(table.freeze,a),'buffer table library guards')
    assert(getmetatable(a)==nil and not pcall(setmetatable,a,{}),'buffer metatable')
    local iterator,state,control=ipairs({1})
    assert(not pcall(iterator,a,control),'held iterator buffer guard')
    iterator,state,control=pairs({1})
    assert(not pcall(iterator,a,control),'held raw next buffer guard')
    buffer.writeu8(a,0,255)
    assert(buffer.readu8(a,0)==255 and buffer.readu8(b,0)==0,'real bytes unchanged')
    assert(type({})=='table' and typeof({})=='table' and type(vector.zero)=='vector','other type identities')
    assert(type(nil)=='nil' and typeof(nil)=='nil','explicit nil')
    assert(not pcall(type) and not pcall(typeof),'missing type arg')
    print('LUAU_BUFFER_TYPE_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_BUFFER_TYPE_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_BUFFER_TYPE_OK");
