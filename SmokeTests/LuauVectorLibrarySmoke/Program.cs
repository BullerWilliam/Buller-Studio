using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    assert(type(vector)=="table" and type(vector.create)=="function","vector library absent")
    local a=vector.create(3,4)
    local b=vector.create(0,0,2)
    assert(typeof(a)=="vector" and type(a)=="vector" and type(Vector3.new())=="table" and typeof(Vector3.new())=="Vector3","distinct local vector")
    assert(a.X==3 and a.Y==4 and a.Z==0 and a.x==3 and a.y==4 and a.z==0)
    assert(vector.zero==vector.create(0,0,0) and vector.one==vector.create(1,1,1))
    assert(a==vector.create(3,4,0) and a~=b and a~=Vector3.new(3,4,0))
    local ok1=pcall(function() a.x=99 end)
    local ok2=pcall(function() rawset(a,"X",99) end)
    assert(not ok1 and not ok2,"immutable components "..tostring(ok1).." "..tostring(ok2).." "..tostring(a.X).." "..tostring(a.x))
    assert(not pcall(function() setmetatable(a,{}) end),"protected metatable")
    assert(not pcall(function() return a.w end),"3-wide vector")
    assert(type(12)=="number" and type({})=="table" and type(nil)=="nil" and type(print)=="function")
    local tab={}
    assert(rawset(tab,"X",4)==tab and tab.X==4,"normal rawset unchanged")
    assert(Vector3.new(3,4,0)~=a and Vector3.new()~=vector.zero and vector.zero~=Vector3.new(),"cross-type equality")
    assert(not pcall(function() vector.zero=vector.one end),"library read-only")
    assert(a+b==vector.create(3,4,2) and a-b==vector.create(3,4,-2))
    assert(a*2==vector.create(6,8,0) and 2*a==a*2)
    assert(a*vector.create(2,3,4)==vector.create(6,12,0))
    assert(a/2==vector.create(1.5,2,0) and vector.create(6,8,10)/vector.create(2,4,5)==vector.create(3,2,2))
    assert(-a==vector.create(-3,-4,0))
    assert(vector.magnitude(a)==5 and math.abs(vector.magnitude(vector.normalize(a))-1)<1e-6)
    assert(math.abs(vector.normalize(a).x-.6)<1e-6)
    local nan=vector.normalize(vector.zero)
    assert(nan.x~=nan.x and nan.y~=nan.y and nan.z~=nan.z)
    assert(vector.dot(a,b)==0 and vector.dot(a,a)==25)
    assert(vector.cross(vector.create(1,0,0),vector.create(0,1,0))==vector.create(0,0,1))
    local ex,ey,ez=vector.create(1,0,0),vector.create(0,1,0),vector.create(0,0,1)
    assert(math.abs(vector.angle(ex,ey)-math.pi/2)<1e-6)
    assert(math.abs(vector.angle(ex,ey,-ez)+math.pi/2)<1e-6)
    assert(math.abs(vector.angle(ex,-ex)-math.pi)<1e-6)
    local v=vector.create(-1.5,2.4,0)
    assert(vector.floor(v)==vector.create(-2,2,0))
    assert(vector.ceil(v)==vector.create(-1,3,0))
    assert(vector.abs(v)==vector.create(1.5,2.4,0))
    assert(vector.sign(v)==vector.create(-1,1,0))
    assert(vector.clamp(v,vector.create(0,0,0),vector.one)==vector.create(0,1,0))
    assert(vector.max(v,vector.zero,vector.one)==vector.create(1,2.4,1))
    assert(vector.min(v,vector.zero,vector.one)==vector.create(-1.5,0,0))
    assert(vector.lerp(vector.zero,vector.create(4,8,-12),.5)==vector.create(2,4,-6))
    assert(not pcall(vector.create,1,nil) and not pcall(vector.create,1,2,nil))
    assert(not pcall(vector.magnitude,{x=3,y=4,z=0}) and not pcall(vector.dot,a,Vector3.new()))
    assert(not pcall(vector.clamp,a,vector.one,vector.zero) and not pcall(vector.min))
    assert(not pcall(function() return a+2 end),"invalid arithmetic")
    print("LUAU_VECTOR_LIBRARY_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_VECTOR_LIBRARY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_VECTOR_LIBRARY_OK");
