using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local out,n=string.gsub('abc','.','[%0]%%')
    assert(out=='[a]%[b]%[c]%' and n==3,'whole match and escaped percent')
    assert(string.gsub('abc','a','%1')=='abc','implicit whole capture')
    assert(string.gsub('a1b2','(%a)(%d)','%2%1')=='1a2b','captures')
    assert(string.gsub('a(b','%(','<%1>')=='a<(>b','escaped capture')
    assert(string.gsub('a1','[%a]','<%1>')=='<a>1','bracket class no capture')
    assert(string.gsub('a1','([%a])','<%1>')=='<a>1','bracket class capture')
    assert(not pcall(string.gsub,'a','a','%x'),'bad escape')
    assert(not pcall(string.gsub,'a','a','%'),'trailing percent')
    assert(not pcall(string.gsub,'a','a','%2'),'bad capture')
    assert(string.gsub('a','z','%x')=='a','unmatched malformed replacement')
    assert(string.gsub('a','z','%2')=='a','unmatched bad capture')
    assert(string.gsub('a','a','%x',0)=='a','zero limit')
    assert(string.gsub('a','a','%%1')=='%1','literal percent digit')
    out,n=string.gsub('aaaa','a','<%1>',2)
    assert(out=='<a><a>aa' and n==2,'positive limit')
    local nul=string.char(0)
    assert(string.gsub('a'..nul..'b',nul,'<%1>')=='a<'..nul..'>b','binary capture')
    print('LUAU_GSUB_REPLACEMENT_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_GSUB_REPLACEMENT_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_GSUB_REPLACEMENT_OK");
