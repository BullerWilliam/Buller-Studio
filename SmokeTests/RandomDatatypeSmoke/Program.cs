using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(Random)=="table" and type(Random.new)=="function","Random datatype absent")
    local a,b=Random.new(12345),Random.new(12345)
    assert(typeof(a)=="Random" and a~=b,"typed independent objects")
    for i=1,64 do
        assert(a:NextInteger(-500,500)==b:NextInteger(-500,500),"seeded integer sequence")
        assert(a:NextNumber()==b:NextNumber(),"seeded real sequence")
        assert(a:NextNumber(-2,20)==b:NextNumber(-2,20),"seeded scaled sequence")
    end
    local clone=a:Clone()
    assert(typeof(clone)=="Random" and clone~=a)
    local x=a:NextNumber()
    local y=a:NextInteger(1,1000000000)
    local z=a:NextNumber(-99,100)
    assert(clone:NextNumber()==x and clone:NextInteger(1,1000000000)==y and clone:NextNumber(-99,100)==z,"clone copies then advances independently")
    local seed0,positiveFraction,negativeFraction,outOfRange,infinite=Random.new(0),Random.new(.99),Random.new(-.99),Random.new(9007199254740992),Random.new(math.huge)
    for i=1,5 do
        local n=seed0:NextNumber()
        assert(positiveFraction:NextNumber()==n and negativeFraction:NextNumber()==n and outOfRange:NextNumber()==n and infinite:NextNumber()==n,"seed normalization")
    end
    local left,right=Random.new(-9007199254740991),Random.new(-9007199254740991)
    local largeSeed=Random.new(9007199254740991)
    assert(left:NextNumber()==right:NextNumber() and math.isfinite(largeSeed:NextNumber()),"finite safe-range seeds")
    local r1,r2=Random.new(22),Random.new(22)
    for i=1,100 do
        local n=r1:NextInteger(5.9,-4.9)
        assert(n==r2:NextInteger(-4,5) and n>=-4 and n<=5 and math.floor(n)==n,"swapped/truncated endpoints")
    end
    local full=Random.new(17)
    local bounded=Random.new(6)
    for i=1,200 do
        local n=full:NextInteger(-9007199254740991,9007199254740991)
        assert(n>=-9007199254740991 and n<=9007199254740991 and math.floor(n)==n,"safe integer range")
        local f=bounded:NextNumber()
        assert(f>=0 and f<=1)
        local g=bounded:NextNumber(-100,8)
        assert(g>=-100 and g<=8)
        local h=bounded:NextNumber(-1e308,1e308)
        assert(math.isfinite(h) and h>=-1e308 and h<=1e308,"no interpolation overflow")
    end
    assert(full:NextInteger(9,9)==9 and full:NextNumber(2.5,2.5)==2.5)
    assert(not pcall(Random.new,true) and not pcall(Random.new,{}) and not pcall(Random.new,0/0) and not pcall(Random.new,1,2))
    local safe=Random.new(97)
    local unchanged=safe:Clone()
    assert(not pcall(safe.NextInteger,safe,1) and not pcall(safe.NextInteger,safe,math.huge,1) and not pcall(safe.NextInteger,safe,1,9007199254740992))
    assert(not pcall(safe.NextInteger,safe,true,5) and not pcall(safe.NextNumber,safe,1) and not pcall(safe.NextNumber,safe,4,1))
    assert(not pcall(safe.NextNumber,safe,0/0,1) and not pcall(safe.NextNumber,safe,0,math.huge))
    assert(not pcall(safe.NextInteger,{},1,2) and not pcall(safe.Clone,{}) and not pcall(safe.Clone,safe,1))
    assert(safe:NextNumber()==unchanged:NextNumber(),"invalid calls do not advance")
    local method=safe.NextInteger
    assert(method(safe,1,1)==1 and method(unchanged,1,1)==1)
    assert(not pcall(function() safe.State=2 end) and getmetatable(safe)==false and rawget(safe,"State")==nil,"hidden state")
    math.randomseed(765)
    local globalExpected=math.random()
    math.randomseed(765)
    local independent=Random.new(765)
    independent:NextNumber()
    independent:NextInteger(1,5)
    assert(math.random()==globalExpected,"not global math.random stream")
    local entropy=Random.new()
    local nilEntropy=Random.new(nil)
    local e=entropy:NextNumber()
    local f=nilEntropy:NextNumber()
    assert(e>=0 and e<=1 and f>=0 and f<=1)
    print("ROBLOX_RANDOM_DATATYPE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output:logs.Add).Run(lua.Id);
if (!logs.Contains("ROBLOX_RANDOM_DATATYPE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("ROBLOX_RANDOM_DATATYPE_OK");
