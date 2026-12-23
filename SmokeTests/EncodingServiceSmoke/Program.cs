using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local service=game:GetService("EncodingService")
        assert(service==game:FindService("EncodingService") and service==game.EncodingService)
        assert(typeof(service)=="EncodingService")
        local empty=buffer.create(0)
        assert(buffer.len(empty)==0 and buffer.tostring(empty)=="")
        assert(not pcall(function() buffer.readu8(empty,0) end))
        local b=buffer.create(3)
        assert(typeof(b)=="buffer" and buffer.len(b)==3 and buffer.readu8(b,0)==0)
        buffer.writeu8(b,0,0)
        buffer.writeu8(b,1,255)
        buffer.writeu8(b,2,1)
        assert(buffer.readu8(b,1)==255)
        assert(not pcall(function() buffer.writeu8(b,3,7) end))
        buffer.writeu8(b,1,256)
        assert(buffer.readu8(b,1)==0)
        buffer.writeu8(b,1,255)
        assert(not pcall(function() buffer.create(-1) end))
        assert(not pcall(function() buffer.create(1048577) end))
        assert(not pcall(function() buffer.len({}) end))
        local binary=buffer.tostring(b)
        assert(#binary==3)
        local copied=buffer.fromstring(binary)
        buffer.writeu8(copied,1,17)
        assert(buffer.readu8(b,1)==255)
        local encoded=service:Base64Encode(b)
        assert(buffer.tostring(encoded)=="AP8B")
        local decoded=service:Base64Decode(encoded)
        assert(buffer.tostring(decoded)==binary)
        assert(not pcall(function() service:Base64Decode(buffer.fromstring("!!!")) end))
        local abc=buffer.fromstring("abc")
        local function hex(buf)
            local chars="0123456789abcdef"
            local result=""
            for i=0,buffer.len(buf)-1 do
                local n=buffer.readu8(buf,i)
                local a=math.floor(n/16)+1
                local z=n%16+1
                result=result..string.sub(chars,a,a)..string.sub(chars,z,z)
            end
            return result
        end
        local sha=service:ComputeBufferHash(abc,Enum.HashAlgorithm.Sha256)
        assert(hex(sha)=="ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")
        assert(hex(service:ComputeBufferHash(abc,Enum.HashAlgorithm.Sha1))=="a9993e364706816aba3e25717850c26c9cd0d89d")
        assert(hex(service:ComputeBufferHash(abc,Enum.HashAlgorithm.Md5))=="900150983cd24fb0d6963f7d28e17f72")
        assert(service:ComputeStringHash("abc",Enum.HashAlgorithm.Sha256)==buffer.tostring(sha))
        assert(not pcall(function() service:ComputeBufferHash(abc,"unsupported") end))
        print("ENCODING_SERVICE_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["ENCODING_SERVICE_OK", $"{lua.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("Encoding service, byte buffers and known hashes passed.");
