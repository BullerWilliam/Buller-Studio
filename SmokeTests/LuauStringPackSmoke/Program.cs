using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    assert(type(string.pack)=="function" and type(string.packsize)=="function" and type(string.unpack)=="function","pack functions absent")
    local data=string.pack("<I2i2B",0xABCD,-32768,255)
    assert(#data==5 and string.byte(data,1)==205 and string.byte(data,2)==171 and string.byte(data,3)==0 and string.byte(data,4)==128 and data:sub(5,5)=="ÿ","little endian")
    local a,b,c,nextpos=string.unpack("<I2i2B",data)
    assert(a==0xABCD and b==-32768 and c==255 and nextpos==6,"little endian decode")
    data=string.pack(">I4 f d",0xDEADBEEF,1.25,-0.75)
    assert(#data==16 and string.byte(data)==222,"big endian")
    a,b,c,nextpos=string.unpack(">I4 f d",data)
    assert(a==0xDEADBEEF and b==1.25 and c==-0.75 and nextpos==17,"big endian decode")
    assert(string.packsize("bBhHlLjJTnfd")==1+1+2+2+8+8+4+4+4+8+4+8,"native widths")
    local data=string.pack("!4 b I4 x c3",-1,42,"ab")
    assert(#data==12 and string.packsize("!4 b I4 x c3")==12,"alignment")
    assert(string.byte(data,2)==0 and string.byte(data,3)==0 and string.byte(data,4)==0,"alignment padding")
    a,b,c,nextpos=string.unpack("!4 b I4 x c3",data)
    assert(a==-1 and b==42 and c=="ab"..string.char(0) and nextpos==13,"aligned decode")
    data=string.pack("z s2 c0","abc","a"..string.char(0).."b","")
    a,b,c,nextpos=string.unpack("z s2 c0",data)
    assert(a=="abc" and b=="a"..string.char(0).."b" and c=="" and nextpos==#data+1,"variable length")
    assert(string.packsize("!4 b X I4")==4,"alignment-only")
    a,nextpos=string.unpack("B","xyz",-1)
    assert(a==122 and nextpos==4,"negative position")
    assert(string.unpack("","",1)==1 and string.pack("")=="","empty format")
    assert(not pcall(string.pack,"B",256) and not pcall(string.pack,"B",-1) and not pcall(string.pack,"i2",32768),"overflow")
    assert(not pcall(string.pack,"i2",1.5) and not pcall(string.pack,"B",0/0),"invalid number")
    assert(not pcall(string.pack,"z","a"..string.char(0)) and not pcall(string.pack,"c1","ab"),"bad strings")
    assert(not pcall(string.packsize,"z") and not pcall(string.packsize,"s"),"variable size")
    assert(not pcall(string.unpack,"z","abc") and not pcall(string.unpack,"I4","ab") and not pcall(string.unpack,"B","a",3),"bounds")
    assert(string.unpack("B","a",0)==97,"zero start clamps to first byte")
    assert(not pcall(string.pack,"?") and not pcall(string.packsize,"!3 I4") and not pcall(string.packsize,"c"),"invalid format")
    for i=0,255 do
        local packed=string.pack("B",i)
        assert(#packed==1 and string.unpack("B",packed)==i,"byte round-trip "..i)
    end
    local long=string.pack("<i8I8",-1099511627776,1099511627776)
    a,b,nextpos=string.unpack("<i8I8",long)
    assert(a==-1099511627776 and b==1099511627776 and nextpos==17,"wide integers")
    assert(string.packsize("c16777216")==16777216 and not pcall(string.packsize,"c16777217"),"size bound")
    assert(not pcall(string.unpack,"B","☃") and not pcall(string.pack,"c3","☃"),"nonbyte strings")
    assert(not pcall(string.unpack,"s1",string.pack("B",9).."abc"),"length prefix truncation")
    print("LUAU_STRING_PACK_OK")
    """};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_STRING_PACK_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_STRING_PACK_OK");
