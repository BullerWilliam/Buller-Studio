using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
local function verify(unp)
    local t={[-2]='minus two',[-1]=false,[0]='zero',[1]='one',[3]='three', n=99}
    local a=table.pack(unp(t,-2,3))
    assert(a.n==6 and a[1]=='minus two' and a[2]==false and a[3]=='zero' and a[4]=='one' and a[5]==nil and a[6]=='three','signed range')
    local calls=0
    local proxy=setmetatable({[1]='x',[3]='z'},{__index=function() calls=calls+1; return 'bad' end,__len=function() calls=calls+1; return 100 end})
    local values=table.pack(unp(proxy,1,3))
    assert(values.n==3 and values[1]=='x' and values[2]==nil and values[3]=='z' and calls==0,'raw range')
    assert(select('#',unp({}))==0 and select('#',unp(t,3,2))==0,'empty range')
    local x=table.pack(unp({[2147483647]=42},2147483647,2147483647))
    assert(x.n==1 and x[1]==42,'index maximum')
    local y=table.pack(unp({[-2147483648]=19},-2147483648,-2147483648))
    assert(y.n==1 and y[1]==19,'index minimum')
    local z=table.pack(unp({5,6,n=99}))
    assert(z.n==2 and z[1]==5 and z[2]==6,'default length ignores n')
    assert(not pcall(unp,Vector3.one,1,2),'tagged value not table')
    assert(not pcall(unp,{},'bad',4) and not pcall(unp,{},math.huge,4),'invalid index')
    assert(not pcall(unp,{},-2147483648,2147483647),'oversized range')
end
verify(table.unpack); verify(unpack)
print('LUAU_TABLE_UNPACK_RANGES_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_TABLE_UNPACK_RANGES_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_TABLE_UNPACK_RANGES_OK");
