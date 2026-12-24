using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
assert(string.format('%d',1099511627776)=='1099511627776','wide signed integer')
assert(string.format('%i',-1099511627776)=='-1099511627776','wide negative integer')
assert(string.format('%x',1099511627776)=='10000000000' and string.format('%X',1099511627776)=='10000000000','wide hex')
assert(string.format('%u',-1)=='18446744073709551615' and string.format('%x',-1)=='ffffffffffffffff','unsigned reinterpretation')
assert(string.format('%o',-1)=='1777777777777777777777','wide octal')
assert(string.format('%d %d',1.9,-1.9)=='1 -1','truncation')
assert(string.format('%+08d',42)=='+0000042' and string.format('% 6d',42)=='    42' and string.format('%-6d',-42)=='-42   ','signed flags')
assert(string.format('%#010x',0xab)=='0x000000ab' and string.format('%#X',0xab)=='0XAB','hex flags')
assert(string.format('%#o',8)=='010' and string.format('%#.0o',0)=='0' and string.format('%.0x',0)=='','precision alternate')
assert(string.format('%08.4d',12)=='    0012' and string.format('%05d',-12)=='-0012','precision over zero')
assert(string.format('%d %% %* %s %.2f',1099511627776,true,'hello',1.25)=='1099511627776 % true hello 1.25','mixed')
assert(('%#x'):format(256)=='0x100','method')
assert(string.format('%d','123')=='123','coercion')
assert(not pcall(string.format,'%100d',1) and not pcall(string.format,'%.100x',1) and not pcall(string.format,'%d',{}) and not pcall(string.format,'%d',math.huge),'bounds')
print('LUAU_STRING_FORMAT_INTEGER_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_STRING_FORMAT_INTEGER_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_STRING_FORMAT_INTEGER_OK");
