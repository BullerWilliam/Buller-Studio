using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var owner = new SceneNode { Type = "Script", Name = "DebrisOwner" };
scene.ServerScriptService.Children.Add(owner);
scene.Scripts.Add(new GameScript { Id = owner.Id, Name = owner.Name, Source = """
    local debris=game:GetService("Debris")
    assert(debris==game.Debris and typeof(debris)=="Debris")
    local folder=Instance.new("Folder",workspace)
    folder.Name="DisposableFolder"
    local part=Instance.new("Part",folder)
    part.Name="NestedPart"
    debris:AddItem(folder,.2)
    local immediate=Instance.new("Part",workspace)
    immediate.Name="Immediate"
    debris:AddItem(immediate,0)
    assert(workspace:FindFirstChild("Immediate")==nil)
    local already=Instance.new("Part",workspace)
    debris:AddItem(already,.2)
    already:Destroy()
    assert(folder.Parent==workspace and part.Parent==folder)
    print("DEBRIS_SCHEDULED")
    script.Enabled=false
    """ });
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.RunAll();
if (!logs.Contains("DEBRIS_SCHEDULED") || logs.Any(line=>line.Contains("assertion failed",StringComparison.OrdinalIgnoreCase))) throw new Exception(string.Join(" | ",logs));
if (!runtime.HasPendingScripts || !scene.Workspace.Children.Any(node=>node.Name=="DisposableFolder")) throw new Exception("Missing queued debris.");
runtime.Update(.1f);
if (!scene.Workspace.Children.Any(node=>node.Name=="DisposableFolder")) throw new Exception("Debris removed early.");
runtime.Update(.1f);
if (runtime.HasPendingScripts || scene.Workspace.Children.Any(node=>node.Name=="DisposableFolder" || node.Name=="Immediate")) throw new Exception("Debris did not expire after owner stopped.");
Console.WriteLine("Debris expiration, immediate deletion and stopped owner passed.");
