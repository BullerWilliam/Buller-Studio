using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local function near(actual, expected, tolerance)
        assert(math.abs(actual - expected) < (tolerance or 0.00002), tostring(actual)..' ~= '..tostring(expected))
    end
    local function nearFrame(actual, expected)
        assert(typeof(actual) == 'CFrame')
        local a = {actual:GetComponents()}; local b = {expected:GetComponents()}
        for i=1,12 do near(a[i], b[i]) end
    end
    local start = CFrame.new(2,4,6)
    local goal = CFrame.new(10,8,-2) * CFrame.Angles(0,math.rad(120),0)
    assert(type(start.Lerp) == 'function','CFrame.Lerp absent')
    nearFrame(start:Lerp(goal,0), start)
    nearFrame(start:Lerp(goal,1), goal)
    nearFrame(start:Lerp(goal,.25), CFrame.new(4,5,4) * CFrame.Angles(0,math.rad(30),0))
    nearFrame(start:Lerp(goal,.5), CFrame.new(6,6,2) * CFrame.Angles(0,math.rad(60),0))
    nearFrame(start:Lerp(goal,.75), CFrame.new(8,7,0) * CFrame.Angles(0,math.rad(90),0))
    nearFrame(start:Lerp(goal,1.5), CFrame.new(14,10,-6) * CFrame.Angles(0,math.pi,0))
    local a = CFrame.Angles(0,math.rad(170),0)
    local b = CFrame.Angles(0,math.rad(-170),0)
    nearFrame(a:Lerp(b,.5), CFrame.Angles(0,math.pi,0))
    local base = CFrame.Angles(.4,-.8,1.2)
    local axis = Vector3.new(2,-3,4).Unit
    local rotated = base * CFrame.fromAxisAngle(axis,1.1)
    for i=0,4 do
        local alpha=i/4; local current=base:Lerp(rotated,alpha)
        nearFrame(current,base * CFrame.fromAxisAngle(axis,1.1*alpha))
        near(base:AngleBetween(current),1.1*alpha)
        near(current.RightVector.Magnitude,1)
        near(current.RightVector:Dot(current.UpVector),0)
    end
    nearFrame(base:Lerp(base,.37),base)
    near(CFrame.new(-3e38,0,0):Lerp(CFrame.new(3e38,0,0),.5).X,0)
    assert(start:Lerp(goal,math.huge)==nil and start:Lerp(goal,0/0)==nil)
    assert(start:Lerp({},.5)==nil and start:Lerp(goal,'bad')==nil and start:Lerp(goal,.5,1)==nil)
    local invalid=CFrame.new(0,0,0,2,0,0,0,1,0,0,0,1)
    assert(start:Lerp(invalid,.5)==nil, 'non-rigid frame')
    print('CFRAME_LERP_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("CFRAME_LERP_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("CFRAME_LERP_OK");
