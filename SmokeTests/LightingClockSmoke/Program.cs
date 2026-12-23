using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var lua=new GameScript { Source="""
local l=game:GetService("Lighting")
local clockChanges, timeChanges=0,0
l:GetPropertyChangedSignal("ClockTime"):Connect(function() clockChanges=clockChanges+1 end)
l:GetPropertyChangedSignal("TimeOfDay"):Connect(function() timeChanges=timeChanges+1 end)
l:SetMinutesAfterMidnight(1470)
assert(math.abs(l:GetMinutesAfterMidnight()-30)<.001)
assert(l.ClockTime==.5 and l.TimeOfDay=="00:30:00")
l.TimeOfDay="21:30"
assert(l.ClockTime==21.5 and l:GetProperty("TimeOfDay")=="21:30:00")
l.ClockTime=6.25
assert(l.TimeOfDay=="06:15:00" and l:GetMinutesAfterMidnight()==375)
l:SetMinutesAfterMidnight(-30)
assert(l.TimeOfDay=="23:30:00")
l:SetProperty("TimeOfDay","01:02:03")
assert(l.TimeOfDay=="01:02:03")
l.TimeOfDay="25:00"
assert(l.TimeOfDay=="01:02:03")
l:SetProperty("ClockTime",24)
assert(l.ClockTime==0 and l.TimeOfDay=="00:00:00")
l.ClockTime=0
assert(clockChanges==6 and timeChanges==6)
print("LIGHTING_CLOCK_OK")
"""}; scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("LIGHTING_CLOCK_OK")||scene.Lighting.ClockTime!=0)throw new Exception(string.Join(Environment.NewLine,logs));
