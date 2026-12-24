using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local a,b,c=Vector3.new(2,-3,4),Vector3.new(-5,6,0),Vector3.new(1,2,-7)
    assert(type(Vector3.max)=='function','legacy max absent')
    assert(Vector3.max(a,b,c)==Vector3.new(2,6,4) and Vector3.min(a,b,c)==Vector3.new(-5,-3,-7))
    assert(Vector3.max(a)==a and Vector3.max()==nil and Vector3.min(a,Vector2.zero)==nil)
    assert(a.x==a.X and a.y==a.Y and a.z==a.Z and a.magnitude==a.Magnitude and a.unit==a.Unit)
    assert(a:lerp(b,.5)==a:Lerp(b,.5))
    local p,q,r=Vector2.new(-3,4),Vector2.new(5,-2),Vector2.new(1,6)
    assert(Vector2.max(p,q,r)==Vector2.new(5,6) and Vector2.min(p,q,r)==Vector2.new(-3,-2))
    assert(Vector2.min(p)==p and Vector2.min()==nil and Vector2.max(p,a)==nil)
    assert(p.x==p.X and p.y==p.Y and p.magnitude==p.Magnitude and p.unit==p.Unit and p:lerp(q,.5)==p:Lerp(q,.5))
    local large=Vector3.new(1000000,-1000000,0)
    local close=Vector3.new(1000001,-999999,0.000001)
    assert(large:FuzzyEq(close) and close:FuzzyEq(large),'relative magnitude tolerance')
    assert(large:isClose(close)==large:FuzzyEq(close))
    assert(not large:FuzzyEq(Vector3.new(1000100,-1000000,0)))
    assert(not large:FuzzyEq(Vector3.new(1000000,-1000000,.01)))
    assert(large:FuzzyEq(close,1e-5) and not large:FuzzyEq(close,1e-7))
    assert(Vector3.zero:FuzzyEq(Vector3.new(0.000001,0,0)) and not Vector3.zero:FuzzyEq(Vector3.new(.0001,0,0)))
    assert(not Vector3.zero:FuzzyEq({}) and not Vector3.zero:FuzzyEq(Vector2.zero))
    assert(Vector2.zero:FuzzyEq(Vector2.new(.000001,0)) and not Vector2.zero:FuzzyEq(Vector2.new(.0001,0)))
    assert(not Vector2.new(1000000,0):FuzzyEq(Vector2.new(1000001,0)))
    assert(not pcall(a.FuzzyEq,a,b,0) and not pcall(a.FuzzyEq,a,b,'bad') and not pcall(a.FuzzyEq,a,b,math.huge))
    assert(not pcall(p.FuzzyEq,p,q,.2) and not pcall(p.FuzzyEq,p,q,-1))
    assert(a:Dot({})==nil and a:Cross(Vector2.zero)==nil and a:Lerp({},.5)==nil)
    assert(a:Lerp(b,1.5)==Vector3.new(-8.5,10.5,-2))
    print('VECTOR_LEGACY_FUZZY_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("VECTOR_LEGACY_FUZZY_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("VECTOR_LEGACY_FUZZY_OK");
