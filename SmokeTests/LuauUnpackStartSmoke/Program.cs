using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local a,nextpos=string.unpack('B','ABC',0)
    assert(a==65 and nextpos==2,'zero starts at first byte')
    a,nextpos=string.unpack('B','ABC',-99)
    assert(a==65 and nextpos==2,'too-negative starts at first byte')
    a,nextpos=string.unpack('B','ABC',-2147483648)
    assert(a==65 and nextpos==2,'minimum signed index')
    a,nextpos=string.unpack('B','ABC',2.9)
    assert(a==66 and nextpos==3,'positive fractional start')
    a,nextpos=string.unpack('B','ABC',-1.9)
    assert(a==67 and nextpos==4,'negative fractional start')
    a,nextpos=string.unpack('B','ABC','2')
    assert(a==66 and nextpos==3,'numeric string position')
    a,nextpos=string.unpack('B','ABC',nil)
    assert(a==65 and nextpos==2,'nil defaults to first byte')
    assert(string.unpack('','ABC',4)==4 and string.unpack('','',0)==1,'empty format boundary')
    assert(not pcall(string.unpack,'B','ABC',4) and not pcall(string.unpack,'','ABC',5),'past end bounds')
    assert(not pcall(string.unpack,'B','ABC',math.huge) and not pcall(string.unpack,'B','ABC',0/0),'nonfinite rejected')
    assert(not pcall(string.unpack,'B','ABC',-2147483649) and not pcall(string.unpack,'B','ABC',2147483648),'signed bounds')
    local bytes=string.char(1,2,3,4,0x78,0x56,0x34,0x12)
    a,nextpos=string.unpack('<!4 I4',bytes,2)
    assert(a==0x12345678 and nextpos==9,'padding uses absolute offset')
    print('LUAU_UNPACK_START_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_UNPACK_START_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_UNPACK_START_OK");
