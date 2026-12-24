using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local date=DateTime.fromUniversalTime(1986,9,4,20,30,25,789)
    assert(type(date.FormatUniversalTime)=="function" and type(date.FormatLocalTime)=="function","DateTime formatting absent")
    assert(date:FormatUniversalTime("YYYY-MM-DD HH:mm:ss.SSS","en-us")=="1986-09-04 20:30:25.789")
    assert(date:FormatUniversalTime("YY M MM D DD DDD DDDD d DD H HH h hh m mm s ss S SS SSS A a","en-US")=="86 9 09 4 04 247 247 4 04 20 20 8 08 30 30 25 25 7 78 789 PM pm")
    assert(date:FormatUniversalTime("MMM MMMM dd ddd dddd","en-us")=="Sep September Th Thu Thursday")
    assert(date:FormatUniversalTime("LT|LTS|L|l|LL|ll|LLL|lll|LLLL|llll","en-us")=="8:30 PM|8:30:25 PM|09/04/1986|9/4/1986|September 4, 1986|Sep 4, 1986|September 4, 1986 8:30 PM|Sep 4, 1986 8:30 PM|Thursday, September 4, 1986 8:30 PM|Thu, Sep 4, 1986 8:30 PM")
    assert(date:FormatUniversalTime("YYYY-MM-DD [at] HH:mm","da-dk")=="1986-09-04 at 20:30")
    assert(date:FormatUniversalTime("YYYY年M月D日 HH:mm","zh-cn")=="1986年9月4日 20:30")
    local midnight=DateTime.fromUniversalTime(2024,1,1)
    assert(midnight:FormatUniversalTime("DDDD d H hh A SSS","en-us")=="001 1 0 12 AM 000")
    assert(DateTime.fromUniversalTime(2024,12,31):FormatUniversalTime("DDD","en-us")=="366")
    assert(DateTime.fromUnixTimestampMillis(-1):FormatUniversalTime("YYYY-MM-DD[T]HH:mm:ss.SSS[Z]","en-us")=="1969-12-31T23:59:59.999Z")
    local wall=DateTime.fromLocalTime(2024,7,2,12,34,56,123)
    assert(wall:FormatLocalTime("YYYY-MM-DD HH:mm:ss.SSS","en-us")=="2024-07-02 12:34:56.123")
    assert(date:FormatUniversalTime("LL","da-dk")=="4. september 1986")
    assert(not pcall(date.FormatUniversalTime,date,"YYYY","unsupported"))
    assert(not pcall(date.FormatUniversalTime,date,"[bad","en-us"))
    assert(not pcall(date.FormatUniversalTime,date,"YYYY"))
    assert(not pcall(date.FormatUniversalTime,{},"YYYY","en-us"))
    assert(not pcall(date.FormatUniversalTime,date,1,"en-us"))
    print("ROBLOX_DATETIME_FORMAT_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("ROBLOX_DATETIME_FORMAT_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
if(TimeZoneInfo.Local.Id=="Europe/Copenhagen")
{
    var zone=new GameScript {Source="""
        local winter=DateTime.fromUniversalTime(2024,1,2,12)
        local summer=DateTime.fromUniversalTime(2024,7,2,12)
        assert(winter:FormatLocalTime("HH:mm","en-us")=="13:00")
        assert(summer:FormatLocalTime("HH:mm","en-us")=="14:00")
        print("ROBLOX_DATETIME_FORMAT_ZONE_OK")
        """};
    scene.Scripts.Add(zone);
    runtime.Run(zone.Id);
    if(!logs.Contains("ROBLOX_DATETIME_FORMAT_ZONE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine("ROBLOX_DATETIME_FORMAT_ZONE_OK");
}
Console.WriteLine("ROBLOX_DATETIME_FORMAT_OK");
