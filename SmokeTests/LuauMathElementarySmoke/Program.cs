using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local nzero=-1/math.huge
    local function nan(x) return x~=x end
    assert(math.fmod(7,4)==3 and math.fmod(-7,4)==-3 and math.fmod(7,-4)==3,'fmod sign')
    assert(1/math.fmod(-4,2)==-math.huge,'fmod negative zero')
    assert(math.fmod(3,math.huge)==3 and math.fmod(-3,-math.huge)==-3,'fmod infinite divisor')
    assert(nan(math.fmod(math.huge,2)) and nan(math.fmod(2,0)),'fmod domain')
    assert(math.atan(1,-1)==math.atan(1),'atan unary')
    assert(math.tanh(1000)==1 and math.tanh(-1000)==-1,'tanh large')
    assert(1/math.sinh(nzero)==-math.huge and 1/math.tanh(nzero)==-math.huge,'hyperbolic zero')
    assert(math.cosh(0)==1 and math.sinh(math.huge)==math.huge and math.tanh(-math.huge)==-1,'hyperbolic special')
    assert(1/math.sqrt(nzero)==-math.huge and nan(math.sqrt(-1)),'sqrt domain')
    assert(math.rad(1e308)>0 and math.rad(1e308)<math.huge,'rad overflow')
    assert(math.deg(1e306)>1e306 and math.deg(1e306)<math.huge,'deg finite')
    assert(math.deg(math.pi)==180 and math.rad(180)==math.pi,'angle conversion')
    assert(math.exp(-math.huge)==0 and math.exp(math.huge)==math.huge,'exp domain')
    assert(math.fmod('7','4')==3 and math.sqrt('4')==2,'numeric strings')
    for _,f in ipairs({math.fmod,math.atan,math.tanh,math.cosh,math.sinh,math.sqrt,math.rad,math.deg,math.exp}) do
        assert(not pcall(f, true, 1) and not pcall(f), 'validation')
    end
    print('LUAU_MATH_ELEMENTARY_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_MATH_ELEMENTARY_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_MATH_ELEMENTARY_OK");
