using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(os.time({year=1970,month=1,day=1,hour=0})==0,"UTC epoch")
    assert(os.time({year=1970,month=1,day=1})==43200,"default hour noon")
    assert(os.time({year=2024,month=2,day=29,hour=12,min=34,sec=56})==1709210096,"UTC leap date")
    assert(os.time({year=2024,month=7,day=2,hour=12,isdst=true})==1719921600,"UTC independent of DST")
    assert(os.time({year=2024,month=13,day=1,hour=0})==1735689600,"month rollover")
    assert(os.time({year=2024,month=2,day=30,hour=0})==1709251200,"day rollover")
    assert(os.time({year=1970,month=1,day=2,hour=-24})==0,"negative hours")
    assert(os.time({year=1970,month=1,day=1,hour=0,min=90,sec=60})==5460,"minute second rollover")
    assert(os.time({year=1970,month=1,day=1,hour=0,sec=-1})==nil,"before epoch")
    assert(os.time({year=1969,month=12,day=31,hour=23})==nil,"negative calendar")
    assert(os.time({year="1970",month="1",day=1.9,hour=0.9})==0,"numeric coercion truncation")
    assert(os.time({year=1970,month=1,day=1,hour="invalid"})==43200,"invalid optional field defaults")
    assert(not pcall(os.time,{month=1,day=1}) and not pcall(os.time,{year=1970,month=1}))
    assert(not pcall(os.time,"invalid"))
    local calendar=setmetatable({month=1,day=1},{__index={year=1970}})
    assert(not pcall(os.time,calendar),"raw required fields")
    local stamp=os.time()
    assert(stamp==math.floor(stamp) and math.abs(stamp-DateTime.now().UnixTimestamp)<=1)
    assert(math.abs(os.time(nil)-stamp)<=1)
    print("LUAU_OS_TIME_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LUAU_OS_TIME_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_OS_TIME_OK");
