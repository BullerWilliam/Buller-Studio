using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(math.lerp)=="function" and type(math.map)=="function" and type(math.isfinite)=="function" and type(math.isinf)=="function" and type(math.isnan)=="function" and type(string.split)=="function","missing math/string functions")
    assert(math.lerp(17,9,0)==17 and math.lerp(17,9,1)==9 and math.lerp(17,9,.25)==15,"check line 7")
    assert(math.lerp(-4,5,2)==14 and math.lerp(-4,5,-1)==-13,"check line 8")
    assert(math.lerp(1e20,3,1)==3 and math.lerp("2",6,.5)==4,"check line 9")
    assert(math.map(15,10,20,50,100)==75 and math.map(25,10,20,50,100)==125,"check line 10")
    assert(math.map(15,20,10,100,50)==75 and math.map(15,10,20,100,50)==75,"check line 11")
    assert(math.isnan(0/0) and math.isnan(math.nan) and not math.isnan(math.huge),"check line 12")
    assert(math.isinf(math.huge) and math.isinf(-math.huge) and not math.isinf(math.nan) and not math.isinf(0),"check line 13")
    assert(math.isfinite(0) and math.isfinite(-1e200) and math.isfinite("5") and not math.isfinite(math.huge) and not math.isfinite(math.nan),"check line 14")
    assert(math.isinf(math.map(8,3,3,0,1)) and math.isnan(math.map(3,3,3,0,1)),"check line 15")
    assert(math.abs(math.e-math.exp(1))<1e-14 and math.abs(math.sqrt2*math.sqrt2-2)<1e-14,"check line 16")
    assert(math.abs(math.phi*math.phi-math.phi-1)<1e-14 and math.tau==2*math.pi,"check line 17")
    assert(not pcall(math.lerp,0,1) and not pcall(math.map,0,1,2,"bad",4),"check line 18")
    assert(not pcall(math.isnan,nil) and not pcall(math.isfinite,{}) and not pcall(math.isinf,true),"check line 19")
    local function parts(value,expected)
        assert(#value==#expected,"part count "..#value.." expected "..#expected)
        for i=1,#expected do assert(value[i]==expected[i],"part mismatch") end
    end
    parts(string.split("red,green,blue"),{"red","green","blue"})
    parts(("red|blue||"):split("|"),{"red","blue","",""})
    parts(string.split("<<A<<<<B<<","<<"),{"","A","","B",""})
    parts(string.split("A.B..C","."),{"A","B","","C"})
    parts(string.split("",","),{""})
    parts(string.split("",""),{})
    parts(string.split("x","not found"),{"x"})
    parts(string.split("racecar","racecar"),{"",""})
    parts(string.split("wxyz",""),{"w","x","y","z"})
    parts(string.split("1,2",nil),{"1","2"})
    local nul=string.char(0)
    parts(string.split("x"..nul.."y"..nul..nul,nul),{"x","y","",""})
    local text="å😀ø"
    assert(table.concat(string.split(text,""))==text,"check line 37")
    parts(string.split("å☃ø","☃"),{"å","ø"})
    assert(not pcall(string.split,{}) and not pcall(string.split,"x",false),"check line 39")
    print("LUAU_MATH_STRING_LIBRARY_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_MATH_STRING_LIBRARY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_MATH_STRING_LIBRARY_OK");
