using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
assert(string.rep('ab',0)=='' and string.rep('ab',-2)=='','negative repeat')
assert(string.rep('ab',3)=='ababab' and ('ab'):rep(3)=='ababab','repeat')
assert(string.rep('ab',3,'-')=='ababab','Luau ignores undocumented separator')
assert(string.rep(12,2)=='1212' and string.rep('z','3')=='zzz','coercion')
local binary=string.char(0,128,255,1)
assert(string.rep(binary,2)==binary..binary and binary:reverse()==string.char(1,255,128,0),'line 11')
assert(string.sub(binary,2,-2)==string.char(128,255) and binary:sub(-2)==string.char(255,1),'line 12')
assert(string.sub('abc',-99,99)=='abc' and string.sub('abc',2,1)=='' and string.sub('abc',0,-1)=='abc','line 13')
assert(string.sub(12345,2,4)=='234' and string.sub('abc','2')=='bc')
assert(string.len(123)==3 and string.reverse(123)=='321','line 15')
assert(not pcall(string.rep,{},1) and not pcall(string.rep,'x','bad') and not pcall(string.rep,'x',math.huge))
assert(not pcall(string.sub,'x',math.huge) and not pcall(string.sub,{},1),'invalid substring'); assert(not pcall(string.reverse,{}),'invalid reverse')
assert(string.rep('',2147483647)=='' and not pcall(string.rep,'x',16777217),'repeat bound')
assert(string.sub('abc',-2147483648,2147483647)=='abc','range extremes')
print('LUAU_STRING_RANGE_SEMANTICS_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_STRING_RANGE_SEMANTICS_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_STRING_RANGE_SEMANTICS_OK");
