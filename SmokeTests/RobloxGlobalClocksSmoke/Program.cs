using BullerStudio.Models;
using BullerStudio.Services;
using System.Diagnostics;

var scene = new GameProject();
var module = new SceneNode { Type="ModuleScript",Name="ClockState" };
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript { Id=module.Id,Name=module.Name,Source="return {}" });
var setup = new GameScript { Name="ClockSetup", Source="""
assert(type(time)=='function' and type(tick)=='function' and type(elapsedTime)=='function','clock globals absent')
local state=require(game.ReplicatedStorage.ClockState)
assert(time()==0,'initial game time')
assert(math.abs(tick()-os.time())<2,'Unix clock')
assert(elapsedTime()>=0,'host elapsed')
state.startElapsed=elapsedTime(); state.startTick=tick()
state.stepped=0; state.heartbeat=0
local rs=game:GetService('RunService')
rs.Stepped:Connect(function(t,dt)
    assert(time()==t,'stepped timestamp')
    assert(dt>0)
    state.stepped=state.stepped+1
end)
rs.Heartbeat:Connect(function(dt)
    assert(time()>0 and dt>0)
    state.heartbeat=state.heartbeat+1
end)
print('GLOBAL_CLOCK_SETUP_OK')
""" };
scene.Scripts.Add(setup);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);
void RunCheck(string source)
{
    var lua = new GameScript { Name="ClockCheck", Source="local state=require(game.ReplicatedStorage.ClockState); "+source };
    scene.Scripts.Add(lua); runtime.Run(lua.Id);scene.Scripts.Remove(lua);
    if(logs.Any(line=>line.StartsWith("ClockCheck:")||line.StartsWith("ClockSetup:")))throw new Exception(string.Join(Environment.NewLine,logs));
}
runtime.Run(setup.Id);
if(!logs.Contains("GLOBAL_CLOCK_SETUP_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
runtime.Update(.125f);
RunCheck("assert(time()==.125 and state.stepped==1 and state.heartbeat==1); state.beforePause=elapsedTime(); state.tickBeforePause=tick()");
runtime.SetSimulationPaused(true); Thread.Sleep(60); runtime.Update(.25f);
RunCheck("assert(time()==.125 and state.stepped==1 and state.heartbeat==1); assert(elapsedTime()>state.beforePause and tick()>state.tickBeforePause); state.beforeReset=elapsedTime()");
runtime.SetSimulationPaused(false);runtime.UpdateBeforePhysics(.125f);
RunCheck("assert(time()==.25 and state.stepped==2 and state.heartbeat==1)");
runtime.UpdateAfterPhysics(.125f);
RunCheck("assert(time()==.25 and state.heartbeat==2 and elapsedTime()>=state.beforeReset); print('PRE_RESET_OK')");
runtime.RunAll();
if(logs.Count(line=>line=="GLOBAL_CLOCK_SETUP_OK")!=2)throw new Exception(string.Join(Environment.NewLine,logs));
RunCheck("assert(time()==0 and state.stepped==0 and state.heartbeat==0); assert(elapsedTime()>=state.beforeReset); print('GLOBAL_CLOCK_VALUES',elapsedTime(),tick()); print('ROBLOX_GLOBAL_CLOCKS_OK')");
if(!logs.Contains("ROBLOX_GLOBAL_CLOCKS_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var values=logs.Single(line=>line.StartsWith("GLOBAL_CLOCK_VALUES\t")).Split('\t');
using var process=Process.GetCurrentProcess();
var hostSeconds=(DateTime.UtcNow-process.StartTime.ToUniversalTime()).TotalSeconds;
var wallSeconds=(DateTimeOffset.UtcNow-DateTimeOffset.UnixEpoch).TotalSeconds;
var invariant=System.Globalization.CultureInfo.InvariantCulture;
if(!double.TryParse(values[1],invariant,out var elapsed)||!double.TryParse(values[2],invariant,out var tick)||Math.Abs(elapsed-hostSeconds)>2||Math.Abs(tick-wallSeconds)>2)throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("ROBLOX_GLOBAL_CLOCKS_OK");
