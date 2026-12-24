using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local calls=0
    local mt={__index=function()calls=calls+1;return 99 end,__newindex=function()calls=calls+1 end}
    local marker={}
    local source=setmetatable({[-1000000]=marker,[1000000]=false,[-999999.5]='fraction',tag='source'},mt)
    local target=setmetatable({[0]='clear',[-500001]='outside low',[1500001]='outside high',[0.5]='fraction',tag='target'},mt)
    assert(table.move(source,-1000000,1000000,-500000,target)==target,'sparse range permitted')
    assert(rawget(target,-500000)==marker and rawget(target,1500000)==false and rawget(target,0)==nil,'copied and cleared holes')
    assert(rawget(target,-500001)=='outside low' and rawget(target,1500001)=='outside high' and rawget(target,0.5)=='fraction' and target.tag=='target','unrelated keys retained')
    assert(rawget(source,-1000000)==marker and rawget(source,1000000)==false and source.tag=='source' and calls==0,'source and metamethods unchanged')
    local overlap={[1]=marker,[1000001]=false,[2000000]='outside'}
    assert(table.move(overlap,1,1000001,2)==overlap)
    assert(overlap[1]==marker and overlap[2]==marker and overlap[1000001]==nil and overlap[1000002]==false and overlap[2000000]=='outside','right overlap snapshot')
    table.move(overlap,2,1000002,1)
    assert(overlap[1]==marker and overlap[2]==nil and overlap[1000001]==false and overlap[1000002]==false,'left overlap snapshot')
    local extrema={[-2147483648]='first',[-2]='last'}
    local endtarget={[100]='clear'}
    assert(table.move(extrema,-2147483648,-2,1,endtarget)==endtarget)
    assert(endtarget[1]=='first' and endtarget[2147483647]=='last' and endtarget[100]==nil,'max signed count')
    assert(not pcall(table.move,extrema,-2147483648,-1,1,endtarget),'count overflow')
    assert(not pcall(table.move,extrema,-2147483648,-2,2,endtarget),'destination overflow')
    local frozen=table.freeze({[1]='frozen'})
    assert(not pcall(table.move,extrema,-2147483648,-2,1,frozen) and frozen[1]=='frozen','frozen target untouched')
    local frozenSource=table.freeze({[1000001]=marker})
    local copied={}
    assert(table.move(frozenSource,1,1000001,1,copied)==copied and copied[1000001]==marker,'frozen source readable')
    assert(table.move(frozenSource,3,2,1,frozen)==frozen,'empty range frozen target')
    local tooDense=table.create(100001,1)
    local tiny={[1]='preserve'}
    assert(not pcall(table.move,tooDense,1,1000001,1,tiny) and tiny[1]=='preserve','source entry cap before mutation')
    assert(not pcall(table.move,tiny,1,1000001,1,tooDense) and tooDense[1]==1 and tooDense[100001]==1,'destination entry cap before mutation')
    print('LUAU_TABLE_SPARSE_MOVE_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_TABLE_SPARSE_MOVE_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_TABLE_SPARSE_MOVE_OK");
