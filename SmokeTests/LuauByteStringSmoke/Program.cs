using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(string.byte(string.char(255))==255,"255 byte interop")
    local all={}
    for i=0,255 do
        local c=string.char(i)
        assert(#c==1 and string.byte(c)==i and c:byte()==i,"byte char roundtrip "..i)
        all[#all+1]=c
    end
    local bytes=table.concat(all)
    local numbers={string.byte(bytes,1,256)}
    assert(#bytes==256 and #numbers==256)
    for i=1,256 do assert(numbers[i]==i-1) end
    assert(string.byte(bytes,-1)==255 and bytes:byte(-2)==254)
    local a,b,c=string.byte(bytes,-3,-1)
    assert(a==253 and b==254 and c==255)
    assert(string.byte(bytes,256,3000)==255 and select("#",string.byte(bytes,-1000,-1000))==0)
    assert(select("#",string.byte("",1))==0 and select("#",string.byte(bytes,257))==0)
    assert(select("#",string.byte(bytes,0))==0 and select("#",string.byte(bytes,3,2))==0)
    assert(select("#",string.byte(bytes,1,-1000))==0)
    assert(select("#",string.byte(bytes,-1000,3))==3)
    assert(string.byte("abc",1.9)==97 and string.byte(123)==49 and string.byte("abc",nil,nil)==97)
    assert(not pcall(string.byte,{}) and not pcall(string.byte,"abc",true))
    local packed=string.pack("<I2Bc3",0xFFFF,255,string.char(0,128,255))
    local p1,p2,p3,p4,p5,p6=string.byte(packed,1,6)
    assert(p1==255 and p2==255 and p3==255 and p4==0 and p5==128 and p6==255,"packed bytes")
    local buf=buffer.fromstring(bytes)
    assert(buffer.len(buf)==256)
    for i=0,255 do assert(buffer.readu8(buf,i)==i and string.byte(buffer.tostring(buf),i+1)==i) end
    assert(buffer.tostring(buffer.fromstring(string.char(0,255)))==string.char(0,255))
    local service=game:GetService("EncodingService")
    local digest=service:ComputeStringHash("abc",Enum.HashAlgorithm.Sha256)
    local digestBuffer=service:ComputeBufferHash(buffer.fromstring("abc"),Enum.HashAlgorithm.Sha256)
    for i=1,#digest do assert(string.byte(digest,i)==buffer.readu8(digestBuffer,i-1)) end
    assert(string.char(0x2603)=="☃","legacy Unicode char unchanged")
    assert(string.byte("☃")==63 and string.byte("😀",1,2)==63,"legacy non-Latin1 byte read preserved")
    local first,second=string.byte("😀",1,2)
    assert(first==63 and second==63)
    assert(utf8.codepoint("☃")==0x2603 and utf8.codepoint("😀")==0x1F600 and utf8.char(0x1F600)=="😀")
    assert(string.byte("☃ÿ",2)==255,"requested Latin1 span in mixed string")
    print("LUAU_BYTE_STRING_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output:logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_BYTE_STRING_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_BYTE_STRING_OK");
