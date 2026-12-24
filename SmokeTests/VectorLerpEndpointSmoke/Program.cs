using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local a,b=Vector2.new(.01,.9),Vector2.new(.05,.1)
    assert(a:Lerp(b,0)==a and a:Lerp(b,1)==b and a:lerp(b,1)==b,'Vector2 exact endpoints')
    local c,d=Vector3.new(.01,.9,.3),Vector3.new(.05,.1,.7)
    assert(c:Lerp(d,0)==c and c:Lerp(d,1)==d and c:lerp(d,1)==d,'Vector3 exact endpoints')
    local p2,q2=Vector2.new(-3e38,3e38),Vector2.new(3e38,-3e38)
    assert(p2:Lerp(q2,.5)==Vector2.zero,'Vector2 finite extreme midpoint')
    assert(p2:Lerp(q2,0)==p2 and p2:Lerp(q2,1)==q2,'Vector2 extreme endpoints')
    local p3,q3=Vector3.new(-3e38,3e38,7),Vector3.new(3e38,-3e38,-5)
    assert(p3:Lerp(q3,.5)==Vector3.new(0,0,1),'Vector3 finite extreme midpoint')
    assert(p3:Lerp(q3,0)==p3 and p3:Lerp(q3,1)==q3,'Vector3 extreme endpoints')
    assert(Vector2.new(2,4):Lerp(Vector2.new(4,8),1.5)==Vector2.new(5,10),'Vector2 extrapolation')
    assert(Vector3.new(2,4,6):Lerp(Vector3.new(4,8,12),-.5)==Vector3.new(1,2,3),'Vector3 extrapolation')
    assert(p2:Lerp(q2,2)==nil and p3:Lerp(q3,2)==nil,'unrepresentable local results rejected')
    assert(a:Lerp(b,math.huge)==nil and c:Lerp(d,0/0)==nil and a:Lerp(b,1e100)==nil,'invalid alpha')
    assert(a:Lerp({X=1,Y=2},.5)==nil and c:Lerp(Vector2.one,.5)==nil,'typed goal validation')
    assert(a.X==Vector2.new(.01,0).X and d.Z==Vector3.new(0,0,.7).Z,'source immutable')
    print('VECTOR_LERP_ENDPOINT_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("VECTOR_LERP_ENDPOINT_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("VECTOR_LERP_ENDPOINT_OK");
