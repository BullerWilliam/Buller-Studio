using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var config = new SceneNode { Type = "Configuration", Name = "Settings" };
var value = new SceneNode { Type = "NumberValue", Name = "Speed", NumberValue = 12.5 };
var target = new SceneNode { Type = "Folder", Name = "Target" };
var reference = new SceneNode { Type = "ObjectValue", Name = "TargetReference", ObjectValueId = target.Id };
config.Children.AddRange([value, reference]);
scene.Workspace.Children.AddRange([config, target]);
var script = new GameScript { Source = """
    local c = workspace.Settings
    assert(c.ClassName == "Configuration" and c.Speed.Value==12.5)
    c:SetAttribute("Mode", "Simulation")
    assert(c:GetAttribute("Mode") == "Simulation")
    local ref=c.TargetReference
    assert(ref.Value==workspace.Target)
    ref:GetPropertyChangedSignal("Value"):Connect(function(...) assert(select("#",...)==0 and ref.Value==nil);print("CONFIG_REFERENCE_CLEARED") end)
    ref.Changed:Connect(function(value,...) assert(value==nil and select("#",...)==0);print("CONFIG_REFERENCE_CHANGED_NIL") end)
    c.Speed.Value=20;assert(c.Speed.Value==20)
    print("CONFIGURATION_REFERENCE_LIFECYCLE_OK")
    """ };
scene.Scripts.Add(script);
var output = new List<string>();
var runtime = new LuaXRuntime(scene, output: output.Add);
runtime.Run(script.Id);
for (var i = 0; i < 120; i++) runtime.Update(.05f);
if (reference.ObjectValueId != target.Id) throw new Exception("Initial ObjectValue reference was not retained.");
runtime.DestroyFromPhysics(target);
if (!output.Contains("CONFIGURATION_REFERENCE_LIFECYCLE_OK")) throw new Exception(string.Join(" | ", output));
if (reference.ObjectValueId.Length != 0 || output.Count(x=>x=="CONFIG_REFERENCE_CLEARED")!=1 || output.Count(x=>x=="CONFIG_REFERENCE_CHANGED_NIL")!=1) throw new Exception("Destroyed ObjectValue target or signals: "+string.Join(" | ",output));
var clone = GameProjectStore.CloneSubtree(config, out _)!;
if (clone.Type != "Configuration" || clone.Children.Single(n => n.Name == "Speed").NumberValue != 20 || !clone.Attributes.ContainsKey("Mode")) throw new Exception("Configuration clone lost values or attributes.");
var folder=Path.Combine(Path.GetTempPath(),"buller-config-"+Guid.NewGuid().ToString("N"));scene.ProjectPath=folder;
try
{
    await GameProjectStore.SaveAsync(scene);
    var loaded=await GameProjectStore.LoadAsync(folder);
    var loadedConfig=loaded.Workspace.Children.Single(n=>n.Name=="Settings");
    if (!loadedConfig.Attributes.ContainsKey("Mode") || loadedConfig.Children.Single(n => n.Name == "TargetReference").ObjectValueId.Length != 0 || loadedConfig.Children.Single(n=>n.Name=="Speed").NumberValue!=20) throw new Exception("Configuration disk load lost lifecycle state.");
}
finally {if(Directory.Exists(folder))Directory.Delete(folder,true);}
Console.WriteLine("Configuration reference lifecycle smoke passed.");
