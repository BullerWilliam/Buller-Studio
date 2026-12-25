using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var sky = new SceneNode { Type = "Sky", Name = "Sky", SkyboxFront = "front0", SkyboxTop = "top0" };
var atmosphere = new SceneNode { Type = "Atmosphere", Name = "Atmosphere", Density = .2f, Haze = .4f, Glare = .1f, Offset = -.2f, AtmosphereDecay = "#123456" };
scene.Lighting.Children.AddRange([sky, atmosphere]);
var script = new GameScript { Source = """
    local lighting = game:GetService("Lighting")
    local sky = lighting.Sky
    local atmosphere = lighting.Atmosphere
    assert(typeof(lighting.LightingChanged) == "RBXScriptSignal")
    local flags, changed = {}, 0
    local connection = lighting.LightingChanged:Connect(function(skyChanged, ...)
        assert(select("#", ...) == 0 and type(skyChanged) == "boolean")
        table.insert(flags, skyChanged)
        changed = changed + 1
    end)
    lighting.Brightness = 2
    task.wait()
    assert(changed == 1 and flags[1] == false)
    sky.SkyboxFt = "front1"
    task.wait()
    assert(changed == 2 and flags[2] == true)
    atmosphere.Density = .75
    task.wait()
    assert(changed == 3 and flags[3] == false and atmosphere.Density == .75)
    atmosphere:SetProperty("Haze", 2)
    task.wait()
    assert(changed == 4 and flags[4] == false and atmosphere.Haze == 2)
    atmosphere.Density = math.huge
    task.wait()
    assert(changed == 4 and atmosphere.Density == .75)
    connection:Disconnect()
    sky.SkyboxBk = "back-no-signal"
    task.wait()
    assert(changed == 4)
    print("ATMOSPHERE_SKY_LIFECYCLE_OK")
    """ };
scene.Scripts.Add(script);
var output = new List<string>();
var runtime = new LuaXRuntime(scene, output: output.Add);
runtime.Run(script.Id);
for (var i = 0; i < 120; i++) runtime.Update(.05f);
if (!output.Contains("ATMOSPHERE_SKY_LIFECYCLE_OK")) throw new Exception("LOGS=" + string.Join(" | ", output));
var skyClone = GameProjectStore.CloneSubtree(sky, out _)!;
var atmosphereClone = GameProjectStore.CloneSubtree(atmosphere, out _)!;
if (skyClone.SkyboxFront != "front1" || skyClone.SkyboxBack != "back-no-signal" || atmosphereClone.Density != .75f || atmosphereClone.Haze != 2)
    throw new Exception("Atmosphere/Sky clone lost authored fields.");
var folder=Path.Combine(Path.GetTempPath(),"buller-atmosphere-"+Guid.NewGuid().ToString("N"));
scene.ProjectPath=folder;
try
{
    await GameProjectStore.SaveAsync(scene);
    var roundTrip=await GameProjectStore.LoadAsync(folder);
    var restoredSky = roundTrip.Lighting.Children.Single(n => n.Id == sky.Id);
    var restoredAtmosphere = roundTrip.Lighting.Children.Single(n => n.Id == atmosphere.Id);
    if (restoredSky.SkyboxFront != "front1" || restoredSky.SkyboxBack != "back-no-signal" || restoredAtmosphere.Density != .75f || restoredAtmosphere.Haze != 2)
        throw new Exception("Atmosphere/Sky real disk load lost authored fields.");
}
finally {if(Directory.Exists(folder))Directory.Delete(folder,true);}
Console.WriteLine("Atmosphere and Sky lifecycle smoke passed.");
