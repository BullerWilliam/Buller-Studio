using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local nul=string.char(0)
    local t=os.date('!*t'..nul..'ignored',0)
    assert(type(t)=='table' and t.year==1970 and t.month==1 and t.day==1 and t.hour==0,'NUL ends *t format')
    assert(os.date('!%Y'..nul..'%s',0)=='1970','invalid suffix after terminator ignored')
    assert(os.date('!literal%'..nul..'Y',0)=='literal%','terminal percent before NUL')
    assert(os.date('!'..nul..'*t',0)=='','empty UTC format before NUL')
    assert(os.date(nul..'!%Y',0)=='','empty local format before NUL')
    assert(os.date('!ø☃'..nul..'tail',0)=='ø☃','ordinary Unicode prefix preserved')
    assert(os.date(123,0)=='123' and os.date('!%%',0)=='%','ordinary format and coercion')
    assert(not pcall(os.date,'!%s'..nul,0),'invalid prefix still fails')
    assert(os.date('!%Y'..nul,253402300800)==nil,'invalid timestamp still nil')
    print('LUAU_OS_DATE_FORMAT_BOUNDARY_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_OS_DATE_FORMAT_BOUNDARY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_OS_DATE_FORMAT_BOUNDARY_OK");
