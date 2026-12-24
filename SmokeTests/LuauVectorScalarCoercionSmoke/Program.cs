using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
local v=vector.create(2,4,8)
assert(v*'2'==vector.create(4,8,16),'right scalar string')
assert('2'*v==vector.create(4,8,16),'left scalar string')
assert(v/'2'==vector.create(1,2,4),'right scalar division')
assert('8'/v==vector.create(4,2,1),'left scalar division')
assert(not pcall(function() return v*'bad' end) and not pcall(function() return true/v end),'invalid scalar')
assert(not pcall(function() return v+'2' end) and not pcall(function() return '2'-v end),'add/sub still strict')
assert(vector.create('2','4','8')==v and vector.lerp(vector.zero,v,'0.5')==vector.create(1,2,4),'library coercion')
assert(tostring(v)=='2, 4, 8' and tostring(vector.create(-1.5,.25,0))=='-1.5, 0.25, 0','vector display')
assert(string.format('%*',v)=='2, 4, 8','vector format display')
print('LUAU_VECTOR_SCALAR_COERCION_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_VECTOR_SCALAR_COERCION_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_VECTOR_SCALAR_COERCION_OK");
