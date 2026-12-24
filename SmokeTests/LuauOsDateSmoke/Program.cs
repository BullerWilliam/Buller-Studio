using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local stamp=1709210096
    assert(os.date("!%Y-%m-%d %H:%M:%S",stamp)=="2024-02-29 12:34:56")
    assert(os.date("!%j %U %W %w %z",stamp)=="060 08 09 4 +0000","day/week/offset format")
    assert(os.date("!%a %A %b %B %d %I %p %y %%",stamp)=="Thu Thursday Feb February 29 12 PM 24 %")
    assert(os.date("!%c|%x|%X",stamp)=="Thu Feb 29 12:34:56 2024|02/29/24|12:34:56")
    local d=os.date("!*t",stamp)
    assert(d.year==2024 and d.month==2 and d.day==29 and d.hour==12 and d.min==34 and d.sec==56)
    assert(d.wday==5 and d.yday==60 and d.isdst==false)
    local first=os.date("!*t",0)
    assert(first.year==1970 and first.month==1 and first.day==1 and first.hour==0 and first.wday==5 and first.yday==1)
    assert(os.date("!%U %W",1704067200)=="00 01","week starts")
    assert(not pcall(os.date,"!%s",0),"reject unsupported specifier")
    assert(os.date("*t",-1)==nil and os.date("!%Y",253402300800)==nil)
    assert(os.date("!%Y",0.9)=="1970" and os.date("!",0)=="")
    assert(os.date("!%",0)=="%" and os.date("!%Z",0)=="UTC")
    assert(os.date("!%Y-%m-%d %H:%M:%S",-1)=="1969-12-31 23:59:59")
    print("LUAU_OS_DATE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LUAU_OS_DATE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
if(TimeZoneInfo.Local.Id=="Europe/Copenhagen")
{
    var zone=new GameScript {Source="""
        local winter=1704196800
        local summer=1719921600
        assert(os.date("%H:%M %z",winter)=="13:00 +0100")
        assert(os.date("%H:%M %z",summer)=="14:00 +0200")
        assert(not os.date("*t",winter).isdst and os.date("*t",summer).isdst)
        print("LUAU_OS_DATE_ZONE_OK")
        """};
    scene.Scripts.Add(zone);
    runtime.Run(zone.Id);
    if(!logs.Contains("LUAU_OS_DATE_ZONE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine("LUAU_OS_DATE_ZONE_OK");
}
Console.WriteLine("LUAU_OS_DATE_OK");
