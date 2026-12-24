using BullerStudio.Models;
using BullerStudio.Services;
using System.Globalization;
using System.Diagnostics;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(os.difftime(10)==10 and os.difftime(10,nil)==10)
    assert(os.difftime(1.9,0.1)==1 and os.difftime(-1.9,0.1)==-1,"time_t truncation")
    assert(os.difftime(10,-10)==20 and os.difftime("12","2")==10)
    assert(os.difftime(9007199254740991,9007199254740990)==1)
    assert(not pcall(os.difftime,1,math.huge) and not pcall(os.difftime,1,0/0))
    assert(not pcall(os.difftime,{},1) and not pcall(os.difftime))
    local first=os.clock()
    local previous=first
    local advanced=false
    for i=1,1000 do
        local now=os.clock()
        assert(now>=previous)
        if now>previous then advanced=true end
        previous=now
    end
    assert(advanced and previous>first)
    print("OS_CLOCK_FIRST:"..tostring(os.clock()))
    print("LUAU_OS_DIFFERENCE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LUAU_OS_DIFFERENCE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
var timer=Stopwatch.StartNew();
Thread.Sleep(65);
var second=new GameScript {Name="Second",Source="print('OS_CLOCK_SECOND:'..tostring(os.clock()))"};
scene.Scripts.Add(second);
runtime.Run(second.Id);
timer.Stop();
double Read(string prefix)=>double.Parse(logs.Single(x=>x.StartsWith(prefix,StringComparison.Ordinal))[prefix.Length..],CultureInfo.InvariantCulture);
double elapsed=Read("OS_CLOCK_SECOND:")-Read("OS_CLOCK_FIRST:");
if (elapsed < 0.06 || elapsed > timer.Elapsed.TotalSeconds+1.0) throw new Exception($"clock delta {elapsed}");
Console.WriteLine("LUAU_OS_CLOCK_DIFFERENCE_OK");
