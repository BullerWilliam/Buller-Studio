using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(buffer.readbits)=="function" and type(buffer.writebits)=="function","bit buffer functions absent")
    local b=buffer.create(8)
    buffer.writebits(b,0,1,1)
    buffer.writebits(b,1,1,1)
    assert(buffer.readu8(b,0)==3 and buffer.readbits(b,0,8)==3)
    buffer.writebits(b,3,13,0x1515)
    assert(buffer.readbits(b,3,13)==0x1515 and buffer.readbits(b,0,3)==3,"unaligned")
    assert(buffer.readu16(b,0)==0xA8AB,"cross byte endian")
    buffer.fill(b,0,255)
    buffer.writebits(b,5,32,0xDEADBEEF)
    assert(buffer.readbits(b,5,32)==0xDEADBEEF,"unaligned 32-bit")
    assert(buffer.readbits(b,0,5)==31 and buffer.readbits(b,37,27)==134217727,"preserves neighbors")
    buffer.writebits(b,5,32,-1)
    assert(buffer.readbits(b,5,32)==4294967295 and buffer.readu32(b,0)==4294967295)
    buffer.writebits(b,7,5,0x1234)
    assert(buffer.readbits(b,7,5)==20 and buffer.readbits(b,6,1)==1 and buffer.readbits(b,12,1)==1,"write low bits")
    buffer.writebits(b,63,1,0)
    assert(buffer.readbits(b,63,1)==0 and buffer.readbits(b,62,1)==1)
    assert(buffer.readbits(b,64,0)==0 and select("#",buffer.writebits(b,64,0,1))==0,"zero bits at end")
    local empty=buffer.create(0)
    assert(buffer.readbits(empty,0,0)==0)
    buffer.writebits(empty,0,0,3)
    local before=buffer.tostring(b)
    assert(not pcall(buffer.readbits,b,1,33) and not pcall(buffer.readbits,b,64,1) and not pcall(buffer.readbits,b,65,0),"read bounds")
    assert(not pcall(buffer.writebits,b,63,2,0) and not pcall(buffer.writebits,b,-1,1,0),"write bounds")
    assert(not pcall(buffer.writebits,b,1,33,1) and not pcall(buffer.writebits,b,2.5,2,1) and not pcall(buffer.writebits,b,2,1.5,1),"invalid bit positions")
    assert(not pcall(buffer.writebits,b,2,1,0/0) and not pcall(buffer.readbits,{},0,1))
    assert(buffer.tostring(b)==before,"failed writes atomic")
    for start=0,7 do
        for count=0,32 do
            local x=buffer.create(8)
            buffer.writebits(x,start,count,0xFEDCBA98)
            local modulo=2^count
            assert(buffer.readbits(x,start,count)==0xFEDCBA98%modulo,"bit round-trip")
            assert(buffer.readbits(x,0,start)==0 and buffer.readbits(x,start+count,math.min(32,64-start-count))==0,"neighbor zeros")
        end
    end
    print("LUAU_BUFFER_BITS_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output:logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_BUFFER_BITS_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_BUFFER_BITS_OK");
