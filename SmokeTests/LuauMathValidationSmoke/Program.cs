using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local clampBad=pcall(math.clamp,0,2,1)
    local atanBad=pcall(math.atan2,1)
    local roundBad=pcall(math.round)
    local signBad=pcall(math.sign)
    assert(not clampBad and not atanBad and not roundBad and not signBad,"missing/reversed arguments: "..tostring(clampBad)..","..tostring(atanBad)..","..tostring(roundBad)..","..tostring(signBad))
    assert(math.clamp(5,1,3)==3 and math.clamp(-2,1,3)==1 and math.clamp(2,1,3)==2 and math.clamp(8,4,4)==4)
    assert(math.clamp("0x10","0x1.8p2","10")==10 and math.clamp("1e2","0"," 120 ")==100)
    assert(math.clamp(math.huge,-math.huge,math.huge)==math.huge)
    assert(math.isnan(math.clamp(0/0,0,1)))
    assert(not pcall(math.clamp,0,math.nan,1) and not pcall(math.clamp,0,1,math.nan))
    assert(not pcall(math.clamp,{},0,1) and not pcall(math.clamp,0,nil,1) and not pcall(math.clamp,0,1,false))
    assert(math.abs(math.atan2("1","-1")-3*math.pi/4)<1e-12)
    assert(math.abs(math.atan2("0x1.8p2", "6")-math.pi/4)<1e-12)
    assert(math.abs(math.atan2(math.huge,math.huge)-math.pi/4)<1e-12)
    assert(math.abs(math.atan2(-math.huge,-math.huge)+3*math.pi/4)<1e-12)
    assert(math.isnan(math.atan2(0/0,1)))
    assert(not pcall(math.atan2,{},1) and not pcall(math.atan2,0,false) and not pcall(math.atan2,0,nil))
    assert(math.round(" -1.5 ")==-2 and math.round("0x1.8p0")==2)
    assert(math.round(0.49999999999999994)==0 and math.round(-0.49999999999999994)==0)
    assert(math.round(3.5)==4 and math.round(-3.5)==-4 and math.round(3.49)==3 and math.round(-3.49)==-3)
    assert(math.round(math.huge)==math.huge and math.round(-math.huge)==-math.huge and math.isnan(math.round(0/0)))
    assert(not pcall(math.round,{}) and not pcall(math.round,true) and not pcall(math.round,nil))
    assert(math.sign("-0x10")==-1 and math.sign("1e-8")==1 and math.sign("0")==0)
    assert(math.sign(math.huge)==1 and math.sign(-math.huge)==-1 and math.sign(0/0)==0)
    assert(not pcall(math.sign,{}) and not pcall(math.sign,"1,000") and not pcall(math.sign,false))
    assert(math.sign("inf")==1 and math.sign("-Infinity")==-1 and math.sign("NaN")==0)
    assert(math.round("+Inf")==math.huge and math.isnan(math.clamp("nan",0,1)) and not pcall(math.clamp,0,"nan",1))
    assert(math.isinf(" -INF ") and math.isnan("+NAN") and not math.isfinite("Infinity"))
    assert(not pcall(math.sign,"0b10") and not pcall(math.round,"1_000") and not pcall(math.clamp,"2junk",0,5))
    local raw=buffer.create(8)
    buffer.writeu32(raw,4,2147483648)
    local negzero=buffer.readf64(raw,0)
    assert(1/negzero==-math.huge,"negative-zero source")
    assert(1/math.round(-0.4)==-math.huge and 1/math.round(negzero)==-math.huge and 1/math.round(0)==math.huge)
    assert(1/math.clamp(negzero,0,1)==-math.huge and 1/math.sign(negzero)==math.huge)
    assert(1/math.atan2(negzero,1)==-math.huge and math.atan2(negzero,negzero)==-math.pi and math.atan2(0,negzero)==math.pi)
    print("LUAU_MATH_VALIDATION_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output:logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_MATH_VALIDATION_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_MATH_VALIDATION_OK");
