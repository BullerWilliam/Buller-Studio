using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local v=vector.normalize(vector.create(1,1,3))
    assert(v.x==0.30151134729385376 and v.y==0.30151134729385376 and v.z==0.9045340418815613, 'single reciprocal normalization')
    assert(vector.create(1,2,3,4)==vector.create(1,2,3), 'three-wide extras ignored')
    assert(vector.create(1,2,3,{},nil)==vector.create(1,2,3), 'ignored extras not validated')
    assert(vector.create(1,2)==vector.create(1,2,0), 'absent third component')
    assert(not pcall(vector.create,1) and not pcall(vector.create,1,2,nil) and not pcall(vector.create,1,2,{}), 'required components')
    assert(not pcall(function() return v.w end), 'still exactly three components')
    local zero=vector.normalize(vector.zero)
    assert(math.isnan(zero.x) and math.isnan(zero.y) and math.isnan(zero.z), 'zero normalization')
    local huge=vector.normalize(vector.create(1e38,2e38,0))
    assert(huge.x==0 and huge.y==0 and huge.z==0, 'single precision overflow')
    local tiny=vector.normalize(vector.create(1e-30,0,-1e-30))
    assert(tiny.x==math.huge and math.isnan(tiny.y) and tiny.z==-math.huge, 'single precision underflow')
    assert(vector.magnitude(vector.create(3,4,0))==5 and vector.dot(vector.create(1,2,3),vector.create(4,5,6))==32, 'neighbor geometry')
    print('LUAU_VECTOR_PRECISION_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_VECTOR_PRECISION_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_VECTOR_PRECISION_OK");
