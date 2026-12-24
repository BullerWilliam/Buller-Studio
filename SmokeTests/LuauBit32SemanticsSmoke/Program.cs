using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
local b=bit32
assert(b.band()==4294967295 and b.bor()==0 and b.bxor()==0 and b.btest()==true,'zero arguments')
assert(b.band(0xffffffff,0x12345678,0x00ff00ff)==0x00340078,'and')
assert(b.bor(1,2,4,8)==15 and b.bxor(1,2,4,8,1)==14 and b.bnot(0)==0xffffffff,'variadic')
assert(b.btest(7,3,1) and not b.btest(7,3,8),'test')
assert(b.band(-1,0x12345678)==0x12345678 and b.band(4294967297,1)==1,'wrap')
assert(b.bor('0x100',1)==257,'hex coercion')
assert(b.lshift(1,31)==0x80000000 and b.lshift(1,32)==0 and b.lshift(1,64)==0,'positive shifts')
assert(b.lshift(8,-2)==2 and b.lshift(1,-32)==0 and b.rshift(2,-2)==8,'negative shift')
assert(b.rshift(0xffffffff,31)==1 and b.rshift(0xffffffff,32)==0,'logical')
assert(b.arshift(0x80000000,31)==0xffffffff and b.arshift(0x80000000,32)==0xffffffff and b.arshift(0x7fffffff,99)==0,'arithmetic')
assert(b.arshift(1,-31)==0x80000000 and b.arshift(0xffffffff,-32)==0,'negative arithmetic')
assert(b.lrotate(1,-1)==0x80000000 and b.rrotate(1,-1)==2 and b.lrotate(0x12345678,64)==0x12345678,'rotate')
assert(b.extract(0x12345678,8,8)==0x56 and b.extract(0x80000000,31)==1 and b.extract(0xffffffff,0,32)==0xffffffff,'extract')
assert(b.replace(0xffffffff,0,8,8)==0xffff00ff and b.replace(0,0x12345678,0,32)==0x12345678 and b.replace(0,3,31)==0x80000000,'replace')
assert(not pcall(b.extract,1,32) and not pcall(b.extract,1,-1) and not pcall(b.extract,1,0,0) and not pcall(b.extract,1,31,2),'extract range')
assert(not pcall(b.replace,1,0,-1) and not pcall(b.replace,1,0,31,2) and not pcall(b.replace,1,0,0,0),'replace range')
assert(not pcall(b.bor,{}) and not pcall(b.bnot,math.huge) and not pcall(b.lshift,1,'bad'),'invalid operands')
print('LUAU_BIT32_SEMANTICS_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_BIT32_SEMANTICS_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_BIT32_SEMANTICS_OK");
