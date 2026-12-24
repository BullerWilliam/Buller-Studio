using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local b=buffer.create('32')
    assert(buffer.len(b)==32,'numeric string size')
    assert(buffer.len(buffer.create(4,'ignored'),'extra')==4,'ignored extra arguments')
    buffer.writeu16(b,'1','0xABCD',{})
    assert(buffer.readu16(b,'1','ignored')==0xABCD,'coercion integer I/O')
    buffer.writef64(b,'3','-1.25',false)
    assert(buffer.readf64(b,'3')==-1.25,'coercion float I/O')
    buffer.writebits(b,'96','5','31',{})
    assert(buffer.readbits(b,'96','5',false)==31,'bit coercion')
    local source=buffer.fromstring(12345,'ignored')
    assert(buffer.tostring(source,'ignored')=='12345','numeric string input')
    buffer.copy(b,'14',source,'1','3','ignored')
    assert(buffer.readstring(b,'14','3','ignored')=='234','copy coercion')
    buffer.fill(b,'17','65','3','ignored')
    assert(buffer.readstring(b,17,3)=='AAA','fill coercion')
    buffer.writestring(b,'20',6789,'3','ignored')
    assert(buffer.readstring(b,20,3)=='678','writestring numeric coercion')
    buffer.writevectorf32x2(b,'24',vector.create(1.25,-2.5),false)
    assert(buffer.readvectorf32x2(b,'24','extra')==vector.create(1.25,-2.5,0),'vector offset coercion')
    local before=buffer.tostring(b)
    assert(not pcall(buffer.writeu8,b,'1.5',3) and not pcall(buffer.writebits,b,1,'2.5',4),'strict fractional bounds retained')
    assert(not pcall(buffer.writeu8,b,'bad',3) and not pcall(buffer.writeu8,b,0,true) and not pcall(buffer.writeu8,b,0,'nan'),'invalid numeric input')
    assert(not pcall(buffer.copy,b,'33',source) and not pcall(buffer.writestring,b,0,{}),'invalid range/type')
    assert(not pcall(buffer.create) and not pcall(buffer.writeu16,b,0),'missing required args')
    assert(buffer.tostring(b)==before,'failed writes atomic')
    assert(not pcall(buffer.fromstring,'☃'),'local byte string domain retained')
    print('LUAU_BUFFER_ARGUMENT_COERCION_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_BUFFER_ARGUMENT_COERCION_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_BUFFER_ARGUMENT_COERCION_OK");
