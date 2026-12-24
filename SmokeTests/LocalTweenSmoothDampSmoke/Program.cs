using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
local t=game:GetService("TweenService")
assert(type(t.SmoothDamp)=="function","SmoothDamp missing")
local x,v=t:SmoothDamp(0,10,0,.5,nil,.1)
assert(type(x)=="number" and type(v)=="number" and x>0 and x<10 and v>0)
assert(math.abs(x-10*(1-1.4*math.exp(-.4)))<1e-8)
assert(math.abs(v-16*math.exp(-.4))<1e-8)
assert(select("#",t:SmoothDamp(0,10,0,.5,nil,.1))==2)
for i=1,100 do local old=x; x,v=t:SmoothDamp(x,10,v,.5,nil,.1); assert(x>=old and x<=10) end
assert(math.abs(x-10)<1e-8 and math.abs(v)<1e-8)
local current,velocity=Vector2.zero,Vector2.zero
for i=1,100 do local old=current; current,velocity=t:SmoothDamp(current,Vector2.new(3,4),velocity,.5,2,.1); assert((current-old).Magnitude<=.20001 and velocity.Magnitude<=2.00001) end
assert((current-Vector2.new(3,4)).Magnitude<.001)
local a,b=t:SmoothDamp(Vector3.zero,Vector3.new(0,0,10),Vector3.zero,.5,math.huge,.1)
assert(typeof(a)=="Vector3" and typeof(b)=="Vector3" and a.Z>0 and b.Z>0 and a.X==0)
local c,d=t:SmoothDamp(1,10,2,.5,nil,0)
assert(c==1 and d==2)
local c,d=t:SmoothDamp(1,10,2,.5,0,.1)
assert(c==1 and d==0)
local near,vel=t:SmoothDamp(9.9,10,100,.5,nil,.1)
assert(near==10 and vel==0)
local cf,cv=CFrame.identity,CFrame.identity
local target=CFrame.new(3,4,0)*CFrame.Angles(0,math.rad(90),0)
for i=1,100 do
    local old=cf
    cf,cv=t:SmoothDamp(cf,target,cv,.5,nil,.1)
    assert(typeof(cf)=="CFrame" and typeof(cv)=="CFrame")
    assert(cf:AngleBetween(target)<=old:AngleBetween(target)+.0001)
end
assert((cf.Position-target.Position).Magnitude<.0001 and cf:AngleBetween(target)<.0001)
local start=CFrame.Angles(0,math.rad(170),0)
local finish=CFrame.Angles(0,math.rad(-170),0)
local result, speed=t:SmoothDamp(start,finish,CFrame.identity,.5,nil,.1)
assert(result:AngleBetween(finish)<start:AngleBetween(finish) and result:AngleBetween(start)<math.rad(20))
assert(result.Position==Vector3.zero and speed.Position==Vector3.zero)
local d0,v0=t:SmoothDamp(0,10,0,.5)
local d1,v1=t:SmoothDamp(0,10,0,.5,nil,1/60)
assert(d0==d1 and v0==v1)
assert(not pcall(function() t:SmoothDamp(1,Vector3.zero,0,.5) end))
assert(not pcall(function() t:SmoothDamp(1,2,0,-1) end))
assert(not pcall(function() t:SmoothDamp(1,2,0,.5,-1) end))
assert(not pcall(function() t:SmoothDamp(1,2,0,.5,nil,math.huge) end))
local run=game:GetService("RunService")
local conn
conn=run.Heartbeat:Connect(function(dt)
  local x1,v1=t:SmoothDamp(0,10,0,.5)
  local x2,v2=t:SmoothDamp(0,10,0,.5,nil,dt)
  assert(x1==x2 and v1==v2)
  conn:Disconnect()
  print("LOCAL_TWEEN_SMOOTH_DAMP_OK")
end)

""" };
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
runtime.Update(.123f);
if (!logs.SequenceEqual([$"{lua.Name} finished.","LOCAL_TWEEN_SMOOTH_DAMP_OK"])) throw new Exception(string.Join(" | ",logs));
Console.WriteLine("LOCAL_TWEEN_SMOOTH_DAMP_OK");
