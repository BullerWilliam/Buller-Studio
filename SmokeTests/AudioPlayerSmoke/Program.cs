using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
const string authoring = """
local player=Instance.new('AudioPlayer',workspace)
assert(player.ClassName=='AudioPlayer' and player.Asset=='')
local properties={'Asset','AutoLoad','AutoPlay','Looping','Volume','PlaybackSpeed','TimePosition','PlaybackRegion','LoopRegion'}
local counts={}
for _,name in ipairs(properties) do counts[name]=0; player:GetPropertyChangedSignal(name):Connect(function() counts[name]=counts[name]+1 end) end
local function countAll(expected)
  for _,name in ipairs(properties) do assert(counts[name]==expected,name..' change count '..counts[name]..' expected '..expected) end
end
-- Synthetic reference only; the local runtime does not fetch or decode it.
player.Asset='rbxassetid://424242'; player.AutoLoad=true; player.AutoPlay=true; player.Looping=true
player.Volume=.75; player.PlaybackSpeed=1.5; player.TimePosition=2.25
player.PlaybackRegion=NumberRange.new(1,10); player.LoopRegion=NumberRange.new(2,8)
task.wait(); countAll(1)
assert(player.Asset=='rbxassetid://424242' and player.AutoLoad and player.AutoPlay and player.Looping)
assert(player.Volume==.75 and player.PlaybackSpeed==1.5 and player.TimePosition==2.25)
assert(player.PlaybackRegion.Min==1 and player.PlaybackRegion.Max==10 and player.LoopRegion.Min==2 and player.LoopRegion.Max==8)
assert(rawget(player,'Asset')==nil and rawget(player,'Volume')==nil and rawget(player,'PlaybackRegion')==nil,'API writes leave no raw field shadows')
-- Equal writes through all supported paths must not signal.
player.Asset='rbxassetid://424242'; player:SetProperty('AutoLoad',true); SetProperty(player,'AutoPlay',true); player.Looping=true
player.Volume=.75; SetProperty(player,'PlaybackSpeed',1.5); player.TimePosition=2.25
player.PlaybackRegion=NumberRange.new(1,10); SetProperty(player,'LoopRegion',NumberRange.new(2,8))
task.wait(); countAll(1)
-- Different values after a frame produce exactly one further signal per property.
player.Asset='rbxassetid://515151'; player.AutoLoad=false; player.AutoPlay=false; player.Looping=false
player.Volume=1.25; player.PlaybackSpeed=2; player.TimePosition=4
player.PlaybackRegion=NumberRange.new(3,12); player.LoopRegion=NumberRange.new(4,9)
task.wait(); countAll(2)
assert(not pcall(function() player.Volume=true end) and not pcall(function() player.PlaybackSpeed=math.huge end))
assert(not pcall(function() player.TimePosition=-1 end) and not pcall(function() player.TimePosition=1e300 end),'reject non-finite float representation')
assert(not pcall(function() player.PlaybackRegion='bad' end) and not pcall(function() player.LoopRegion={Min=1,Max=4} end),'strict typed NumberRange')
local fake=setmetatable({Min=1,Max=4},{__type='NumberRange'})
assert(not pcall(function() player.PlaybackRegion=fake end),'metatable-shaped table is not NumberRange')
assert(not pcall(function() player.IsPlaying=true end) and not pcall(function() player.IsReady=true end),'no fabricated playback state')
local fader=Instance.new('AudioFader',workspace)
local wire=Instance.new('Wire',workspace); wire.SourceInstance=player; wire.SourceName='Output'; wire.TargetInstance=fader; wire.TargetName='Input'
assert(player:GetOutputPins()[1]=='Output' and #player:GetInputPins()==0)
assert(wire.Connected and player:GetConnectedWires('Output')[1]==wire,'graph topology metadata')
local copy=player:Clone(); copy.Name='AudioCopy'; copy.Parent=workspace
assert(copy.Asset==player.Asset and copy.Volume==player.Volume and copy.PlaybackRegion.Max==12 and copy:GetOutputPins()[1]=='Output')
print('AUDIO_PLAYER_AUTHORING_OK')
""";
await Run(scene, authoring, "AUDIO_PLAYER_AUTHORING_OK");
var folder = Path.Combine(Path.GetTempPath(), "buller-audioplayer-" + Guid.NewGuid().ToString("N"));
scene.ProjectPath = folder;
try
{
    await GameProjectStore.SaveAsync(scene);
    var loaded = await GameProjectStore.LoadAsync(folder);
    var fresh = """
local p=workspace.AudioPlayer
local clone=workspace.AudioCopy
assert(p.Asset=='rbxassetid://515151' and not p.AutoLoad and not p.AutoPlay and not p.Looping)
assert(p.Volume==1.25 and p.PlaybackSpeed==2 and p.TimePosition==4)
assert(p.PlaybackRegion.Min==3 and p.PlaybackRegion.Max==12 and p.LoopRegion.Min==4 and p.LoopRegion.Max==9)
assert(clone.Asset==p.Asset and clone.Volume==p.Volume and clone.PlaybackRegion.Max==12)
assert(workspace.Wire.Connected and p:GetConnectedWires('Output')[1]==workspace.Wire,'disk-reloaded graph metadata')
assert(not pcall(function() p.IsPlaying=true end),'playback remains unsupported after reload')
print('AUDIO_PLAYER_DISK_RELOAD_OK')
""";
    await Run(loaded, fresh, "AUDIO_PLAYER_DISK_RELOAD_OK");
}
finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }

static Task Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    var runtime = new LuaXRuntime(scene, output: logs.Add);
    runtime.Run(script.Id); for (var frame=0; frame<10; frame++) runtime.Update(.1f);
    if (!logs.Contains(sentinel)) throw new Exception($"Expected {sentinel}; logs: {string.Join(Environment.NewLine, logs)}");
    Console.WriteLine(sentinel);
    return Task.CompletedTask;
}
