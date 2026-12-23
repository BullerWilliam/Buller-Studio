using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local nan=0/0
    assert(math.min(2,nan,1)==1,"later NaN minimum ignored")
    assert(math.max(2,nan,3)==3,"later NaN maximum ignored")
    assert(math.min(nan,2)~=math.min(nan,2) and math.max(nan,2)~=math.max(nan,2),"first NaN retained")
    assert(math.min("0x10","2.5","3e1")==2.5 and math.max("0x10","2.5","3e1")==30)
    assert(math.min(math.huge,-math.huge)==-math.huge and math.max(math.huge,-math.huge)==math.huge)
    assert(not pcall(math.min) and not pcall(math.max) and not pcall(math.min,1,{}) and not pcall(math.max,1,true))
    local raw=buffer.create(8)
    buffer.writeu8(raw,7,128)
    local negzero=buffer.readf64(raw,0)
    assert(1/math.min(0,negzero)==math.huge and 1/math.min(negzero,0)==-math.huge,"minimum ties retain first sign")
    assert(1/math.max(0,negzero)==math.huge and 1/math.max(negzero,0)==-math.huge,"maximum ties retain first sign")
    assert(math.log(1024,2)==10 and math.log(1000,10)==3)
    assert(math.log("0x10","2")==4)
    assert(math.log(0)==-math.huge and math.log(-1)~=math.log(-1))
    assert(math.log(10,1)==math.huge and math.log(1,1)~=math.log(1,1),"base one IEEE result")
    assert(math.log(2,0)==0 and 1/math.log(2,0)==-math.huge,"base zero IEEE result")
    assert(not pcall(math.log) and not pcall(math.log,2,{}))
    print("LUAU_MATH_EXTREMA_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LUAU_MATH_EXTREMA_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_MATH_EXTREMA_OK");
