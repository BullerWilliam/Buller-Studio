using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local date = DateTime.fromUniversalTime(1986,9,4,20,30,25,789)
    assert(date:FormatUniversalTime('LT|LTS|L|l|LL|ll|LLL|lll|LLLL|llll','zh-cn') == '20:30|20:30:25|1986/09/04|1986/9/4|1986年9月4日|1986年9月4日|1986年9月4日晚上8点30分|1986年9月4日 20:30|1986年9月4日星期四晚上8点30分|1986年9月4日星期四 20:30', 'documented Chinese composite examples')
    assert(date:FormatUniversalTime('MMM MMMM dd ddd dddd A a','ZH-CN') == '9月 九月 四 周四 星期四 晚上 晚上')
    assert(DateTime.fromUniversalTime(2024,11,3,0):FormatUniversalTime('MMMM dddd A h','zh-cn') == '十一月 星期日 凌晨 12')
    local times = {{0,0,'凌晨'},{5,59,'凌晨'},{6,0,'早上'},{8,59,'早上'},{9,0,'上午'},{11,29,'上午'},{11,30,'中午'},{12,29,'中午'},{12,30,'下午'},{17,59,'下午'},{18,0,'晚上'},{23,59,'晚上'}}
    for _, t in ipairs(times) do
        local value = DateTime.fromUniversalTime(2024,1,1,t[1],t[2])
        assert(value:FormatUniversalTime('A a','zh-cn') == t[3]..' '..t[3])
    end
    assert(date:FormatUniversalTime('YYYY年MM月DD日 [Hello] HH:mm:ss.SSS','zh-cn') == '1986年09月04日 Hello 20:30:25.789')
    local localTime = DateTime.fromLocalTime(2024,7,2,20,30,25)
    assert(localTime:FormatLocalTime('LLLL','zh-cn') == '2024年7月2日星期二晚上8点30分')
    assert(not pcall(date.FormatUniversalTime,date,'LL','xx-xx'))
    assert(not pcall(date.FormatUniversalTime,date,'bad','zh-cn'))
    print('ROBLOX_DATETIME_CHINESE_FORMAT_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("ROBLOX_DATETIME_CHINESE_FORMAT_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("ROBLOX_DATETIME_CHINESE_FORMAT_OK");
