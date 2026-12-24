using System.Text;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly List<BindableConnection> localScriptContextListeners=[];
    private bool localScriptContextSuppressed;

    private Table CreateLocalScriptContext()
    {
        var service=new Table(script);
        runtimeTypeTags.Add(service,new LuaXTypeTag("ScriptContext"));
        service.Set("Name",DynValue.NewString("ScriptContext"));
        service.Set("ClassName",DynValue.NewString("ScriptContext"));
        service.Set("IsA",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            return DynValue.NewBoolean(args.Count==i+1 && args[i].Type==DataType.String
                && args[i].String is "Object" or "Instance" or "ScriptContext");
        }));
        var signal=new Table(script);
        runtimeTypeTags.Add(signal,new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(signal,args);
            if(currentGameScript is not { } owner || !IsTaskOwnerActive(owner) || args.Count!=i+1 || args[i].Type!=DataType.Function)
                throw new ScriptRuntimeException("ScriptContext.Error requires a callback.");
            foreach(var inactive in localScriptContextListeners.Where(item=>!item.Connected || !IsTaskOwnerActive(item.Owner)).ToArray())
            {
                inactive.Disconnect();
                localScriptContextListeners.Remove(inactive);
            }
            if(localScriptContextListeners.Count>=128) throw new ScriptRuntimeException("Local ScriptContext listener limit reached.");
            var table=new Table(script);
            runtimeTypeTags.Add(table,new LuaXTypeTag("RBXScriptConnection"));
            var connection=new BindableConnection(owner,args[i],table);
            table.Set("Connected",DynValue.True);
            table.Set("Disconnect",DynValue.NewCallback((_,_)=>
            {
                connection.Disconnect();
                localScriptContextListeners.Remove(connection);
                return DynValue.Nil;
            }));
            localScriptContextListeners.Add(connection);
            return DynValue.NewTable(table);
        }));
        signal.ReadOnly=true;
        service.Set("Error",DynValue.NewTable(signal));
        service.ReadOnly=true;
        return service;
    }

    private string LocalScriptErrorTrace(ScriptRuntimeException exception)
    {
        var trace=new StringBuilder("stack traceback:");
        var found=false;
        if(exception.CallStack is not null)
        {
            foreach(var frame in exception.CallStack.Take(128))
            {
                found=true;
                trace.Append("\n\t");
                if(LocalDebugLocation(script,frame.Location) is { } location)
                {
                    trace.Append(location.source);
                    if(location.line>=0) trace.Append(':').Append(location.line);
                }
                else trace.Append("[source unavailable]");
                var name=LocalDebugName(frame.Name);
                if(name.Length>0) trace.Append(": in function '").Append(name).Append("'");
            }
        }
        if(!found && !string.IsNullOrEmpty(exception.DecoratedMessage))
            trace.Append("\n\t").Append(exception.DecoratedMessage);
        return trace.ToString();
    }

    private void ReportLocalScriptContextError(GameScript owner,Exception exception)
    {
        if(localScriptContextSuppressed || exception is not ScriptRuntimeException runtimeError || localScriptContextListeners.Count==0)
            return;
        var source=FindScriptNode(owner.Id) is { } node && instances.TryGetValue(node.Id,out var instance)
            ?DynValue.NewTable(instance):DynValue.Nil;
        var arguments=new[]{DynValue.NewString(runtimeError.Message),DynValue.NewString(LocalScriptErrorTrace(runtimeError)),source};
        foreach(var listener in localScriptContextListeners.ToArray())
        {
            if(!listener.Connected || !IsTaskOwnerActive(listener.Owner)) continue;
            if(scheduledTasks.Count>=2048) break;
            scheduledTasks.Add(new ScheduledTask(listener.Owner,script.CreateCoroutine(listener.Function),arguments,0,true)
                {SourceConnection=listener,SuppressScriptContextError=true});
        }
    }

    private void ClearLocalScriptContextListeners()
    {
        foreach(var listener in localScriptContextListeners) listener.Disconnect();
        localScriptContextListeners.Clear();
        localScriptContextSuppressed=false;
    }

    private void RemoveLocalScriptContextListenersOwnedBy(HashSet<string> owners)
    {
        foreach(var listener in localScriptContextListeners.Where(listener=>owners.Contains(listener.Owner.Id)).ToArray())
        {
            listener.Disconnect();
            localScriptContextListeners.Remove(listener);
        }
    }
}
