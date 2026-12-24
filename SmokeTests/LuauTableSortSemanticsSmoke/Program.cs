using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
local a={4,5,1,3,2,2,1}
assert(select('#',table.sort(a))==0,'sort return arity')
assert(table.concat(a,',')=='1,1,2,2,3,4,5','ascending')
local b={3,2,1,4}; table.sort(b,function(x,y) if x>y then return 'yes' end end)
assert(table.concat(b,',')=='4,3,2,1','truthy comparator')
local count=0
local meta={__index=function() count=count+1;return 99 end,__newindex=function() count=count+1 end,__len=function() count=count+1;return 99 end}
local c=setmetatable({3,1,2,tag='preserve'},meta); table.sort(c)
assert(rawget(c,1)==1 and rawget(c,2)==2 and rawget(c,3)==3 and c.tag=='preserve' and count==0,'raw array')
local mt={__lt=function(x,y) return x.v<y.v end}
local x=setmetatable({v=2},mt); local y=setmetatable({v=1},mt); local objects={x,y}; table.sort(objects)
assert(objects[1]==y and objects[2]==x,'metamethod comparator')
assert(not pcall(table.sort,{1,2},false),'invalid comparator')
assert(not pcall(table.sort,table.freeze({2,1})),'frozen sort')
assert(not pcall(table.sort,workspace),'typed table')
local mutating={3,2,1}
assert(not pcall(table.sort,mutating,function(x,y) table.insert(mutating,99); return x<y end),'mutation during sort')
local broken={3,2,1}; assert(not pcall(table.sort,broken,function() error('sentinel') end),'error comparator')
local after={9,1}; table.sort(after); assert(after[1]==1 and after[2]==9,'usable after failure')
local values={}; for i=1,128 do values[i]=(i*73)%127 end; values.tag='keep'; local thread=coroutine.running(); table.sort(values,function(a,b) assert(coroutine.running()==thread); return a<b end); assert(values.tag=='keep' and #values==128); for i=2,#values do assert(values[i-1]<=values[i]) end
assert(select('#',table.sort({}))==0,'empty sort')
print('LUAU_TABLE_SORT_SEMANTICS_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_TABLE_SORT_SEMANTICS_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_TABLE_SORT_SEMANTICS_OK");
