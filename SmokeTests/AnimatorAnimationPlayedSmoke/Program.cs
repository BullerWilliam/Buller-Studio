using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var lua = new GameScript { Source = """
local clip=Instance.new("KeyframeSequence",workspace)
clip.Name="AnimatorPlayedClip"
clip.Loop=true
Instance.new("Keyframe",clip)
local last=Instance.new("Keyframe",clip)
last.Time=.125
local function makeAnimator(name)
    local model=Instance.new("Model",workspace)
    model.Name=name
    local controller=Instance.new("AnimationController",model)
    return Instance.new("Animator",controller)
end
local a,b=makeAnimator("First"),makeAnimator("Second")
local humanoidModel=Instance.new("Model",workspace)
local h=Instance.new("Humanoid",humanoidModel)
local fallback=h.Animator
assert(typeof(a.AnimationPlayed)=="RBXScriptSignal" and typeof(fallback.AnimationPlayed)=="RBXScriptSignal","AnimationPlayed signal missing")
local animation=Instance.new("Animation",workspace)
animation.AnimationId="AnimatorPlayedClip"
local ta,tb,tf,tl,tr,th
local hitsA,hitsB,hitsF,hitsR=0,0,0,0
local stale
local ac=a.AnimationPlayed:Connect(function(track,...)
    assert(select("#",...)==0 and typeof(track)=="AnimationTrack" and track==ta and track.IsPlaying)
    hitsA=hitsA+1
    stale:Disconnect()
    print("A",hitsA)
end)
stale=a.AnimationPlayed:Connect(function() print("STALE_A") end)
local bSignal=b.AnimationPlayed
local bc=bSignal:Connect(function(track,...)
    assert(select("#",...)==0 and track==tb and track.IsPlaying)
    hitsB=hitsB+1
    print("B",hitsB)
end)
local fallbackSignal=fallback.AnimationPlayed
local fc=fallbackSignal:Connect(function(track,...)
    assert(select("#",...)==0 and (track==tf or track==tl) and track.IsPlaying)
    hitsF=hitsF+1
    print("F",hitsF)
end)
assert(typeof(ac)=="RBXScriptConnection" and ac.Connected and bc.Connected and fc.Connected)
ta=a:LoadAnimation(animation)
tb=b:LoadAnimation(animation)
tf=fallback:LoadAnimation(animation)
tl=h:LoadAnimation(animation)
assert(ta and tb and tf and tl and tf~=tl)
task.wait(.05)
assert(hitsA==0 and hitsB==0 and hitsF==0)
ta:Play()
tb:Play()
tf:Play()
tl:Play()
task.wait(.05)
assert(hitsA==1 and hitsB==1 and hitsF==2 and not stale.Connected)
task.wait(.3)
assert(hitsA==1 and hitsB==1 and hitsF==2,"loop generated extra AnimationPlayed")
ta:Play()
task.wait(.05)
assert(hitsA==2)
ta:Stop()
task.wait(.05)
assert(hitsA==2)
local actual=Instance.new("Animator",h)
assert(h.Animator==actual and actual~=fallback)
local actualSignal=actual.AnimationPlayed
local rc=actualSignal:Connect(function(track,...)
    assert(select("#",...)==0 and (track==tr or track==th) and track.IsPlaying)
    hitsR=hitsR+1
    print("R",hitsR)
end)
tr=actual:LoadAnimation(animation)
th=h:LoadAnimation(animation)
tr:Play()
th:Play()
tf:Play()
task.wait(.05)
assert(hitsR==2 and hitsF==3,"fallback/direct owner changed")
ac:Disconnect()
ta:Play()
task.wait(.05)
assert(hitsA==2 and not ac.Connected)
tb:Play()
b:Destroy()
assert(not bc.Connected and bSignal:Connect(function() print("STALE_B") end)==nil)
tb:Play()
task.wait(.05)
assert(hitsB==1)
humanoidModel:Destroy()
assert(not rc.Connected and not fc.Connected)
assert(actualSignal:Connect(function() print("STALE_R") end)==nil and fallbackSignal:Connect(function() print("STALE_F") end)==nil)
tf:Play()
tr:Play()
task.wait(.05)
assert(hitsF==3 and hitsR==2)
print("ANIMATOR_ANIMATION_PLAYED_OK")
""" };
project.Scripts.Add(lua);
var stateNode = new SceneNode { Type = "ModuleScript", Name = "AnimatorOwnerState" };
var observer = new SceneNode { Type = "Script", Name = "AnimatorObserver" };
project.ReplicatedStorage.Children.Add(stateNode);
project.ServerScriptService.Children.Add(observer);
project.Scripts.Add(new GameScript { Id = stateNode.Id, Name = stateNode.Name, Source = "return {}" });
project.Scripts.Add(new GameScript { Id = observer.Id, Name = observer.Name, Source = """
local state=require(game.ReplicatedStorage.AnimatorOwnerState)
local observerAnimator=workspace.First:FindFirstChildOfClass("AnimationController"):FindFirstChildOfClass("Animator")
state.connection=observerAnimator.AnimationPlayed:Connect(function() print("STALE_OWNER") end)
assert(state.connection.Connected)
print("OWNER_READY")
""" });
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(lua.Id);
runtime.Run(observer.Id);
var disabler = new GameScript { Source = "game.ServerScriptService.AnimatorObserver:SetProperty('Enabled',false);local state=require(game.ReplicatedStorage.AnimatorOwnerState);assert(not state.connection.Connected);print('OWNER_CLEARED')" };
project.Scripts.Add(disabler);
runtime.Run(disabler.Id);
for (var index=0; index<60; index++) runtime.Update(.05f);
string[] expected = ["OWNER_READY","OWNER_CLEARED","A\t1","B\t1","F\t1","F\t2","A\t2","R\t1","R\t2","F\t3","ANIMATOR_ANIMATION_PLAYED_OK"];
var actual = logs.Where(s=>!s.EndsWith(" finished.",StringComparison.Ordinal)).ToArray();
if (!actual.SequenceEqual(expected)) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("ANIMATOR_ANIMATION_PLAYED_OK");
