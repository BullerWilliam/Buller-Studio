using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript{Source="""
local e=game:GetService("EncodingService")
assert(type(e.CompressBuffer)=="function","Zstd API missing")
local z=Enum.CompressionAlgorithm.Zstd
local function roundtrip(input,level)
    local source=buffer.fromstring(input)
    local packed=e:CompressBuffer(source,z,level)
    assert(typeof(packed)=="buffer")
    assert(buffer.readu32(packed,0)==0xFD2FB528)
    assert(e:GetDecompressedBufferSize(packed,z)==#input)
    local decoded=e:DecompressBuffer(packed,z)
    assert(buffer.tostring(decoded)==input and buffer.tostring(source)==input)
    return packed,decoded
end
local empty=roundtrip("",1)
print("INTEROP_EMPTY:"..buffer.tostring(e:Base64Encode(empty)))
local raw=roundtrip(string.char(0,255,1,128,19),-7)
assert(buffer.len(raw)>5)
local repetitive=string.rep("A",1000)
local compressed,decoded=roundtrip(repetitive,22)
assert(buffer.len(compressed)<50)
buffer.writeu8(decoded,0,66)
assert(buffer.readu8(e:DecompressBuffer(compressed,z),0)==65)
local mixed="test\0"..string.rep("B",300).."end"
local packed=roundtrip(mixed,1)
assert(buffer.len(packed)<#mixed)
print("INTEROP:"..buffer.tostring(e:Base64Encode(packed)))
local known=buffer.fromstring(string.char(0x28,0xB5,0x2F,0xFD,0x20,3,0x19,0,0,97,98,99))
assert(e:GetDecompressedBufferSize(known,z)==3 and buffer.tostring(e:DecompressBuffer(known,z))=="abc")
local function rejected(input)
    assert(e:GetDecompressedBufferSize(input,z)==nil)
    assert(not pcall(function() e:DecompressBuffer(input,z) end))
end
rejected(buffer.fromstring("not zstd"))
rejected(buffer.fromstring(string.char(0x28,0xB5,0x2F,0xFD,0x60,0xE8,2,0x4D,0,0,0x10,0x41,0x41,1,0,0xE3,0x2B,0x80,5)))
local copy=buffer.fromstring(buffer.tostring(known))
buffer.writeu8(copy,5,4)
rejected(copy)
rejected(buffer.fromstring(buffer.tostring(known).."extra"))
rejected(buffer.fromstring(string.char(0x28,0xB5,0x2F,0xFD,0x20,3,0x1D,0,0,97,98,99)))
rejected(buffer.fromstring(string.char(0x28,0xB5,0x2F,0xFD,0xA0,1,0,16,0,1,0,0)))
local function bad(fn) assert(not pcall(fn)) end
bad(function() e:CompressBuffer(buffer.create(1),z,23) end)
bad(function() e:CompressBuffer(buffer.create(1),z,-8) end)
bad(function() e:CompressBuffer(buffer.create(1),z,.5) end)
bad(function() e:CompressBuffer("not buffer",z) end)
bad(function() e:CompressBuffer(buffer.create(1),"GZip") end)
bad(function() e:DecompressBuffer(known,"GZip") end)
local max=buffer.create(1048576)
local maxpacked=e:CompressBuffer(max,z)
assert(buffer.len(maxpacked)<100 and e:GetDecompressedBufferSize(maxpacked,z)==1048576)
assert(buffer.len(e:DecompressBuffer(maxpacked,z))==1048576)
print("INTEROP_MAX:"..buffer.tostring(e:Base64Encode(maxpacked)))
local incompressible=buffer.fromstring(string.rep("AB",524288))
bad(function() e:CompressBuffer(incompressible,z) end)
print("LOCAL_ZSTD_BUFFER_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_ZSTD_BUFFER_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
foreach(var line in logs.Where(s=>s.StartsWith("INTEROP")))Console.WriteLine(line);
Console.WriteLine("LOCAL_ZSTD_BUFFER_OK");
