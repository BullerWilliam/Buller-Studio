using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var actor = new SceneNode { Type = "Actor", Name = "Worker" };
var subscriberNode = new SceneNode { Type = "Script", Name = "Subscriber" };
actor.Children.Add(subscriberNode);
scene.Workspace.Children.Add(actor);
var subscriber = new GameScript { Id = subscriberNode.Id, Name = "Subscriber", Source = """
    local actor=script:GetActor()
    assert(actor==workspace.Worker and actor:GetActor()==actor and actor:IsA("Actor") and actor:IsA("Model") and actor:IsA("PVInstance"),"Actor ancestry")
    actor:BindToMessage("topic",function(payload, vector, node)
        assert(payload.nested[1]==1 and vector==Vector3.new(2,3,4) and node==actor,"first payload")
        payload.nested[1]=100
        print("ACTOR_FIRST")
        task.wait(.1); print("ACTOR_YIELDED")
    end)
    actor:BindToMessage("topic",function(payload, vector, node)
        assert(payload.nested[1]==1 and vector==Vector3.new(2,3,4) and node==actor,"copied payload")
        print("ACTOR_SECOND")
    end)
    local stale=actor:BindToMessage("topic",function() error("Disconnected callback ran") end)
    assert(typeof(stale)=="RBXScriptConnection" and stale.Connected)
    stale:Disconnect()
    assert(not stale.Connected)
    print("ACTOR_SUBSCRIBED")
    """};
scene.Scripts.Add(subscriber);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
GameScript Run(string code)
{
    var script = new GameScript { Source = code };
    scene.Scripts.Add(script);
    runtime.Run(script.Id);
    return script;
}
Run("""
    local actor=Instance.new("Actor",workspace)
    assert(actor and actor.Parent==workspace,"create Actor")
    actor.Name="Geometry"
    local part=Instance.new("Part",actor); part.Anchored=true; part.Position=Vector3.new(1,2,3)
    actor.PrimaryPart=part
    assert(actor.PrimaryPart==part and part:GetActor()==actor and workspace:GetActor()==nil,"model and ancestry")
    actor:PivotTo(CFrame.new(5,6,7))
    assert(part.Position==Vector3.new(5,6,7) and actor:GetPivot().Position==Vector3.new(5,6,7),"Actor pivot")
    local clone=actor:Clone(); clone.Name="GeometryCopy"; clone.Parent=workspace
    assert(clone.PrimaryPart==clone.Part and clone.Part:GetActor()==clone,"clone refs")
    local nested=Instance.new("Actor",actor); nested.Name="Nested"
    local child=Instance.new("Folder",nested)
    assert(child:GetActor()==nested and nested:GetActor()==nested,"nearest Actor")
    print("ACTOR_MODEL_OK")
    """);
if (!logs.Contains("ACTOR_MODEL_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
runtime.Run(subscriber.Id);
if (!logs.Contains("ACTOR_SUBSCRIBED")) throw new Exception(string.Join(Environment.NewLine, logs));
Run("""
    local actor=workspace.Worker
    assert(not pcall(function() actor:BindToMessage("topic",function() end) end),"outside actor cannot bind")
    local payload={nested={1,2}}
    actor:SendMessage("topic",payload,Vector3.new(2,3,4),actor)
    payload.nested[1]=7
    local cycle={}; cycle.self=cycle
    assert(not pcall(function() actor:SendMessage("topic",cycle) end),"cycle rejected")
    assert(not pcall(function() actor:SendMessage("topic",function() end) end),"function rejected")
    print("ACTOR_SENT")
    """);
if (logs.IndexOf("ACTOR_FIRST") <= logs.IndexOf("ACTOR_SENT")) throw new Exception(string.Join(Environment.NewLine, logs));
for (var i=0; i<5; i++) runtime.Update(.05f);
foreach (var marker in new[] {"ACTOR_FIRST","ACTOR_SECOND","ACTOR_YIELDED"})
    if (logs.Count(x => x == marker) != 1) throw new Exception(string.Join(Environment.NewLine,logs));
Run("""
    workspace.Worker.Subscriber:Destroy()
    workspace.Worker:SendMessage("topic",{nested={1}},Vector3.new(2,3,4),workspace.Worker)
    print("ACTOR_OWNER_REMOVED")
    """);
for (var i=0; i<5; i++) runtime.Update(.05f);
if (!logs.Contains("ACTOR_OWNER_REMOVED") || logs.Count(x=>x=="ACTOR_SECOND")!=1 || logs.Any(x=>x.Contains("callback:") || x.Contains("Disconnected callback ran"))) throw new Exception(string.Join(Environment.NewLine,logs));
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var replay=new GameScript {Source="""
    local actor=workspace.Geometry
    assert(actor:IsA("Actor") and actor.PrimaryPart==actor.Part and actor:GetPivot().Position==Vector3.new(5,6,7))
    assert(actor.Nested.Folder:GetActor()==actor.Nested and workspace.GeometryCopy.PrimaryPart==workspace.GeometryCopy.Part)
    print("ACTOR_RELOAD_OK")
    """};
restored.Scripts.Clear(); restored.Scripts.Add(replay);
var reloadLogs=new List<string>();
new LuaXRuntime(restored,output:reloadLogs.Add).Run(replay.Id);
if (!reloadLogs.Contains("ACTOR_RELOAD_OK")) throw new Exception(string.Join(Environment.NewLine,reloadLogs));
Console.WriteLine("LOCAL_ACTOR_OK");
