using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
local slash=string.char(92); local quote=string.char(34); local nl=string.char(10); local cr=string.char(13); local nul=string.char(0)
local bytes=quote..slash..nl..cr..nul..'123'..string.char(9,128,255)
local expected=quote..slash..quote..slash..slash..slash..nl..slash..'r'..slash..'000123'..string.char(9,128,255)..quote
assert(string.format('%q',bytes)==expected,'quoted binary exact')
assert(string.format('%q','')=='""' and string.format('%q',123)=='"123"','quote coercion')
assert(string.format('%12q','x')=='"x"','q ignores modifiers like upstream')
assert(string.format('%s',bytes)==bytes and string.format('%.3s','abcdef')=='abc','ordinary string')
assert(string.format('%5s','a'..nul..'b')=='    a','C width string with nul')
assert(string.format('%.3s','ab'..nul..'c')=='ab','C precision with nul')
assert(string.format('%c',0)==nul and string.format('%c',255)==string.char(255),'char byte')
assert(string.format('%c',256)==nul and string.format('%c',-1)==string.char(255),'char wraps')
assert(string.format('%3c',65)=='  A' and string.format('%-3c',65)=='A  ','char width')
assert(string.format('%q %* %d %%',bytes,true,12)==expected..' true 12 %','mixed directives')
assert(('%q'):format(bytes)==expected,'method syntax')
assert(not pcall(string.format,'%q',{}) and not pcall(string.format,'%c',math.huge) and not pcall(string.format,'%s',false),'invalid argument')
for i=0,255 do local c=string.char(i); local escaped=c; if i==0 then escaped=slash..'000' elseif i==13 then escaped=slash..'r' elseif i==10 or i==34 or i==92 then escaped=slash..c end; assert(string.format('%q',c)==quote..escaped..quote,'quoted byte '..i); assert(string.format('%c',i)==c,'formatted byte '..i) end
local long=string.rep('x',100)..nul..'tail'; assert(string.format('%5s',long)==long,'long raw string')
print('LUAU_STRING_FORMAT_BYTES_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_STRING_FORMAT_BYTES_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_STRING_FORMAT_BYTES_OK");
