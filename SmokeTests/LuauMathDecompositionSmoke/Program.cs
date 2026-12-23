using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local function parts(x, fraction, exponent)
        local m,e=math.frexp(x)
        assert(m==fraction and e==exponent,"frexp "..tostring(x)..": "..tostring(m)..","..tostring(e))
        assert(math.ldexp(m,e)==x,"ldexp roundtrip "..tostring(x))
    end
    parts(1,0.5,1)
    parts(-3,-0.75,2)
    parts(0.125,0.5,-2)
    local minimum=5e-324
    assert(minimum>0,"subnormal fixture")
    parts(minimum,0.5,-1073)
    parts(-minimum,-0.5,-1073)
    parts(2.2250738585072014e-308,0.5,-1021)
    parts(1.7976931348623157e308,0.9999999999999999,1024)
    local bits=buffer.create(8)
    buffer.writeu8(bits,7,128)
    local negzero=buffer.readf64(bits,0)
    local z,e=math.frexp(negzero)
    assert(z==0 and 1/z==-math.huge and e==0,"frexp signed zero")
    assert(math.ldexp(0,2000)==0 and math.ldexp(1,1024)==math.huge)
    assert(math.ldexp(1,-1075)==0 and 1/math.ldexp(-1,-1075)==-math.huge)
    assert(math.ldexp(0.5,2.9)==2,"exponent truncation")
    assert(not pcall(math.ldexp,1,1e99) and not pcall(math.ldexp,1,math.huge))
    assert(not pcall(math.frexp,{}))
    local function decomposition(n, whole, fraction)
        local i,f=math.modf(n)
        assert(i==whole and f==fraction,"modf "..tostring(n)..": "..tostring(i)..","..tostring(f))
    end
    decomposition(-1.5,-1,-0.5)
    decomposition(math.huge,math.huge,0)
    decomposition(-math.huge,-math.huge,0)
    local i,f=math.modf(-1)
    assert(i==-1 and 1/f==-math.huge,"modf fractional negative zero")
    i,f=math.modf(negzero)
    assert(1/i==-math.huge and 1/f==-math.huge,"modf input negative zero")
    i,f=math.modf(0/0)
    assert(i~=i and f~=f,"modf NaN")
    print("LUAU_MATH_DECOMPOSITION_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LUAU_MATH_DECOMPOSITION_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_MATH_DECOMPOSITION_OK");
