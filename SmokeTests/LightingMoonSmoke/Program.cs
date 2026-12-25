using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var script = new GameScript { Source = """
local lighting=game:GetService('Lighting')
local function verifyApproximation()
  local sun=lighting:GetSunDirection()
  local moon=lighting:GetMoonDirection()
  assert(typeof(sun)=='Vector3' and typeof(moon)=='Vector3')
  assert(math.abs(sun.Magnitude-1)<.00001 and math.abs(moon.Magnitude-1)<.00001)
  assert(moon.X==moon.X and moon.Y==moon.Y and moon.Z==moon.Z,'finite components')
  assert((moon+sun).Magnitude<.00001,'documented local opposite-sun approximation')
end
verifyApproximation()
local times={0,6,12,18,23.5}
for _,hour in ipairs(times) do lighting.ClockTime=hour; verifyApproximation() end
lighting.TimeOfDay='18:00:00'; assert(lighting.ClockTime==18); verifyApproximation()
lighting:SetMinutesAfterMidnight(1470); assert(lighting.ClockTime==.5 and lighting.TimeOfDay=='00:30:00'); verifyApproximation()
lighting:SetMinutesAfterMidnight(-30); assert(lighting.ClockTime==23.5); verifyApproximation()
assert(lighting.GetMoonPhase==nil,'GetMoonPhase is deprecated and official Creator docs do not document a return value')
assert(not pcall(function() lighting:GetMoonDirection(5) end),'arity')
assert(not pcall(function() lighting.GetMoonDirection({Id=lighting.Id}) end),'dot call receiver')
assert(workspace.GetMoonDirection==nil,'method is Lighting-only')
local detached=Instance.new('Lighting'); assert(not pcall(function() detached:GetMoonDirection() end),'service-only instance rejected')
print('LIGHTING_MOON_APPROX_OK')
""" };
scene.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(script.Id);
for (var frame=0; frame<10; frame++) runtime.Update(.1f);
if (!logs.Contains("LIGHTING_MOON_APPROX_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LIGHTING_MOON_APPROX_OK");
