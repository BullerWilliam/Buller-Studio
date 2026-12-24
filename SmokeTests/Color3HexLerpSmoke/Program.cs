using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    assert(Color3.fromRGB(255,0,0):ToHex()=='ff0000','documented lower hex')
    assert(Color3.fromRGB(236,0,140):ToHex()=='ec008c','documented magenta')
    assert(Color3.fromHex('#Fa0')==Color3.fromHex('FFAA00') and Color3.fromHex('fAa'):ToHex()=='ffaaaa','three or six digit hex')
    assert(Color3.fromHex('#000'):ToHex()=='000000' and Color3.fromHex('fff'):ToHex()=='ffffff','leading zero and shorthand')
    for _,bad in ipairs({'red','#','#1234','12345678','#FF0000FF','GGG',' FF00AA','##123','0x1234'}) do
        assert(not pcall(Color3.fromHex,bad),'invalid hex '..bad)
    end
    assert(not pcall(Color3.fromHex,123) and not pcall(Color3.fromHex,nil) and not pcall(Color3.fromHex),'invalid hex types')
    for i=0,255 do
        local c=Color3.fromRGB(i,255-i,i)
        assert(Color3.fromHex(c:ToHex())==c,'byte color roundtrip')
    end
    local a,b=Color3.new(.01,.9,.3),Color3.new(.05,.1,.7)
    assert(a:Lerp(b,0)==a and a:Lerp(b,1)==b and a:lerp(b,1)==b,'exact endpoints')
    local half=a:Lerp(b,.5)
    assert(typeof(half)=='Color3' and math.abs(half.R-.03)<1e-6 and math.abs(half.G-.5)<1e-6 and math.abs(half.B-.5)<1e-6,'actual interpolation')
    assert(a:Lerp({R=1,G=0,B=0},.5)==nil and a:Lerp(4,.5)==nil and a:Lerp(b,math.huge)==nil and a:Lerp(b,0/0)==nil,'invalid interpolation target or alpha')
    assert(a.R==Color3.new(.01,0,0).R and b.R==Color3.new(.05,0,0).R,'immutable endpoints')
    print('COLOR3_HEX_LERP_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("COLOR3_HEX_LERP_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("COLOR3_HEX_LERP_OK");
