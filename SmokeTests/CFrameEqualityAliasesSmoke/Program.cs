using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local a = CFrame.new(5,-2,7)*CFrame.Angles(.7,-.4,1.3)
    local b = CFrame.new(a:GetComponents())
    assert(a==b and not (a~=b),'exact CFrame component equality')
    assert(CFrame.identity==CFrame.new() and CFrame.new(4,5,6)*CFrame.new(4,5,6):Inverse()==CFrame.identity)
    assert(a~=a+Vector3.new(.001,0,0) and a~=a*CFrame.Angles(0,.01,0))
    assert(a~={} and a~=Vector3.zero and a~=nil)
    assert(type(a.FuzzyEq)=='function' and a:FuzzyEq(b))
    assert(a:FuzzyEq(a+Vector3.new(.000001,0,0)))
    assert(not a:FuzzyEq(a+Vector3.new(.01,0,0)) and a:FuzzyEq(a+Vector3.new(.01,0,0),.02))
    assert(a:FuzzyEq(a*CFrame.Angles(0,.000001,0)))
    assert(not a:FuzzyEq(a*CFrame.Angles(0,.02,0)) and a:FuzzyEq(a*CFrame.Angles(0,.02,0),.05))
    assert(not a:FuzzyEq({}) and not a:FuzzyEq(Vector3.zero))
    assert(not pcall(a.FuzzyEq,a,b,0) and not pcall(a.FuzzyEq,a,b,math.huge) and not pcall(a.FuzzyEq,a,b,'bad'))
    assert(a:inverse()==a:Inverse() and a:lerp(b,.5)==a:Lerp(b,.5))
    local v=Vector3.new(2,-3,4)
    assert(a:pointToObjectSpace(v)==a:PointToObjectSpace(v) and a:pointToWorldSpace(v)==a:PointToWorldSpace(v))
    assert(a:vectorToObjectSpace(v)==a:VectorToObjectSpace(v) and a:vectorToWorldSpace(v)==a:VectorToWorldSpace(v))
    assert(a:toObjectSpace(b)==a:ToObjectSpace(b) and a:toWorldSpace(b)==a:ToWorldSpace(b))
    local axis,angle=a:toAxisAngle(); local axis2,angle2=a:ToAxisAngle()
    assert(axis==axis2 and angle==angle2)
    for _,pair in ipairs({{'toEulerAngles','ToEulerAngles'},{'toEulerAnglesXYZ','ToEulerAnglesXYZ'},{'toEulerAnglesYXZ','ToEulerAnglesYXZ'},{'toOrientation','ToOrientation'}}) do
        local x,y,z=a[pair[1]](a); local q,r,s=a[pair[2]](a); assert(x==q and y==r and z==s)
    end
    local holder=Instance.new('CFrameValue',workspace); holder.Value=a
    assert(holder.Value==a and holder.Value:FuzzyEq(a))
    print('CFRAME_EQUALITY_ALIASES_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("CFRAME_EQUALITY_ALIASES_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("CFRAME_EQUALITY_ALIASES_OK");
