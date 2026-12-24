using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local function near(actual, expected)
        assert(math.abs(actual - expected) < .00002, tostring(actual)..' ~= '..tostring(expected))
    end
    local function compare(a,b)
        assert(typeof(a) == 'CFrame')
        local x={a:GetComponents()}; local y={b:GetComponents()}
        for i=1,12 do near(x[i],y[i]) end
    end
    local scaled = CFrame.new(5,-2,7, 2,.2,0, 0,3,.1, 0,0,4)
    assert(type(scaled.Orthonormalize)=='function','CFrame.Orthonormalize absent')
    local normal=scaled:Orthonormalize()
    compare(normal,CFrame.new(5,-2,7))
    assert(scaled.RightVector.Magnitude==2,'source preserved')
    local tiny=CFrame.new(0,0,0,1.000001,0,0,0,1,0,0,0,1)
    assert(tiny.RightVector.X>1 and tiny:Orthonormalize().RightVector.X==1,'small drift correction')
    local rigid=CFrame.new(4,-5,6)*CFrame.Angles(.7,-.4,1.3)
    compare(rigid:Orthonormalize(),rigid)
    local x=rigid.RightVector; local y=rigid.UpVector; local z=rigid.ZVector
    local gx=x*1.1; local gy=y*.9+x*.04; local gz=z*1.04+y*.05
    local drift=CFrame.new(4,-5,6,gx.X,gy.X,gz.X,gx.Y,gy.Y,gz.Y,gx.Z,gy.Z,gz.Z)
    local corrected=drift:Orthonormalize()
    compare(corrected,rigid)
    near(corrected.RightVector.Magnitude,1); near(corrected.UpVector.Magnitude,1); near(corrected.ZVector.Magnitude,1)
    near(corrected.RightVector:Dot(corrected.UpVector),0)
    near(corrected.RightVector:Cross(corrected.UpVector):Dot(corrected.ZVector),1)
    compare(corrected:Orthonormalize(),corrected)
    compare(corrected*corrected:Inverse(),CFrame.identity)
    local huge=CFrame.new(1,2,3,1e30,0,0,0,1e-30,0,0,0,2)
    compare(huge:Orthonormalize(),CFrame.new(1,2,3))
    local singular=CFrame.new(0,0,0,1,1,0,0,0,0,0,0,1)
    local reflected=CFrame.new(0,0,0,1,0,0,0,1,0,0,0,-1)
    local flat=CFrame.new(0,0,0,1,0,1,0,1,1,0,0,0)
    assert(singular:Orthonormalize()==nil and reflected:Orthonormalize()==nil and flat:Orthonormalize()==nil)
    assert(scaled:Orthonormalize(1)==nil and scaled.Orthonormalize({})==nil)
    print('CFRAME_ORTHONORMALIZE_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("CFRAME_ORTHONORMALIZE_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("CFRAME_ORTHONORMALIZE_OK");
