using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
local c=table.concat
local t={[-2]='a',[-1]=12,[0]='b',[1]='c',[2]='d'}
assert(c(t,'|',-2,2)=='a|12|b|c|d','signed ranges')
assert(c(t,nil,-2,0)=='a12b','default sep')
assert(c(t,'|',2,1)=='' and c({},',')=='','empty range')
assert(c({[2147483647]='x'},',',2147483647,2147483647)=='x','index max')
assert(c({[-2147483648]='y'},',',-2147483648,-2147483648)=='y','index min')
local calls=0
local meta={__index=function() calls=calls+1;return 'fake' end,__len=function() calls=calls+1;return 99 end}
local proxy=setmetatable({'a','b'},meta)
assert(c(proxy,'-')=='a-b' and calls==0,'raw length')
assert(not pcall(c,proxy,',',1,3) and calls==0,'raw nil hole')
assert(c({1,2,3},4)=='14243','separator coercion')
assert(not pcall(c,{'a',false},',') and not pcall(c,{'a',{}},',') and not pcall(c,{},false),'invalid values')
local z=string.char(0,255); assert(c({z,z},z)==z..z..z,'binary')
assert(c(table.freeze({'a','b'}),':')=='a:b','frozen read')
assert(not pcall(c,workspace,',',1,1) and not pcall(c,{},',','bad',1),'typed/invalid index')
assert(not pcall(c,{},',',-2147483648,2147483647),'range bound')
assert(not pcall(c,{string.rep('x',8388609),string.rep('y',8388609)},''),'result bound')
print('LUAU_TABLE_CONCAT_SEMANTICS_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_TABLE_CONCAT_SEMANTICS_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_TABLE_CONCAT_SEMANTICS_OK");
