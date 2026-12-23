using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Name="RandomFirst",Source="""
    local cases={
        {0,{0x67790CE9,0x3FE1A586},2,-7,{0xAD2AB199,0x3FEC449F},1,1807959472,{0x33910DA7,0x3FEAEABD}},
        {1,{0x245EBA72,0x3FEE5993},2,-6,{0xC37EBE0A,0x3FEC1083},1,852522139,{0xBD118540,0x3FD7626E}},
        {42,{0xDDC6F04E,0x3FCC40E0},1,11,{0x6D313FC7,0x3FE86F00},1,101190874,{0xD2577486,0x3FE93621}},
        {-1,{0xD2C28D74,0x3F6E701C},3,3,{0xBCBE1195,0x3FD3D8EE},1,190313876,{0xC8BF77DD,0x3FEECA49}},
        {-2147483648,{0x62297352,0x3F65D020},2,6,{0xDD7C40FA,0x3FE30CB9},1,-862280378,{0x16559D4D,0x3FE53C4F}},
        {2147483647,{0x4EA0639E,0x3FE5C5CC},10,8,{0xE6258CFB,0x3F87BE00},1,-1786651922,{0x44FC206F,0x3FE3C15C}}
    }
    local data=buffer.create(8)
    local function expectReal(bits)
        local n=math.random()
        buffer.writef64(data,0,n)
        assert(buffer.readu32(data,0)==bits[1] and buffer.readu32(data,4)==bits[2],"seeded PCG float vector "..tostring(n))
    end
    for _,v in ipairs(cases) do
        math.randomseed(v[1])
        expectReal(v[2])
        assert(math.random(10)==v[3] and math.random(-7,12)==v[4],"seeded PCG integer vector")
        expectReal(v[5])
        assert(math.random(1)==v[6],"singleton draw")
        assert(math.random(-2147483648,2147483646)==v[7],"large signed interval")
        expectReal(v[8])
    end
    assert(select("#",math.randomseed(42,1))==0,"seed has no return values")
    expectReal(cases[3][2])
    local co=coroutine.create(function() return math.random(10) end)
    local ok,n=coroutine.resume(co)
    assert(ok and n==1 and math.random(-7,12)==11,"coroutine shares runtime stream")
    math.randomseed("42.9")
    expectReal(cases[3][2])
    assert(math.random("10.8")==1 and math.random("-7.9","12.9")==11,"numeric coercion truncates")
    math.randomseed(-1.9)
    expectReal(cases[4][2])
    math.randomseed(0)
    assert(not pcall(math.random,0) and not pcall(math.random,3,2) and not pcall(math.random,-2147483648,2147483647))
    assert(not pcall(math.random,1,2,3) and not pcall(math.random,nil) and not pcall(math.random,1,nil) and not pcall(math.random,{}))
    assert(not pcall(math.random,2147483648) and not pcall(math.random,0/0) and not pcall(math.random,math.huge))
    assert(not pcall(math.randomseed) and not pcall(math.randomseed,math.huge) and not pcall(math.randomseed,2147483648))
    expectReal(cases[1][2])
    print("LUAU_MATH_RANDOM_FIRST_OK")
    """};
var continuation=new GameScript {Name="RandomContinue",Source="""
    local data=buffer.create(8)
    buffer.writef64(data,0,math.random())
    assert(buffer.readu32(data,0)==0x786E3769 and buffer.readu32(data,4)==0x3F91A502,"same runtime continued stream")
    print("LUAU_MATH_RANDOM_CONTINUE_OK")
    """};
scene.Scripts.Add(lua);
scene.Scripts.Add(continuation);
var otherScene=new GameProject();
var other=new GameScript {Name="RandomOther",Source="""
    math.randomseed(42)
    local data=buffer.create(8)
    buffer.writef64(data,0,math.random())
    assert(buffer.readu32(data,0)==0xDDC6F04E and buffer.readu32(data,4)==0x3FCC40E0)
    print("LUAU_MATH_RANDOM_OTHER_OK")
    """};
otherScene.Scripts.Add(other);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output:logs.Add);
runtime.Run(lua.Id);
new LuaXRuntime(otherScene, output:logs.Add).Run(other.Id);
runtime.Run(continuation.Id);
if (!logs.Contains("LUAU_MATH_RANDOM_FIRST_OK") || !logs.Contains("LUAU_MATH_RANDOM_OTHER_OK") || !logs.Contains("LUAU_MATH_RANDOM_CONTINUE_OK"))
    throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_MATH_RANDOM_OK");
