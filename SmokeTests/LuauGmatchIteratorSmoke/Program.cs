using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local it=string.gmatch('a1b22','(%a)(%d+)')
    assert(type(it)=='function' and select('#',string.gmatch('x','.'))==1,'one iterator '..type(it)..' '..select('#',string.gmatch('x','.')))
    local a,b=it(); assert(a=='a' and b=='1','first captures')
    a,b=it(); assert(a=='b' and b=='22','second captures')
    assert(select('#',it())==0 and select('#',it())==0,'zero results after exhaustion')
    it=string.gmatch('abc','z'); assert(select('#',it())==0,'no matches zero result')
    it=string.gmatch('abc',''); for i=1,4 do assert(select('#',it())==1,'empty match arity') end
    assert(select('#',it())==0,'empty iterator exhausts')
    local count=0
    for value in string.gmatch('','') do assert(value==''); count=count+1 end
    assert(count==1,'empty source one empty match')
    local first=string.gmatch('ab','.');local second=string.gmatch('12','.')
    assert(first()=='a' and second()=='1' and first()=='b' and second()=='2','independent iterators')
    assert(select('#',first())==0 and select('#',second())==0,'independent exhaustion')
    local values={}
    for i in string.gmatch('abc','()') do values[#values+1]=i end
    assert(#values==4 and values[1]==1 and values[4]==4,'position capture boundary')
    it=string.gmatch('','()'); assert(it()==1 and select('#',it())==0,'empty position capture')
    print('LUAU_GMATCH_ITERATOR_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_GMATCH_ITERATOR_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_GMATCH_ITERATOR_OK");
