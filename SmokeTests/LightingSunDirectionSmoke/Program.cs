using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
for (var quarter = 0; quarter <= 96; quarter++)
{
    var hour = quarter / 4f;
    var phase = (hour - 6) * Math.PI / 12;
    var solar = LightingSolarPath.TowardSun(hour);
    var previousX = -Math.Cos(phase);
    var previousY = -Math.Max(.08, Math.Sin(phase));
    if (Math.Abs(-solar.X - previousX) > 1e-12 || Math.Abs(-Math.Max(.08, solar.Y) - previousY) > 1e-12 || solar.Z != .45)
        throw new Exception($"Changed existing renderer light trajectory at {hour} hours.");
    if (Math.Abs(LightingSolarPath.Direction(hour).Length() - 1) > 1e-6)
        throw new Exception($"Expected a normalized direction at {hour} hours.");
}
var script = new GameScript { Source = """
    local lighting=game:GetService("Lighting")
    local function sun()
        local vector=lighting:GetSunDirection()
        assert(typeof(vector)=="Vector3")
        assert(math.abs(vector.Magnitude-1)<.00001)
        return vector
    end
    lighting.ClockTime=6
    local rise=sun()
    assert(rise.X>.9 and math.abs(rise.Y)<.00001 and rise.Z>0)
    lighting.TimeOfDay="12:00:00"
    local noon=sun()
    assert(noon.Y>.9 and math.abs(noon.X)<.00001 and noon.Z>0)
    lighting:SetMinutesAfterMidnight(1080)
    local set=sun()
    assert(set.X<-.9 and math.abs(set.Y)<.00001 and set.Z>0)
    lighting.ClockTime=24
    local night=sun()
    assert(night.Y<-.9 and math.abs(night.X)<.00001)
    lighting.ClockTime=-18
    local wrapped=sun()
    assert((wrapped-rise).Magnitude<.00001)
    assert((lighting.GetSunDirection()-rise).Magnitude<.00001)
    assert(not pcall(function() lighting:GetSunDirection(5) end))
    assert(not pcall(function() lighting.GetSunDirection({Id=lighting.Id}) end))
    assert(workspace.GetSunDirection==nil)
    print("LIGHTING_SUN_DIRECTION_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
if (!logs.SequenceEqual(["LIGHTING_SUN_DIRECTION_OK", $"{script.Name} finished."])) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LIGHTING_SUN_DIRECTION_OK");
