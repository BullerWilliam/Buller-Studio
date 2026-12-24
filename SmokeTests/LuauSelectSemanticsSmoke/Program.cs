using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    assert(select('#')==0 and select('#',nil,false,nil)==3, 'count')
    assert(select('#suffix',nil,false,nil)==3, 'count prefix')
    assert(select('#',select(4,1,2,3))==0, 'past end')
    assert(select('#',select(2147483647,nil))==0, 'large index')
    local a,b,c=select(-3,nil,false,7)
    assert(a==nil and b==false and c==7, 'negative range')
    assert(select('#',select(-2,1,nil,false))==2, 'negative arity')
    assert(select('2',1,2,3)==2, 'numeric string')
    assert(select(2.9,1,2,3)==2 and select(-1.9,1,2,3)==3, 'fractional index')
    assert(select('#',select(1))==0, 'empty range')
    assert(not pcall(select,0,1,2))
    assert(not pcall(select,-4,1,2,3))
    assert(not pcall(select,-2147483648,1))
    assert(not pcall(select,nil,1))
    assert(not pcall(select,true,1))
    assert(not pcall(select,{} ,1))
    assert(not pcall(select,math.huge,1))
    assert(not pcall(select,0/0,1))
    assert(not pcall(select))
    local marker={}
    local a,b,c=select(1,nil,marker,nil)
    assert(a==nil and b==marker and c==nil and select('#',select(1,nil,marker,nil))==3)
    print('LUAU_SELECT_SEMANTICS_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_SELECT_SEMANTICS_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_SELECT_SEMANTICS_OK");
