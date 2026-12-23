using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local function near(actual, expected)
        assert(math.abs(actual - expected) < 0.00001)
    end
    local v = Vector3.new(3,4,0)
    local u = v.Unit
    assert(typeof(u) == "Vector3")
    near(u.Magnitude,1)
    near(u.Unit.X,0.6)
    near(u:Dot(Vector3.new(1,0,0)),0.6)
    near((u * 10).Y,8)
    near(Vector3.new(3e30,4e30,0).Unit.Y,0.8)
    near(Vector3.new(3e-30,4e-30,0).Unit.Y,0.8)
    assert(v:Min(Vector3.new(0,5,1), Vector3.new(2,-1,-2)) == Vector3.new(0,-1,-2))
    assert(v:Max(Vector3.new(0,5,1), Vector3.new(2,-1,-2)) == Vector3.new(3,5,1))
    assert(v:Min() == v and v:Min(Vector2.new(1,2)) == nil and v:Max(v,{X=1,Y=2,Z=3}) == nil)
    local x,y,z = Vector3.new(1,0,0), Vector3.new(0,1,0), Vector3.new(0,0,1)
    near(x:Angle(y), math.pi/2)
    near(x:Angle(y,z), math.pi/2)
    near(x:Angle(y,-z), -math.pi/2)
    assert(x:Angle(y, true) == nil)
    local w = Vector2.new(3,4)
    near(w.Unit.Magnitude,1)
    near(w.Unit:Dot(Vector2.new(1,0)),0.6)
    near(w.Unit.Unit.Y,0.8)
    near(w.Perpendicular.Unit.X,-0.8)
    assert(w:Min(Vector2.new(1,2),Vector2.new(-1,5)) == Vector2.new(-1,2))
    assert(w:Max(Vector2.new(1,2),Vector2.new(-1,5)) == Vector2.new(3,5))
    assert(w:Max() == w and w:Min(Vector3.new(1,2,3)) == nil)
    near(Vector2.new(1,0):Angle(Vector2.new(0,-1)),math.pi/2)
    near(Vector2.new(1,0):Angle(Vector2.new(0,-1),true),-math.pi/2)
    print("VECTOR_DERIVED_OK")
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["VECTOR_DERIVED_OK", $"{lua.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
