using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var memory=new SceneNode { Type="ModuleScript",Name="ActiveIds" };
scene.ReplicatedStorage.Children.Add(memory);
scene.Scripts.Add(new GameScript { Id=memory.Id,Name=memory.Name,Source="return {}" });
var lua=new GameScript { Source="""
local p=game:GetService("AnimationClipProvider")
local q=game:GetService("KeyframeSequenceProvider")
assert(type(p.RegisterActiveAnimationClip)=="function","RegisterActiveAnimationClip missing")
assert(type(q.RegisterActiveKeyframeSequence)=="function","RegisterActiveKeyframeSequence missing")
local s=Instance.new("KeyframeSequence")
s.Name="ActiveClip"
s.Loop=true
s.Priority=Enum.AnimationPriority.Action
local first=Instance.new("Keyframe",s)
first.Name="First"
first.Time=0
local middle=Instance.new("Keyframe",s)
middle.Name="Mid"
middle.Time=.25
local marker=Instance.new("KeyframeMarker",middle)
marker.Name="ActiveMarker"
marker.Value="snapshot-value"
local last=Instance.new("Keyframe",s)
last.Name="Last"
last.Time=.75
local a=p:RegisterActiveAnimationClip(s)
local b=q:RegisterActiveKeyframeSequence(s)
local regular=p:RegisterAnimationClip(s)
assert(type(a)=="string" and string.find(a,"active://buller-local-",1,true)==1)
assert(type(b)=="string" and string.find(b,"active://buller-local-",1,true)==1 and b~=a)
assert(string.find(regular,"buller-animation://",1,true)==1 and regular~=a and regular~=b)
assert(not pcall(function() p:RegisterActiveAnimationClip(workspace) end))
assert(not pcall(function() q:RegisterActiveKeyframeSequence(s,1) end))
local curve=Instance.new("CurveAnimation")
assert(not pcall(function() p:RegisterActiveAnimationClip(curve) end))
curve:Destroy()
local copy=q:GetKeyframeSequenceAsync(a)
assert(copy~=s and copy.Parent==nil and copy.Name=="ActiveClip" and copy.Loop and copy.Last.Time==.75)
copy.Last.Time=5
copy:Destroy()
last.Time=4
marker.Value="changed"
s:Destroy()
assert(not pcall(function() p:RegisterActiveAnimationClip(s) end))
for _,id in ipairs({a,b,regular}) do
    local c=p:GetAnimationClipAsync(id)
    assert(c.Parent==nil and c.Last.Time==.75 and c.Mid.ActiveMarker.Value=="snapshot-value")
    c:Destroy()
end
local invalid="active://not-local-registered"
local nameCollision=Instance.new("KeyframeSequence",workspace)
nameCollision.Name=invalid
local child=Instance.new("Keyframe",nameCollision)
child.Time=1
assert(not pcall(function() p:GetAnimationClipAsync(invalid) end))
assert(not pcall(function() q:GetKeyframeSequenceAsync(invalid) end))
local model=Instance.new("Model",workspace)
local animator=Instance.new("Animator",Instance.new("AnimationController",model))
local anim=Instance.new("Animation",workspace)
anim.AnimationId=invalid
assert(animator:LoadAnimation(anim)==nil)
local firstAnim=Instance.new("Animation",workspace)
firstAnim.AnimationId=a
local secondAnim=Instance.new("Animation",workspace)
secondAnim.AnimationId=b
local x=animator:LoadAnimation(firstAnim)
local y=animator:LoadAnimation(secondAnim)
assert(x~=nil and y~=nil and x~=y and math.abs(x.Length-.75)<.001 and math.abs(y.Length-.75)<.001)
assert(x.Looped and y.Looped and x.Priority==Enum.AnimationPriority.Action)
local count=0
x:GetMarkerReachedSignal("ActiveMarker"):Connect(function(v) assert(v=="snapshot-value");count=count+1 end)
y:GetMarkerReachedSignal("ActiveMarker"):Connect(function(v) assert(v=="snapshot-value");count=count+1 end)
x:Play(0)
y:Play(0)
task.wait(.4)
assert(count==2 and animator:GetTrackByAnimationId(a)==x and animator:GetTrackByAnimationId(b)==y)
x:Stop()
y:Stop()
local ids=require(game.ReplicatedStorage.ActiveIds)
ids.a=a
ids.b=b
ids.regular=regular
print("ACTIVE_PLAYBACK_OK")
local small=Instance.new("KeyframeSequence")
for i=1,125 do
    local id=(i%2==0) and p:RegisterActiveAnimationClip(small) or q:RegisterKeyframeSequence(small)
    assert(type(id)=="string")
end
assert(not pcall(function() q:RegisterActiveKeyframeSequence(small) end))
assert(not pcall(function() p:RegisterAnimationClip(small) end))
small:Destroy()
print("ACTIVE_SHARED_LIMIT_OK")
""" };
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
for(var i=0;i<20;i++)runtime.Update(.05f);
if(!logs.SequenceEqual(["ACTIVE_PLAYBACK_OK","ACTIVE_SHARED_LIMIT_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(" | ",logs));
lua.Source="""
local p=game:GetService("AnimationClipProvider")
local q=game:GetService("KeyframeSequenceProvider")
local ids=require(game.ReplicatedStorage.ActiveIds)
for _,id in ipairs({ids.a,ids.b,ids.regular}) do
    assert(type(id)=="string")
    assert(not pcall(function() p:GetAnimationClipAsync(id) end))
    assert(not pcall(function() q:GetKeyframeSequenceAsync(id) end))
end
local model=Instance.new("Model",workspace)
local animator=Instance.new("Animator",Instance.new("AnimationController",model))
local anim=Instance.new("Animation",workspace)
anim.AnimationId=ids.a
assert(animator:LoadAnimation(anim)==nil)
local new=p:RegisterActiveAnimationClip(Instance.new("KeyframeSequence"))
assert(string.find(new,"active://buller-local-",1,true)==1 and new~=ids.a)
print("ACTIVE_RESET_OK")
""";
logs.Clear();runtime.RunAll();
if(!logs.Contains("ACTIVE_RESET_OK"))throw new Exception(string.Join(" | ",logs));
Console.WriteLine("LOCAL_ACTIVE_ANIMATION_OK");
