using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var owner=new SceneNode{Type="Script",Name="LegacyOwner"}; scene.ServerScriptService.Children.Add(owner);
var script=new GameScript{Id=owner.Id,Name=owner.Name,Source="""
assert(type(spawn)=='function' and type(delay)=='function','legacy scheduler globals absent')
local start=time()
assert(select('#',spawn(function(...)
    local waited,host=...; assert(select('#',...)==2 and waited>=.029 and math.abs(waited-(time()-start))<.0001 and math.abs(host-elapsedTime())<.2)
    print('LEGACY_SPAWN_OK')
end))==0)
assert(select('#',delay(.05,function(waited,host) assert(waited>=.05 and math.abs(waited-(time()-start))<.0001 and math.abs(host-elapsedTime())<.2); print('LEGACY_DELAY_OK') end))==0)
assert(select('#',delay(0,function() assert(time()-start>=.029); print('LEGACY_ZERO_DELAY_OK') end))==0)
assert(not pcall(spawn,123) and not pcall(delay,'bad',function()end) and not pcall(delay,.1,false) and not pcall(wait,math.huge) and not pcall(wait,0/0))
task.spawn(function()
    local values=table.pack(task.wait(.009)); assert(values.n==1 and values[1]>=.009)
    local inner=time(); spawn(function(waited) assert(time()-inner>=.029 and waited>=.029); print('NESTED_LEGACY_OK') end)
    print('TASK_WAIT_OK')
end)
task.spawn(function()
    local values=table.pack(wait()); assert(values.n==2 and values[1]>=.029 and math.abs(values[2]-elapsedTime())<.2)
    print('LEGACY_WAIT_OK')
end)
print('LEGACY_CALLER_OK')
"""};scene.Scripts.Add(script);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(script.Id);
void Require(params string[] markers){foreach(var marker in markers)if(!logs.Contains(marker))throw new Exception(string.Join(Environment.NewLine,logs));}
void Absent(params string[] markers){foreach(var marker in markers)if(logs.Contains(marker))throw new Exception("Early marker: "+marker+"\n"+string.Join(Environment.NewLine,logs));}
Require("LEGACY_CALLER_OK");Absent("LEGACY_SPAWN_OK","LEGACY_DELAY_OK","LEGACY_WAIT_OK","NESTED_LEGACY_OK","LEGACY_ZERO_DELAY_OK");
runtime.Update(.01f);Require("TASK_WAIT_OK");Absent("LEGACY_SPAWN_OK","LEGACY_DELAY_OK","LEGACY_WAIT_OK","NESTED_LEGACY_OK","LEGACY_ZERO_DELAY_OK");
runtime.Update(.01f);Absent("LEGACY_SPAWN_OK","LEGACY_WAIT_OK","NESTED_LEGACY_OK","LEGACY_ZERO_DELAY_OK");
runtime.SetSimulationPaused(true);runtime.Update(.25f);Absent("LEGACY_SPAWN_OK","LEGACY_WAIT_OK","LEGACY_ZERO_DELAY_OK");
runtime.SetSimulationPaused(false);runtime.Update(.011f);Require("LEGACY_SPAWN_OK","LEGACY_WAIT_OK","LEGACY_ZERO_DELAY_OK");Absent("LEGACY_DELAY_OK","NESTED_LEGACY_OK");
runtime.Update(.01f);Require("NESTED_LEGACY_OK");Absent("LEGACY_DELAY_OK");
runtime.Update(.01f);Require("LEGACY_DELAY_OK");
if(logs.Any(x=>x.StartsWith("LegacyOwner:")))throw new Exception(string.Join(Environment.NewLine,logs));
var stale=new GameScript{Id=owner.Id,Name=owner.Name,Source="delay(.1,function() error('STALE_LEGACY') end)"};scene.Scripts.Remove(script);scene.Scripts.Add(stale);runtime.Run(stale.Id);
var killer=new GameScript{Source="game.ServerScriptService.LegacyOwner:Destroy()"};scene.Scripts.Add(killer);runtime.Run(killer.Id);runtime.Update(.25f);
if(logs.Any(x=>x.Contains("STALE_LEGACY")))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("ROBLOX_LEGACY_SCHEDULER_OK");
