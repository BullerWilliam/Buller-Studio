using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var shared=new SceneNode {Type="ModuleScript",Name="Shared"};
scene.ReplicatedStorage.Children.Add(shared);
scene.Scripts.Add(new GameScript {Id=shared.Id,Name=shared.Name,Source="return {}"});
var subscriberNode=new SceneNode{Type="Script",Name="Sub"};
scene.ServerScriptService.Children.Add(subscriberNode);
var subscriber=new GameScript {Id=subscriberNode.Id,Name="Sub",Source="""
    local service=game:GetService("MessagingService")
    assert(service==game.MessagingService and service==game:FindService("MessagingService"))
    assert(typeof(service)=="MessagingService" and service:IsA("Instance"))
    local shared=require(game.ReplicatedStorage.Shared)
    shared.first=service:SubscribeAsync("topic",function(message)
        assert(type(message.Sent)=="number" and math.abs(os.time()-message.Sent)<10)
        assert(message.Data.nested[1]==1 and message.Data.label=="hello")
        message.Data.nested[1]=100
        print("LOCAL_MESSAGE_FIRST")
        task.wait(.1)
        print("LOCAL_MESSAGE_YIELDED")
    end)
    shared.second=service:SubscribeAsync("topic",function(message)
        assert(message.Data.nested[1]==1)
        print("LOCAL_MESSAGE_SECOND")
    end)
    shared.other=service:SubscribeAsync("different",function() error("wrong topic") end)
    assert(typeof(shared.first)=="RBXScriptConnection" and shared.first.Connected)
    print("LOCAL_MESSAGE_SUBSCRIBED")
    """};
scene.Scripts.Add(subscriber);
var clientNode=new SceneNode{Type="Script",Name="Client",RunContext="Client"};
scene.Workspace.Children.Add(clientNode);
var client=new GameScript {Id=clientNode.Id,Name="Client",Source="""
    local m=game:GetService("MessagingService")
    assert(not pcall(function() m:PublishAsync("topic",true) end))
    assert(not pcall(function() m:SubscribeAsync("topic",function() end) end))
    print("LOCAL_MESSAGE_CLIENT_REJECTED")
    """};
scene.Scripts.Add(client);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(subscriber.Id);
if (!logs.Contains("LOCAL_MESSAGE_SUBSCRIBED")) throw new Exception(string.Join(Environment.NewLine,logs));
runtime.Run(client.Id);
if (!logs.Contains("LOCAL_MESSAGE_CLIENT_REJECTED")) throw new Exception(string.Join(Environment.NewLine,logs));
GameScript Run(string source)
{
    var script=new GameScript{Source=source};
    scene.Scripts.Add(script);
    runtime.Run(script.Id);
    return script;
}
Run("""
    local m=game:GetService("MessagingService")
    local shared=require(game.ReplicatedStorage.Shared)
    local stale=m:SubscribeAsync("topic",function() error("disconnected callback called") end)
    local payload={label="hello",nested={1,2}}
    m:PublishAsync("topic",payload)
    payload.nested[1]=7
    stale:Disconnect()
    assert(not stale.Connected)
    assert(not pcall(function() m:PublishAsync("",true) end))
    assert(not pcall(function() m:PublishAsync(string.rep("x",81),true) end))
    assert(not pcall(function() m:PublishAsync("topic",string.rep("x",1025)) end))
    assert(not pcall(function() m:SubscribeAsync("topic",true) end))
    local cycle={}; cycle.self=cycle
    assert(not pcall(function() m:PublishAsync("topic",cycle) end))
    print("LOCAL_MESSAGE_PUBLISHED")
    """);
if(logs.IndexOf("LOCAL_MESSAGE_FIRST")<=logs.IndexOf("LOCAL_MESSAGE_PUBLISHED")) throw new Exception(string.Join(Environment.NewLine,logs));
for(var i=0;i<5;i++) runtime.Update(.05f);
foreach(var marker in new[]{"LOCAL_MESSAGE_FIRST","LOCAL_MESSAGE_SECOND","LOCAL_MESSAGE_YIELDED"})
    if(logs.Count(x=>x==marker)!=1) throw new Exception(string.Join(Environment.NewLine,logs));
Run("""
    local shared=require(game.ReplicatedStorage.Shared)
    local m=game:GetService("MessagingService")
    shared.first:Disconnect()
    shared.first:Disconnect()
    assert(not shared.first.Connected)
    game.ServerScriptService.Sub:Destroy()
    assert(not shared.second.Connected and not shared.other.Connected)
    m:PublishAsync("topic",{label="hello",nested={1,2}})
    print("LOCAL_MESSAGE_OWNER_CLEANUP")
    """);
for(var i=0;i<5;i++) runtime.Update(.05f);
if(!logs.Contains("LOCAL_MESSAGE_OWNER_CLEANUP") || logs.Count(x=>x=="LOCAL_MESSAGE_SECOND")!=1) throw new Exception(string.Join(Environment.NewLine,logs));
var resetOwner=Run("""
    local shared=require(game.ReplicatedStorage.Shared)
    shared.reset=game.MessagingService:SubscribeAsync("reset",function() error("stale reset callback") end)
    print("LOCAL_MESSAGE_RESET_SUBSCRIBED")
    """);
logs.Clear();
scene.Scripts.RemoveAll(x=>x.Id!=shared.Id && x.Id!=resetOwner.Id);
resetOwner.Source="""
    game.MessagingService:PublishAsync("reset",false)
    print("LOCAL_MESSAGE_RESET_OK")
    """;
runtime.RunAll();
for(var i=0;i<5;i++) runtime.Update(.05f);
if (!logs.SequenceEqual(["LOCAL_MESSAGE_RESET_OK"])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_MESSAGING_SERVICE_OK");
