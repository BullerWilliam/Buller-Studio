using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local bytes = string.char(0,128,255,1)
    assert(string.reverse(bytes)==string.char(1,255,128,0), 'binary reverse')
    assert(bytes:reverse()==string.char(1,255,128,0), 'method reverse')
    assert(string.len(bytes)==4 and bytes:len()==4, 'binary length')
    assert(string.reverse(1234)=='4321' and string.len(1234)==4, 'numeric coercion')
    assert(not pcall(string.reverse,{}) and not pcall(string.len,true), 'invalid strings')
    assert(select('#',string.byte(bytes,2147483647.9))==0, 'maximum truncation')
    assert(select('#',string.byte(bytes,-2147483648.9))==0, 'minimum truncation')
    assert(select('#',string.byte(bytes,-2147483648.9,2147483647.9))==4, 'truncation range')
    local a,b=string.byte(bytes,'-2.9','-1.9')
    assert(a==255 and b==1, 'numeric-string negative indices')
    assert(not pcall(string.byte,bytes,2147483648) and not pcall(string.byte,bytes,-2147483649), 'overflow')
    assert(not pcall(string.byte,bytes,0/0) and not pcall(string.byte,bytes,math.huge), 'nonfinite')
    assert(string.byte(bytes,1)==0 and string.char(0x2603)=='☃', 'legacy preservation')
    print('LUAU_BYTE_BOUNDARY_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_BYTE_BOUNDARY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_BYTE_BOUNDARY_OK");
