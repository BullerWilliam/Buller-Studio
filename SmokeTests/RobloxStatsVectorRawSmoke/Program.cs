using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
assert(type(stats)=='function','stats global absent')
local statsService=stats(); assert(statsService==game:GetService('Stats') and statsService==game.Stats and typeof(statsService)=='Stats')
local before=statsService.InstanceCount; local primitives=statsService.PrimitivesCount
local p=Instance.new('Part',workspace)
assert(stats().InstanceCount==before+1 and stats().PrimitivesCount==primitives+1)
p:Destroy(); assert(stats().InstanceCount==before and stats().PrimitivesCount==primitives)
assert(statsService:GetTotalMemoryUsageMb()>0)
local v=vector.create(1,2,3); local w=vector.create(1,2,3)
assert(rawequal(v,w) and rawequal(v,v) and not rawequal(v,vector.one),'vector raw value equality')
assert(not rawequal(v,{x=1,y=2,z=3}) and not rawequal(v,Vector3.new(1,2,3)))
assert(rawequal(vector.create(-1/math.huge,2,3),vector.create(0,2,3)),'signed zero equality')
local nan=vector.create(0/0,0,0); assert(not rawequal(nan,nan) and not rawequal(nan,vector.create(0/0,0,0)),'NaN not raw equal')
assert(not pcall(rawget,v,'x') and not pcall(rawlen,v) and not pcall(next,v) and not pcall(pairs,v) and not pcall(ipairs,v),'raw vector not ordinary table')
local mt={__eq=function() return true end,__index=function() return 7 end,__len=function() return 99 end}
local a=setmetatable({1,2},mt); local b=setmetatable({},mt)
assert(a==b and not rawequal(a,b) and rawequal(a,a),'ordinary raw equality preserved')
assert(rawget(a,'missing')==nil and rawlen(a)==2 and rawlen('abc')==3,'ordinary raw access preserved')
local count=0; for _ in pairs(a) do count=count+1 end; assert(count==2)
print('ROBLOX_STATS_VECTOR_RAW_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["ROBLOX_STATS_VECTOR_RAW_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("ROBLOX_STATS_VECTOR_RAW_OK");
