using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local date=DateTime.fromUniversalTime(1986,9,4,20,30,25,789)
    assert(date:FormatUniversalTime('MMMM dddd','da-dk')=='september torsdag','Danish names')
    assert(date:FormatUniversalTime('LT|LTS|L|l|LL|ll|LLL|lll|LLLL|llll','DA-DK')=='20:30|20:30:25|04.09.1986|4.9.1986|4. september 1986|4. sep 1986|4. september 1986 20:30|4. sep 1986 20:30|torsdag d. 4. september 1986 kl. 20:30|tor d. 4. sep 1986 kl. 20:30')
    assert(date:FormatUniversalTime('MMM dd ddd A a','da-dk')=='sep to tor PM pm')
    local sunday=DateTime.fromUniversalTime(2024,11,3,0)
    assert(sunday:FormatUniversalTime('MMMM MMM dd ddd dddd A a','da-dk')=='november nov sø søn søndag AM am')
    assert(date:FormatUniversalTime('YYYY-MM-DD [kl.] HH:mm:ss.SSS','da-dk')=='1986-09-04 kl. 20:30:25.789')
    local localTime=DateTime.fromLocalTime(2024,7,2,20,30,25)
    assert(localTime:FormatLocalTime('LLLL','da-dk')=='tirsdag d. 2. juli 2024 kl. 20:30')
    assert(not pcall(date.FormatUniversalTime,date,'bad','da-dk'))
    assert(not pcall(date.FormatUniversalTime,date,'LL','xx-xx'))
    print('ROBLOX_DATETIME_DANISH_FORMAT_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("ROBLOX_DATETIME_DANISH_FORMAT_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
if (TimeZoneInfo.Local.Id == "Europe/Copenhagen") {
    var zone = new GameScript {Source="""
        assert(DateTime.fromUniversalTime(2024,1,2,12):FormatLocalTime('LT','da-dk')=='13:00')
        assert(DateTime.fromUniversalTime(2024,7,2,12):FormatLocalTime('LT','da-dk')=='14:00')
        print('ROBLOX_DATETIME_DANISH_ZONE_OK')
        """};
    scene.Scripts.Add(zone);
    new LuaXRuntime(scene, output:logs.Add).Run(zone.Id);
    if (!logs.Contains("ROBLOX_DATETIME_DANISH_ZONE_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
}
Console.WriteLine("ROBLOX_DATETIME_DANISH_FORMAT_OK");
