using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
local t={1,2,3}
assert(select('#',table.insert(t,2,9))==0 and #t==4 and t[2]==9 and t[3]==2 and t[4]==3,'insert arity/shift')
assert(table.remove(t,2)==9 and #t==3 and t[1]==1 and t[2]==2 and t[3]==3,'remove shift')
assert(select('#',table.remove(t,0))==0 and select('#',table.remove(t,4))==0 and #t==3,'out-of-range remove')
local sparse={1,2,3}; table.insert(sparse,0,9); table.insert(sparse,5,8); assert(sparse[0]==9 and sparse[5]==8 and sparse[1]==1 and sparse[3]==3 and sparse[4]==nil,'out-of-range raw insert')
assert(select('#',table.insert(t,4))==0 and t[4]==4,'append')
assert(table.remove(t)==4 and select('#',table.remove({}))==0,'default remove')
local calls=0
local meta={__index=function() calls=calls+1; return 100 end,__newindex=function() calls=calls+1 end,__len=function() calls=calls+1; return 999 end}
local a=setmetatable({10,20,30},meta)
table.insert(a,2,15); assert(rawget(a,2)==15 and rawget(a,4)==30 and calls==0,'raw insert')
assert(table.remove(a,3)==20 and rawget(a,3)==30 and rawget(a,4)==nil and calls==0,'raw remove')
local frozen=table.freeze({1,2}); assert(not pcall(table.insert,frozen,3) and not pcall(table.remove,frozen,1),'frozen')
assert(select('#',table.remove(frozen,0))==0,'frozen no-op')
assert(not pcall(table.insert,Vector3.one,1) and not pcall(table.remove,Vector3.one,1),'typed values')
assert(not pcall(table.insert,t,'bad',1) and not pcall(table.remove,t,'bad'),'invalid index')
print('LUAU_TABLE_MUTATOR_SEMANTICS_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_TABLE_MUTATOR_SEMANTICS_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_TABLE_MUTATOR_SEMANTICS_OK");
