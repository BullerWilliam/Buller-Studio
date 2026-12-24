using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var lua = new GameScript { Source = """
    local svc=game:GetService("LogService")
    assert(type(svc.GetLogger)=="function","GetLogger missing")
    local root=svc:GetLogger("Systems")
    local child=root:GetLogger("Inventory")
    local cousin=root:GetLogger("Other")
    local isolated=svc:GetLogger("SystemsX")
    assert(typeof(root)=="Logger" and root.Name=="Systems" and root.FullPath=="Systems")
    assert(child.Name=="Inventory" and child.FullPath=="Systems.Inventory")
    assert(root==svc.GetLogger("Systems") and child==root.GetLogger("Inventory"))
    assert(child~=cousin and root~=isolated)
    assert(not pcall(function() root.Name="new" end))
    assert(not pcall(function() svc:GetLogger("") end))
    assert(not pcall(function() root:GetLogger("a.b") end))
    assert(not pcall(function() root:GetLogger("a\nb") end))
    assert(not pcall(function() root:GetLogger(string.rep("x",257)) end))
    assert(not pcall(function() root:GetLogger(4) end))
    local childHits,parentHits,otherHits,serviceHits=0,0,0,0
    local childListener=child.MessageOut:Connect(function(message, severity, context)
        childHits=childHits+1
        if message=="Count 7" then
            assert(severity==Enum.MessageType.MessageInfo and context.count==7 and context.nested.ok)
            context.count=999; context.nested.ok=false
        elseif message=="Error false" then
            assert(severity==Enum.MessageType.MessageError and context.ok==false)
        else assert(message=="Child only" and context==nil) end
    end)
    local parentListener=root.MessageOut:Connect(function(message,severity,context)
        parentHits=parentHits+1
        if message=="Count 7" then assert(context.count==7 and context.nested.ok) end
    end)
    local otherListener=cousin.MessageOut:Connect(function() otherHits=otherHits+1 end)
    local serviceListener=svc.MessageOut:Connect(function(message,severity,context)
        serviceHits=serviceHits+1
        if message=="Count 7" then assert(context.count==7 and context.nested.ok) end
    end)
    local ctx={count=7,nested={ok=true}}
    child:Info("Count {count}",ctx)
    ctx.count=100; ctx.nested.ok=false
    child:Error("Error {ok}",{ok=false})
    child:Log(Enum.MessageType.MessageOutput,"Child only")
    cousin:Warn("Cousin")
    root:Output("Parent")
    isolated:Info("Isolated")
    svc:Output("Legacy structured")
    assert(childHits==3 and parentHits==5 and otherHits==1 and serviceHits==7)
    local history=svc:GetLogHistory()
    assert(#history==7 and history[1].message=="Count 7" and history[1].loggerPath=="Systems.Inventory")
    assert(history[1].context.count==7 and history[1].context.nested.ok)
    assert(history[2].messageType==Enum.MessageType.MessageError and history[3].messageType==Enum.MessageType.MessageOutput)
    assert(history[4].loggerPath=="Systems.Other" and history[5].loggerPath=="Systems" and history[6].loggerPath=="SystemsX")
    assert(history[7].loggerPath==nil and history[7].message=="Legacy structured")
    history[1].context.count=0
    assert(svc:GetLogHistory()[1].context.count==7)
    assert(not pcall(function() child:Log("invalid","bad") end))
    assert(not pcall(function() child:Info("bad",child) end))
    assert(not pcall(function() child:Output("bad",{},"extra") end))
    assert(#svc:GetLogHistory()==7)
    childListener:Disconnect(); parentListener:Disconnect(); otherListener:Disconnect(); serviceListener:Disconnect()
    child:Output("Disconnected")
    assert(childHits==3 and parentHits==5 and otherHits==1 and serviceHits==7)
    svc:ClearOutput()
    assert(#svc:GetLogHistory()==0 and root==svc:GetLogger("Systems"))
    local keep={root,child,cousin,isolated}
    for i=1,124 do keep[#keep+1]=svc:GetLogger("Bound"..i) end
    assert(not pcall(function() svc:GetLogger("TooMany") end))
    assert(#keep==128)
    print("LOCAL_NAMED_LOGGER_OK")
    """ };
project.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(project, output: logs.Add);
runtime.Run(lua.Id);
string[] expected=["[Systems.Inventory] Count 7", "Error: [Systems.Inventory] Error false", "[Systems.Inventory] Child only",
    "Warning: [Systems.Other] Cousin", "[Systems] Parent", "[SystemsX] Isolated", "Legacy structured",
    "[Systems.Inventory] Disconnected", "LOCAL_NAMED_LOGGER_OK", $"{lua.Name} finished."];
if (!logs.SequenceEqual(expected)) throw new Exception(string.Join(Environment.NewLine,logs));
var lifecycleScene = new GameProject();
var stateNode = new SceneNode { Type = "ModuleScript", Name = "LoggerState" };
lifecycleScene.ReplicatedStorage.Children.Add(stateNode);
lifecycleScene.Scripts.Add(new GameScript { Id = stateNode.Id, Name = stateNode.Name, Source = "return {}" });
var observerNode = new SceneNode { Type = "Script", Name = "LoggerObserver" };
lifecycleScene.ServerScriptService.Children.Add(observerNode);
var observer = new GameScript { Id = observerNode.Id, Name = observerNode.Name, Source = """
    local state=require(game.ReplicatedStorage.LoggerState)
    state.logger=game:GetService("LogService"):GetLogger("Owner")
    state.count=0
    state.connection=state.logger.MessageOut:Connect(function(message)
        assert(message=="first")
        state.count=state.count+1
    end)
    """ };
lifecycleScene.Scripts.Add(observer);
var publisher = new GameScript { Name = "LoggerPublisher", Source = """
    local state=require(game.ReplicatedStorage.LoggerState)
    local logger=game:GetService("LogService"):GetLogger("Owner")
    assert(state.logger==logger and state.connection.Connected)
    logger:Output("first")
    assert(state.count==1)
    game.ServerScriptService.LoggerObserver:SetProperty("Enabled",false)
    assert(not state.connection.Connected)
    logger:Output("second")
    assert(state.count==1)
    print("LOGGER_OWNER_CLEANUP_OK")
    """ };
lifecycleScene.Scripts.Add(publisher);
var lifecycleLogs = new List<string>();
var lifecycleRuntime = new LuaXRuntime(lifecycleScene, output: lifecycleLogs.Add);
lifecycleRuntime.Run(observer.Id);
lifecycleRuntime.Run(publisher.Id);
if (!lifecycleLogs.SequenceEqual([$"{observer.Name} finished.", "[Owner] first", "[Owner] second", "LOGGER_OWNER_CLEANUP_OK", $"{publisher.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, lifecycleLogs));
Console.WriteLine("LOCAL_NAMED_LOGGER_OK");
