using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(tonumber("z",36)==35 and tonumber("10",2)==2 and tonumber("FF",16)==255)
    assert(tonumber("0xff",16)==255 and tonumber("  +0xFF\t",16)==255,"hex prefix and spaces")
    assert(tonumber("  123 \n",8)==83 and tonumber("10",2.9)==2)
    assert(tonumber("1111111111111111111111111111111111111111111111111111111111111111",2)==18446744073709551616,"unsigned 64-bit bound")
    assert(tonumber("fffffffffffffffff",16)==18446744073709551616,"unsigned overflow saturation")
    assert(tonumber("-1",16)==18446744073709551616 and tonumber("-0",16)==0,"unsigned negative conversion")
    assert(tonumber("1.2",16)==nil and tonumber("2",2)==nil and tonumber("0x",16)==nil and tonumber("",16)==nil)
    assert(tonumber("0x10")==16 and tonumber("0x1.8p+2")==6 and tonumber("2e2")==200)
    assert(tonumber("inF")==math.huge and tonumber("-Infinity")==-math.huge)
    assert(tonumber("nan")~=tonumber("nan") and tonumber("not a number")==nil)
    assert(tonumber(11,2)==3 and tonumber(1.25,10)==1.25)
    assert(tonumber(true)==nil and tonumber(nil)==nil and tonumber({})==nil)
    assert(not pcall(tonumber) and not pcall(tonumber,"1",1) and not pcall(tonumber,"1",37))
    assert(not pcall(tonumber,"1",math.huge) and not pcall(tonumber,"1",false) and not pcall(tonumber,{},2))
    print("LUAU_TONUMBER_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LUAU_TONUMBER_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_TONUMBER_OK");
