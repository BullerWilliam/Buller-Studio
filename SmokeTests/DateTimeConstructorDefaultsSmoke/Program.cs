using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local origin=DateTime.fromUniversalTime(1970,1,1)
    local seconds=DateTime.fromUnixTimestamp()
    local milliseconds=DateTime.fromUnixTimestampMillis()
    assert(typeof(seconds)=='DateTime' and seconds==origin and seconds.UnixTimestampMillis==0,'omitted seconds must default to epoch')
    assert(typeof(milliseconds)=='DateTime' and milliseconds==origin and milliseconds.UnixTimestamp==0,'omitted milliseconds must default to epoch')
    assert(select('#',DateTime.fromUnixTimestamp())==1 and select('#',DateTime.fromUnixTimestampMillis())==1)
    assert(seconds:ToIsoDate()=='1970-01-01T00:00:00Z' and milliseconds:ToIsoDate()==seconds:ToIsoDate())
    assert(DateTime.fromIsoDate()==nil and DateTime.fromIsoDate('')==nil and select('#',DateTime.fromIsoDate())==1,'omitted ISO string defaults empty and is parse failure')
    assert(DateTime.fromUnixTimestamp(-1).UnixTimestampMillis==-1000)
    assert(DateTime.fromUnixTimestampMillis(1).UnixTimestampMillis==1)
    assert(DateTime.fromIsoDate('1970-01-01T00:00:00.001Z').UnixTimestampMillis==1)
    assert(not pcall(DateTime.fromUnixTimestamp,nil) and not pcall(DateTime.fromUnixTimestampMillis,nil) and not pcall(DateTime.fromIsoDate,nil),'local explicit nil convention preserved')
    assert(not pcall(DateTime.fromUnixTimestamp,1.5) and not pcall(DateTime.fromUnixTimestampMillis,1.5))
    assert(not pcall(DateTime.fromUnixTimestamp,math.huge) and not pcall(DateTime.fromUnixTimestampMillis,253402300800000))
    assert(not pcall(DateTime.fromUnixTimestamp,0,1) and not pcall(DateTime.fromIsoDate,{},1))
    print('DATETIME_CONSTRUCTOR_DEFAULTS_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("DATETIME_CONSTRUCTOR_DEFAULTS_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("DATETIME_CONSTRUCTOR_DEFAULTS_OK");
