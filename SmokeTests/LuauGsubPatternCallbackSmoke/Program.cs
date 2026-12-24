using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local seen={}
    local text,count=string.gsub('a12 b34 c56 d78','%d+',function(...)
        assert(select('#',...)==1,'whole match argument: '..tostring(select('#',...))..' '..tostring((...)))
        local whole=...
        seen[#seen+1]=whole
        if whole=='12' then return nil end
        if whole=='34' then return false end
        if whole=='56' then return 99 end
        return '%1%%'
    end)
    assert(text=='a12 b34 c99 d%1%%' and count==4 and table.concat(seen,',')=='12,34,56,78','callback nil/false preserves whole match')
    local lookups=0
    local replacements=setmetatable({alpha='A',beta=false}, {__index=function(_,key) lookups=lookups+1; if key=='gamma' then return 7 end end})
    text,count=string.gsub('alpha beta gamma delta','%a+',replacements)
    assert(text=='A beta 7 delta' and count==4 and lookups==2,'table replacements and live lookup')
    text,count=string.gsub('x12 y34','%d+',function() return false end,1)
    assert(text=='x12 y34' and count==1,'limit counts retained match')
    text,count=string.gsub('a0b0','[0-9]',function() return '' end)
    assert(text=='ab' and count==2,'empty replacement string removes match')
    text,count=string.gsub('nothing','%d+',function() error('not called') end)
    assert(text=='nothing' and count==0,'no match')
    assert(not pcall(function() string.gsub('123','%d+',function() return {} end) end),'invalid callback result')
    assert(not pcall(function() string.gsub('123','%d+',{['123']=true}) end),'invalid table result')
    assert(string.gsub('abc123','(%d+)','[%1]')=='abc[123]','capture string path unchanged')
    assert(string.gsub('abc123','%d+','[%0]')=='abc[123]','pattern string path unchanged')
    text,count=string.gsub('a,b;c','[,;]',function(whole) return whole==',' and '/' or false end)
    assert(text=='a/b;c' and count==2,'bracket class whole matches')
    assert(not pcall(function() string.gsub('123','%1',function() return 'bad' end) end),'invalid backreference stays invalid')
    assert(not pcall(function() string.gsub('123','%',function() return 'bad' end) end),'malformed escape stays invalid')
    print('LUAU_GSUB_PATTERN_CALLBACK_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_GSUB_PATTERN_CALLBACK_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_GSUB_PATTERN_CALLBACK_OK");
