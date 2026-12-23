using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(math.noise)=="function","math.noise absent; math.log10 "..type(math.log10))
    assert(type(math.log10)=="function" and math.log10(1000)==3 and math.log10("100")==2)
    assert(math.log10(0)==-math.huge and math.isnan(math.log10(-1)) and not pcall(math.log10,{}))
    assert(math.noise(.5)==0)
    assert(math.noise(.5,.5)==-.25)
    assert(math.noise(.5,.5,-.5)==.125)
    local sample=math.noise(455.7204209769105,340.80410508750134,121.80087666537628)
    assert(math.abs(sample-.5010709762573242)<0.0001,"upstream reference sample")
    assert(math.noise(1,2,3)==0 and math.noise(-9,-5,7)==0)
    assert(math.noise(.5,nil,nil)==math.noise(.5,0,0))
    assert(math.noise("0.5","0.5")==-.25)
    assert(math.noise(.25,.5,.75)==math.noise(256.25,-255.5,512.75),"periodic")
    assert(math.noise(.25,.5,.75)==math.noise(1000000000.25,1000000000.5,1000000000.75),"large periodic")
    assert(math.noise(.25,.5,.75)==math.noise(-999999999.75,-999999999.5,-999999999.25),"negative periodic")
    assert(math.isnan(math.noise(math.huge)) and math.isnan(math.noise(0/0)))
    assert(not pcall(math.noise) and not pcall(math.noise,{}) and not pcall(math.noise,1,false))
    print("LUAU_MATH_NOISE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output:logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_MATH_NOISE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_MATH_NOISE_OK");
