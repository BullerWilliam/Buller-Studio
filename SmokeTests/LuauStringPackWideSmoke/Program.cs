using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local zero=string.char(0)
    local ff=string.char(255)
    local data=string.pack('<i16',-1)
    assert(#data==16 and data==string.rep(ff,16),'negative sign extension')
    local result,pos=string.unpack('<i16',data)
    assert(result==-1 and pos==17,'negative wide unpack')
    data=string.pack('>I16',2^48)
    assert(#data==16 and data==string.rep(zero,9)..string.char(1)..string.rep(zero,6),'unsigned extension')
    result,pos=string.unpack('>I16',data)
    assert(result==2^48 and pos==17,'unsigned wide unpack')
    assert(not pcall(string.unpack,'<I16',string.rep(zero,8)..string.char(1)..string.rep(zero,7)),'unsigned overflow beyond 64 bits')
    assert(not pcall(string.unpack,'>I16',string.rep(zero,7)..string.char(1)..string.rep(zero,8)),'big endian unsigned overflow')
    assert(not pcall(string.unpack,'<i9',string.rep(zero,7)..string.char(128)..zero),'signed positive overflow')
    assert(not pcall(string.unpack,'>i9',ff..string.rep(zero,8)),'signed negative overflow')
    assert(string.unpack('<i9',string.rep(zero,7)..string.char(128)..ff)==-2^63,'minimum signed sign extension')
    assert(string.unpack('>i9',zero..string.char(127)..string.rep(ff,7))==2^63,'maximum signed rounded double')
    assert(string.unpack('<I9',string.rep(ff,8)..zero)==2^64,'maximum unsigned rounded double')
    assert(not pcall(string.pack,'i16',2^63) and not pcall(string.pack,'i16',-2^64),'signed pack bound')
    assert(not pcall(string.pack,'I16',2^64),'unsigned pack bound')
    data=string.pack('>i16',-2^63)
    assert(data==string.rep(ff,8)..string.char(128)..string.rep(zero,7),'min signed packing')
    assert(string.packsize('i16I9')==25,'format width unchanged')
    print('LUAU_STRING_PACK_WIDE_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_STRING_PACK_WIDE_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_STRING_PACK_WIDE_OK");
