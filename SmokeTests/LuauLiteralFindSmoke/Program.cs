using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local a,b=string.find('abc',''); assert(a==1 and b==0,'implicit empty literal')
    a,b=string.find('',''); assert(a==1 and b==0,'empty source')
    a,b=string.find('abc','',4); assert(a==4 and b==3,'empty end boundary')
    assert(string.find('abc','',5)==nil and select('#',string.find('abc','',5))==1,'past end')
    a,b=string.find('abc','b',-2); assert(a==2 and b==2,'relative start')
    a,b=string.find('abc','a',-2147483648); assert(a==1 and b==1,'large negative start')
    assert(string.find('abc','a',2147483647)==nil,'large positive start')
    a,b=string.find('a)b]c',')b]'); assert(a==2 and b==4,'literal closing delimiters')
    local nul=string.char(0)
    a,b=string.find('a'..nul..'b',nul); assert(a==2 and b==2,'implicit NUL literal')
    a,b=string.find('ab'..nul..'c1',nul..'%d'); assert(a==nil,'magic after NUL must not be literal')
    a,b=string.find('ab'..nul..'1',nul..'%d'); assert(a==3 and b==4,'magic after NUL pattern')
    a,b=string.find('a'..string.char(255)..'z',string.char(255)); assert(a==2 and b==2,'high byte literal')
    a,b=string.find(12345,34); assert(a==3 and b==4,'numeric text')
    a,b=string.find('a.b','.',1,true); assert(a==2 and b==2,'explicit plain special')
    a,b=string.find('a.b','.',1,false); assert(a==1 and b==1,'pattern special')
    a,b=string.find('abc','b','2'); assert(a==2 and b==2,'numeric string start')
    assert(not pcall(string.find,'abc','b',math.huge),'invalid init')
    local f,t,c=string.find('abc12','(%d+)'); assert(f==4 and t==5 and c=='12','pattern capture')
    assert(string.match('abc','')=='','empty match')
    assert(string.match('abc','',4)=='' and string.match('abc','',5)==nil,'empty match boundary')
    print('LUAU_LITERAL_FIND_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_LITERAL_FIND_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_LITERAL_FIND_OK");
