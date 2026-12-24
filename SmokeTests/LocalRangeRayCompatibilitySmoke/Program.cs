using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local a=NumberRange.new(-2,4)
    assert(typeof(a)=='NumberRange' and a.Min==-2 and a.Max==4 and a==NumberRange.new(-2,4),'valid range')
    assert(NumberRange.new(3)==NumberRange.new(3,3),'single endpoint')
    assert(not pcall(NumberRange.new,4,-2),'reversed range rejected')
    assert(not pcall(NumberRange.new,1,'bad') and not pcall(NumberRange.new,1,nil) and not pcall(NumberRange.new,1,{}),'invalid explicit maximum')
    assert(not pcall(NumberRange.new) and not pcall(NumberRange.new,1,2,3),'documented constructor arity')
    assert(not pcall(NumberRange.new,1e39) and not pcall(NumberRange.new,1,1e39) and not pcall(NumberRange.new,0/0),'nonfinite float endpoints rejected')
    local large=NumberRange.new(-3e38,3e38)
    assert(math.isfinite(large.Min) and math.isfinite(large.Max),'valid finite float range preserved')
    local fraction=NumberRange.new(.1,.2)
    assert(fraction.Min==vector.create(.1,.2).x and fraction.Max==vector.create(.1,.2).y,'actual float storage')
    local p=Instance.new('Part',workspace)
    p:SetAttribute('range',a)
    assert(p:GetAttribute('range')==a,'range attribute unchanged')
    local ray=Ray.new(Vector3.new(1,2,3),Vector3.new(0,0,4))
    local legacy=ray.unit
    assert(typeof(legacy)=='Ray' and legacy.Origin==ray.Origin and legacy.Direction==Vector3.new(0,0,1),'documented legacy unit alias')
    assert(legacy.Direction==ray.Unit.Direction and legacy:ClosestPoint(Vector3.new(1,2,8))==Vector3.new(1,2,8),'legacy ray geometry')
    assert(ray.Direction==Vector3.new(0,0,4),'original ray preserved')
    local zero=Ray.new(Vector3.zero,Vector3.zero)
    assert(zero.unit.Origin==Vector3.zero and zero.unit.Direction==zero.Unit.Direction,'existing zero ray behavior preserved')
    print('LOCAL_RANGE_RAY_COMPATIBILITY_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LOCAL_RANGE_RAY_COMPATIBILITY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_RANGE_RAY_COMPATIBILITY_OK");
