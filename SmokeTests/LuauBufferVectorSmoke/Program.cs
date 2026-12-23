using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(buffer.readvectorf32x2)=="function" and type(buffer.writevectorf32x2)=="function" and type(buffer.readvectorf32x3)=="function" and type(buffer.writevectorf32x3)=="function","vector buffer functions absent")
    local b=buffer.create(32)
    buffer.fill(b,0,0xCC)
    local v=vector.create(1.25,-2.5,99)
    assert(select("#",buffer.writevectorf32x2(b,1,v))==0,"write has no result")
    assert(buffer.readu32(b,1)==0x3FA00000 and buffer.readu32(b,5)==0xC0200000,"unaligned little endian x2")
    assert(buffer.readu8(b,0)==0xCC and buffer.readu8(b,9)==0xCC,"x2 neighboring bytes")
    local x=buffer.readvectorf32x2(b,1)
    assert(type(x)=="vector" and typeof(x)=="vector" and x==vector.create(1.25,-2.5,0),"typed x2 with zero z")
    assert(math.abs(vector.dot(x,vector.one)+1.25)<1e-6)
    assert(v.Z==99,"original vector unchanged")
    local y=vector.create(-.75,3.5,10)
    assert(select("#",buffer.writevectorf32x3(b,13,y))==0,"write has no result")
    assert(buffer.readu32(b,13)==0xBF400000 and buffer.readu32(b,17)==0x40600000 and buffer.readu32(b,21)==0x41200000,"unaligned little endian x3")
    assert(buffer.readu8(b,12)==0xCC and buffer.readu8(b,25)==0xCC)
    local z=buffer.readvectorf32x3(b,13)
    assert(type(z)=="vector" and typeof(z)=="vector" and z==y)
    assert(z*2==vector.create(-1.5,7,20),"ordinary vector arithmetic")
    buffer.writef32(b,13,1.5)
    assert(z==y,"read vector is a value snapshot")
    buffer.writeu32(b,0,2147483648)
    buffer.writeu32(b,4,0x7F800000)
    buffer.writeu32(b,8,0x7FC00001)
    local special=buffer.readvectorf32x3(b,0)
    assert(1/special.X==-math.huge and special.Y==math.huge and special.Z~=special.Z,"negative zero, infinity, NaN")
    buffer.writevectorf32x3(b,20,special)
    assert(buffer.readu32(b,20)==2147483648 and buffer.readu32(b,24)==0x7F800000 and buffer.readf32(b,28)~=buffer.readf32(b,28),"special roundtrip")
    local before=buffer.tostring(b)
    assert(not pcall(buffer.readvectorf32x2,b,25) and not pcall(buffer.readvectorf32x3,b,21))
    assert(not pcall(buffer.readvectorf32x2,b,-1) and not pcall(buffer.readvectorf32x3,b,0.5))
    assert(not pcall(buffer.readvectorf32x2,{},0) and not pcall(buffer.readvectorf32x2,b))
    assert(not pcall(buffer.writevectorf32x2,b,25,x) and not pcall(buffer.writevectorf32x3,b,21,y))
    assert(not pcall(buffer.writevectorf32x2,b,0,Vector3.new()) and not pcall(buffer.writevectorf32x3,b,0,{x=1,y=2,z=3}),"strict vector type")
    assert(not pcall(buffer.writevectorf32x2,b,0,nil) and not pcall(buffer.writevectorf32x3,b,0))
    assert(buffer.tostring(b)==before,"failed writes atomic")
    assert(not pcall(function() z.X=10 end) and not pcall(function() rawset(z,"x",10) end),"typed values immutable")
    print("LUAU_BUFFER_VECTOR_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output:logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_BUFFER_VECTOR_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_BUFFER_VECTOR_OK");
