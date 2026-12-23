using BullerStudio.Models;
using BullerStudio.Services;
using System.Globalization;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(DateTime)=="table" and type(DateTime.now)=="function","DateTime datatype absent")
    local epoch=DateTime.fromUniversalTime()
    assert(typeof(epoch)=="DateTime" and epoch.UnixTimestamp==0 and epoch.UnixTimestampMillis==0)
    assert(epoch==DateTime.fromUnixTimestamp(0) and epoch==DateTime.fromUnixTimestampMillis(0) and epoch~=DateTime.fromUnixTimestampMillis(1))
    assert(tostring(epoch)=="0" and epoch:ToIsoDate()=="1970-01-01T00:00:00Z")
    local leap=DateTime.fromUniversalTime(2024.9,2,29,12,34,56,789)
    assert(leap.UnixTimestampMillis==1709210096789 and leap.UnixTimestamp==1709210096,"exact leap timestamp")
    local t=leap:ToUniversalTime()
    assert(t.Year==2024 and t.Month==2 and t.Day==29 and t.Hour==12 and t.Minute==34 and t.Second==56 and t.Millisecond==789)
    assert(DateTime.fromUniversalTime(t.Year,t.Month,t.Day,t.Hour,t.Minute,t.Second,t.Millisecond)==leap)
    t.Year=1
    assert(leap:ToUniversalTime().Year==2024,"calendar copy")
    assert(tostring(leap)=="1709210096789" and leap:ToIsoDate()=="2024-02-29T12:34:56.789Z")
    assert(DateTime.fromIsoDate(leap:ToIsoDate())==leap and DateTime.fromIsoDate("2024-02-29T12:34:56.7Z").UnixTimestampMillis==1709210096700)
    assert(DateTime.fromIsoDate("2024-02-29T12:34:56Z").UnixTimestamp==1709210096)
    assert(DateTime.fromIsoDate("2023-02-29T12:34:56Z")==nil and DateTime.fromIsoDate("nonsense")==nil and DateTime.fromIsoDate("2024-02-29T12:34:56+01:00")==nil)
    local before=DateTime.fromUnixTimestampMillis(-1)
    assert(before.UnixTimestamp==-1 and before:ToIsoDate()=="1969-12-31T23:59:59.999Z")
    assert(DateTime.fromUniversalTime(1970,1,1,0,0,0,-.5)==before,"negative fractional millisecond floors")
    assert(DateTime.fromUniversalTime(1970,1,1,-1.2).UnixTimestampMillis==-7200000)
    assert(DateTime.fromUniversalTime(1970,1,1,0,90).UnixTimestamp==5400)
    assert(DateTime.fromUniversalTime(1970,1,1,0,0,-10).UnixTimestamp==-10)
    assert(DateTime.fromUniversalTime(1970,1,1,23,59,60):ToIsoDate()=="1970-01-02T00:00:00Z")
    assert(DateTime.fromUnixTimestampMillis(-17987443200000):ToUniversalTime().Year==1400)
    assert(DateTime.fromUnixTimestampMillis(253402300799999):ToIsoDate()=="9999-12-31T23:59:59.999Z")
    assert(not pcall(DateTime.fromUnixTimestampMillis,253402300800000) and not pcall(DateTime.fromUnixTimestampMillis,-17987443200001))
    assert(not pcall(DateTime.fromUnixTimestampMillis,1.5) and not pcall(DateTime.fromUnixTimestamp,1.5))
    assert(not pcall(DateTime.fromUnixTimestamp,math.huge) and not pcall(DateTime.fromUnixTimestampMillis,0/0))
    assert(not pcall(DateTime.fromUniversalTime,2023,2,29) and not pcall(DateTime.fromUniversalTime,1399,12,31))
    assert(not pcall(DateTime.fromUniversalTime,2024,1,32) and not pcall(DateTime.fromUniversalTime,1400,1,1,-1))
    assert(not pcall(DateTime.fromUniversalTime,9999,12,31,24) and not pcall(DateTime.fromUniversalTime,2024,1,1,math.huge))
    assert(not pcall(DateTime.fromIsoDate,{}) and not pcall(DateTime.fromUnixTimestamp,"0"))
    local localDate=DateTime.fromLocalTime(2024,1,2,12,30,45,678)
    local localParts=localDate:ToLocalTime()
    assert(localParts.Year==2024 and localParts.Month==1 and localParts.Day==2 and localParts.Hour==12 and localParts.Minute==30 and localParts.Second==45 and localParts.Millisecond==678,"host local roundtrip")
    local u=localDate:ToUniversalTime()
    assert(DateTime.fromUniversalTime(u.Year,u.Month,u.Day,u.Hour,u.Minute,u.Second,u.Millisecond)==localDate)
    assert(not pcall(function() leap.UnixTimestampMillis=1 end) and leap.UnixTimestampMillis==1709210096789)
    assert(not pcall(leap.ToUniversalTime,{}) and not pcall(leap.ToIsoDate,leap,1))
    print("NOW:"..tostring(DateTime.now()))
    print("ROBLOX_DATETIME_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output:logs.Add);
long before=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
runtime.Run(lua.Id);
long after=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
var now=logs.SingleOrDefault(x=>x.StartsWith("NOW:",StringComparison.Ordinal));
if (!logs.Contains("ROBLOX_DATETIME_OK") || now is null || !long.TryParse(now[4..],NumberStyles.Integer,CultureInfo.InvariantCulture,out var stamp) || stamp<before || stamp>after)
    throw new Exception(string.Join(Environment.NewLine,logs));
if (TimeZoneInfo.Local.Id=="Europe/Copenhagen")
{
    var zone=new GameScript {Name="Zone",Source="""
        local winter=DateTime.fromLocalTime(2024,1,2,12)
        local summer=DateTime.fromLocalTime(2024,7,2,12)
        assert(winter:ToUniversalTime().Hour==11 and summer:ToUniversalTime().Hour==10,"host seasonal UTC offsets")
        assert(not pcall(DateTime.fromLocalTime,2024,3,31,2,30),"DST nonexistent local time")
        assert(not pcall(DateTime.fromLocalTime,2024,10,27,2,30),"DST ambiguous local time")
        print("ROBLOX_DATETIME_ZONE_OK")
        """};
    scene.Scripts.Add(zone);
    runtime.Run(zone.Id);
    if (!logs.Contains("ROBLOX_DATETIME_ZONE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine("ROBLOX_DATETIME_ZONE_OK");
}
Console.WriteLine("ROBLOX_DATETIME_OK");
