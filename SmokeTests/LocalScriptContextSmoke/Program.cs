using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
scene.ReplicatedStorage.Children.Add(new SceneNode{Type="BindableEvent",Name="Pulse"});
GameScript Add(string name,string source)
{
    var node=new SceneNode{Type="Script",Name=name};
    scene.ServerScriptService.Children.Add(node);
    var script=new GameScript{Id=node.Id,Name=name,Source=source};
    scene.Scripts.Add(script);
    return script;
}
var observer=Add("Observer","""
    local context=game:GetService("ScriptContext")
    assert(context==game.ScriptContext and context==game:FindService("ScriptContext"))
    assert(typeof(context)=="ScriptContext" and context:IsA("Instance"))
    assert(typeof(context.Error)=="RBXScriptSignal")
    local expected={RootFault="root-fault",AsyncFault="task-fault",ResumeFault="resume-fault",EventFault="event-fault"}
    context.Error:Connect(function(message,trace,source)
        assert(type(message)=="string" and type(trace)=="string" and source and expected[source.Name])
        assert(string.find(message,expected[source.Name],1,true),message)
        assert(string.find(trace,source.Name,1,true),trace)
        if source.Name=="RootFault" then assert(string.find(trace,"RootFault:2",1,true),trace) end
        print("SCRIPT_CONTEXT_RECEIVED_"..source.Name)
    end)
    local stale=context.Error:Connect(function() error("disconnected error listener") end)
    stale:Disconnect()
    local once
    once=context.Error:Connect(function()
        once:Disconnect()
        task.defer(function() error("spawned-handler-fault") end)
        error("error-handler-fault")
    end)
    local delayed
    delayed=context.Error:Connect(function()
        delayed:Disconnect()
        task.wait(.1)
        error("yielding-handler-fault")
    end)
    print("SCRIPT_CONTEXT_SUBSCRIBED")
    """);
var root=Add("RootFault","""
    local function inner()
        error("root-fault")
    end
    inner()
    """);
var task=Add("AsyncFault","task.defer(function() error('task-fault') end)");
var resume=Add("ResumeFault","task.wait(.1); error('resume-fault')");
var evt=Add("EventFault","game.ReplicatedStorage.Pulse.Event:Connect(function() error('event-fault') end)");
var publisher=Add("Publisher","""
    local ok=pcall(function() error("caught-fault") end)
    assert(not ok)
    game.ReplicatedStorage.Pulse:Fire()
    """);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(observer.Id);
if(!logs.Contains("SCRIPT_CONTEXT_SUBSCRIBED")) throw new Exception(string.Join(Environment.NewLine,logs));
runtime.Run(root.Id);
runtime.Run(task.Id);
runtime.Run(resume.Id);
runtime.Run(evt.Id);
runtime.Run(publisher.Id);
for(var i=0;i<20;i++) runtime.Update(.05f);
foreach(var name in new[]{"RootFault","AsyncFault","ResumeFault","EventFault"})
    if(logs.Count(x=>x=="SCRIPT_CONTEXT_RECEIVED_"+name)!=1) throw new Exception(string.Join(Environment.NewLine,logs));
if(logs.Count(x=>x.Contains("error-handler-fault",StringComparison.Ordinal))!=1 ||
    logs.Count(x=>x.Contains("spawned-handler-fault",StringComparison.Ordinal))!=1 ||
    logs.Count(x=>x.Contains("yielding-handler-fault",StringComparison.Ordinal))!=1 ||
    logs.Any(x=>x.Contains("disconnected error listener",StringComparison.Ordinal)||x.Contains("caught-fault",StringComparison.Ordinal)))
    throw new Exception(string.Join(Environment.NewLine,logs));
logs.Clear();
scene.Scripts.RemoveAll(x=>x.Id!=root.Id);
runtime.RunAll();
for(var i=0;i<5;i++) runtime.Update(.05f);
if(logs.Any(x=>x.StartsWith("SCRIPT_CONTEXT_RECEIVED_")) || !logs.Any(x=>x.Contains("root-fault")))
    throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_SCRIPT_CONTEXT_OK");
