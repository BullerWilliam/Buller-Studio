using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local calls=0
    local out,n=string.gsub('a-a-a','a',function(value)
        assert(value=='a','literal callback argument '..tostring(value));calls=calls+1
        if calls==1 then return nil elseif calls==2 then return false else return 42 end
    end)
    assert(out=='a-a-42' and n==3 and calls==3,'literal callback nil false number')
    calls=0
    local t=setmetatable({}, {__index=function(_,key)
        assert(key=='x','literal table key '..tostring(key));calls=calls+1
        if calls==1 then return false elseif calls==2 then return 7 else return 'end' end
    end})
    out,n=string.gsub('xx-x','x',t)
    assert(out=='x7-end' and n==3 and calls==3,'literal table lookup')
    out,n=string.gsub('aa','a',{a=false});assert(out=='aa' and n==2,'table false preserves match')
    out,n=string.gsub('aa','a',{});assert(out=='aa' and n==2,'table nil preserves match')
    assert(not pcall(string.gsub,'aa','a',function()return true end),'truthy boolean rejected')
    assert(not pcall(string.gsub,'aa','a',function()return {} end),'truthy table rejected')
    local invoked=0
    out,n=string.gsub('abc','z',function()invoked=invoked+1;return 'x' end)
    assert(out=='abc' and n==0 and invoked==0,'unmatched callback')
    out,n=string.gsub('aaa','a',function()return 'b' end,1.9)
    assert(out=='baa' and n==1,'fractional limit')
    out,n=string.gsub('aaa','a',function()return 'b' end,0.9)
    assert(out=='aaa' and n==0,'zero truncated limit')
    out,n=string.gsub('aaaa','aa',function()return 'b' end)
    assert(out=='bb' and n==2,'non-overlapping')
    out,n=string.gsub(123123,123,function(value)assert(value=='123');return 'x' end,1)
    assert(out=='x123' and n==1,'numeric source and pattern')
    local binary=string.char(0,255)
    out,n=string.gsub(binary..'z'..binary,binary,function(value)assert(value==binary);return string.char(128) end)
    assert(out==string.char(128)..'z'..string.char(128) and n==2,'binary literal')
    print('LUAU_GSUB_LITERAL_CALLBACK_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_GSUB_LITERAL_CALLBACK_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_GSUB_LITERAL_CALLBACK_OK");
