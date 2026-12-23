using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(Vector2int16)=="table" and type(Vector3int16)=="table" and type(Region3int16)=="table","integer vector datatypes absent")
    local a=Vector2int16.new(3.9,-4.1)
    assert(typeof(a)=="Vector2int16" and a.X==3 and a.Y==-5 and a.x==3 and a.y==-5 and tostring(a)=="3, -5")
    assert(Vector2int16.new()==Vector2int16.new(0,0) and Vector2int16.new(5)==Vector2int16.new(5,0))
    assert(Vector2int16.new(nil,8)==Vector2int16.new(0,8))
    local extreme=Vector3int16.new(32768.9,-32768.1,65536.5)
    assert(typeof(extreme)=="Vector3int16" and extreme.X==-32768 and extreme.Y==32767 and extreme.Z==0)
    assert(extreme.x==-32768 and extreme.y==32767 and extreme.z==0)
    assert(Vector3int16.new(65535,65536,-65537)==Vector3int16.new(-1,0,-1),"int16 wrapping")
    assert(Vector3int16.new()==Vector3int16.new(0,0,0) and Vector3int16.new(5)==Vector3int16.new(5,0,0))
    assert(Vector2int16.new(1,2)~=Vector3int16.new(1,2,0) and a~=Vector2.new(3,-5),"distinct types")
    assert(not pcall(function() a.X=99 end) and getmetatable(a)==false and rawget(a,"X")==nil,"ordinary immutable typed value")
    assert(Vector2int16.new(32767,-32768)+Vector2int16.new(1,-1)==Vector2int16.new(-32768,32767))
    assert(Vector2int16.new(-32768,32767)-Vector2int16.new(1,-1)==Vector2int16.new(32767,-32768))
    assert(Vector2int16.new(300,200)*Vector2int16.new(300,200)==Vector2int16.new(24464,-25536),"product wraps")
    assert(Vector2int16.new(7,-7)/Vector2int16.new(2,2)==Vector2int16.new(3,-4),"component division floors")
    assert(Vector2int16.new(7,-7)/2==Vector2int16.new(3,-3),"scalar division truncates")
    assert(Vector3int16.new(7,-7,7)/Vector3int16.new(-2,2,2)==Vector3int16.new(-4,-4,3))
    assert(Vector3int16.new(7,-7,7)/-2==Vector3int16.new(-3,3,-3))
    assert(Vector3int16.new(-32768,0,1)/Vector3int16.new(-1,1,1)==Vector3int16.new(-32768,0,1),"divide wrap")
    local b=Vector3int16.new(2,-4,6)
    assert(b*2==Vector3int16.new(4,-8,12) and 2*b==b*2)
    assert(b*.5==Vector3int16.new(1,-2,3) and .5*b==b*.5)
    assert(not pcall(function() return Vector3int16.new(3,5,7)*.5 end),"unverified fractional product rejected")
    assert(not pcall(function() return b/0 end) and not pcall(function() return b/Vector3int16.new(1,0,1) end))
    assert(not pcall(function() return b+2 end) and not pcall(function() return 2/b end))
    assert(not pcall(function() return b*Vector2int16.new(1,2) end) and not pcall(function() return b+Vector3.new() end))
    assert(not pcall(Vector2int16.new,math.huge,1) and not pcall(Vector3int16.new,0/0,1,2) and not pcall(Vector2int16.new,{}) and not pcall(Vector2int16.new,9007199254740992,1))
    assert(Vector2.new(a.X,a.Y)==Vector2.new(3,-5) and Vector3.new(b.X,b.Y,b.Z)==Vector3.new(2,-4,6),"explicit float component conversion")
    assert(Vector2.new(a)==Vector2.new() and Vector3.new(b)==Vector3.new(),"whole int16 conversion is not implicit")
    local region=Region3int16.new(Vector3int16.new(-3,0,-1),Vector3int16.new(4,4,3))
    assert(typeof(region)=="Region3int16" and typeof(region.Min)=="Vector3int16" and typeof(region.Max)=="Vector3int16")
    assert(region.Min==Vector3int16.new(-3,0,-1) and region.Max==Vector3int16.new(4,4,3))
    assert(region.Max-region.Min==Vector3int16.new(7,4,4))
    assert((region.Min+region.Max)/2==Vector3int16.new(0,2,1),"region integer center")
    local floatRegion=Region3.new(Vector3.new(region.Min.X,region.Min.Y,region.Min.Z),Vector3.new(region.Max.X,region.Max.Y,region.Max.Z))
    assert(floatRegion.Size==Vector3.new(7,4,4))
    assert(Region3int16.new().Min==Vector3int16.new() and Region3int16.new().Max==Vector3int16.new())
    local reversed=Region3int16.new(Vector3int16.new(10,9,8),Vector3int16.new(1,2,3))
    assert(reversed.Min==Vector3int16.new(10,9,8) and reversed.Max==Vector3int16.new(1,2,3),"bounds preserved")
    assert(not pcall(Region3int16.new,Vector3.new(),Vector3int16.new()) and not pcall(Region3int16.new,Vector2int16.new(),Vector3int16.new()))
    assert(not pcall(function() region.Min=Vector3int16.new() end) and region.Min==Vector3int16.new(-3,0,-1))
    print("ROBLOX_INTEGER_VECTOR_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output:logs.Add).Run(lua.Id);
if (!logs.Contains("ROBLOX_INTEGER_VECTOR_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("ROBLOX_INTEGER_VECTOR_OK");
