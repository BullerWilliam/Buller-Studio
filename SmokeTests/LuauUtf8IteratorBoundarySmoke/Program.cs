using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local s='Aå😀Z'
    local iter,state,control=utf8.codes(s)
    assert(type(iter)=='function' and state==s and control==0,'native iterator shape')
    local function step(i,expectedPosition,expectedValue)
        local values=table.pack(iter(state,i))
        assert(values.n==2 and values[1]==expectedPosition and values[2]==expectedValue,'iterator control '..tostring(i))
    end
    step(0,1,65)
    step(-2,1,65)
    step(nil,1,65)
    step('bad',1,65)
    step(1,2,229)
    step(2,4,0x1F600)
    step(3,4,0x1F600)
    step('3.9',4,0x1F600)
    step(4,8,90)
    step(5,8,90)
    step(7,8,90)
    assert(select('#',iter(state,8))==0 and select('#',iter(state,9))==0 and select('#',iter(state,2147483647.9))==0,'exhaustion')
    local i,c=iter('Bå',1)
    assert(i==2 and c==229,'iterator uses supplied state')
    assert(utf8.offset(s,2147483647.9)==nil and utf8.offset(s,-2147483648.9)==nil,'offset truncation boundaries')
    assert(utf8.len(s,1,-2147483648.9)==0 and select('#',utf8.codepoint(s,1,-2147483648.9))==0,'end truncation boundaries')
    assert(not pcall(utf8.offset,s,2147483648) and not pcall(utf8.len,s,1,math.huge),'out of range rejected')
    local invalid=string.split('😀','')[1]
    local badIterator,badState,badStart=utf8.codes(invalid)
    assert(not pcall(badIterator,badState,badStart),'invalid surrogate stays invalid')
    print('LUAU_UTF8_ITERATOR_BOUNDARY_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_UTF8_ITERATOR_BOUNDARY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_UTF8_ITERATOR_BOUNDARY_OK");
