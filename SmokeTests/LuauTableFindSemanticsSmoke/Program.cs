using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    assert(not pcall(table.find,{1}),'missing value must error')
    assert(table.find({1},nil)==nil,'explicit nil accepted')
    assert(table.find({11,22,33},22,1.9)==2,'fractional start')
    assert(table.find({11,22,33},22,'2')==2,'numeric string start')
    assert(table.find({[2147483647]=42},42,2147483647.9)==2147483647,'truncate before range check')
    assert(not pcall(table.find,{},1,0.9) and not pcall(table.find,{},1,math.huge),'invalid start')
    local needle,candidate
    local calls=0
    local mt={__eq=function(a,b) calls=calls+1; return rawequal(a,needle) and rawequal(b,candidate) end}
    needle=setmetatable({},mt)
    candidate=setmetatable({},mt)
    assert(table.find({candidate},needle)==1 and calls==1,'needle first equality')
    assert(table.find({needle},candidate)==nil and calls==2,'operand order')
    assert(table.find({needle},needle)==1 and calls==2,'reference identity')
    local hits=0
    local source=setmetatable({[1]=false,[3]=42},{__index=function() hits=hits+1; return 42 end})
    assert(table.find(source,false)==1 and table.find(source,42)==nil and hits==0,'raw holes')
    assert(table.find(source,42,3)==3,'start after hole')
    assert(table.find({vector.create(1,2,3)},vector.create(1,2,3))==1,'vector equality')
    local numericNan=0/0
    assert(table.find({numericNan},numericNan)==nil,'numeric NaN')
    local v=vector.create(0/0,0,0)
    assert(table.find({v},v)==nil,'NaN vector raw equality')
    local z=-1/math.huge
    assert(table.find({vector.create(z,0,2)},vector.create(0,0,2))==1,'signed zero vector')
    assert(table.find(table.freeze({false,2}),false)==1,'frozen read')
    assert(select('#',table.find({},1))==1,'no match one nil')
    print('LUAU_TABLE_FIND_SEMANTICS_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_TABLE_FIND_SEMANTICS_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_TABLE_FIND_SEMANTICS_OK");
