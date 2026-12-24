using System.Text;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private int localChatDispatchDepth;
    private static string? LocalChatProperty(SceneNode node,string name)=>LocalChatData.Properties(node).FirstOrDefault(p=>p.Equals(name,StringComparison.OrdinalIgnoreCase));
    private void InstallLocalChatEnums(Table enums)
    {
        foreach(var (name,values) in new[]{("TextChatCommandMatchMode",LocalChatData.Modes),("TextChatMessageStatus",LocalChatData.Statuses)})
        {
            var items=new Table(script);
            foreach(var value in values)items.Set(value,DynValue.NewString(value));
            enums.Set(name,DynValue.NewTable(items));
        }
    }
    private DynValue GetLocalChatProperty(SceneNode node,string name)
    {
        if(node.Type=="TextSource")
        {
            if(name=="CanSend")return DynValue.NewBoolean(node.Enabled);
            return FindNode(node.ObjectValueId) is {Type:"Player"} player?DynValue.NewNumber(EnsureLocalPlayerIdentity(player).UserId):DynValue.Nil;
        }
        var data=node.LocalChat??new LocalChatData();
        return name is "Enabled" or "AutocompleteVisible" or "DeliverMessage"?DynValue.NewBoolean(data.GetBoolean(name)):DynValue.NewString(data.GetString(name));
    }
    private DynValue SetLocalChatProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))return DynValue.Nil;
        if(node.Type=="TextSource")
        {
            if(name!="CanSend"||value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Expected CanSend boolean; UserId is read-only.");
            if(node.Enabled!=value.Boolean){node.Enabled=value.Boolean;NotifyPropertyChanged(node,name,value);}
            return DynValue.Nil;
        }
        var data=node.LocalChat??new LocalChatData();
        if(name is "Enabled" or "AutocompleteVisible" or "DeliverMessage")
        {
            if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Expected chat boolean.");
            if(data.GetBoolean(name)==value.Boolean)return DynValue.Nil;
            data.SetBoolean(name,value.Boolean);
        }
        else
        {
            if(value.Type!=DataType.String||value.String.Length>512||name=="MatchMode"&&!LocalChatData.Modes.Contains(value.String))
                throw new ScriptRuntimeException("Invalid chat alias or matching mode.");
            if(data.GetString(name)==value.String)return DynValue.Nil;
            data.SetString(name,value.String);
        }
        node.LocalChat=data;NotifyPropertyChanged(node,name,GetLocalChatProperty(node,name));return DynValue.Nil;
    }
    private bool LocalChatInService(SceneNode node)
    {
        var seen=new HashSet<string>();
        for(SceneNode? p=node;p is not null&&seen.Add(p.Id);p=FindParentNode(p))
            if(ReferenceEquals(p,project.TextChatService))return true;
        return false;
    }
    private SceneNode? LocalChatCommandChannel(SceneNode command)
    {
        for(var p=FindParentNode(command);p is not null;p=FindParentNode(p))
            if(p.Type=="TextChannel")return p;
        return null;
    }
    private bool LocalChatClient()=>currentGameScript is {} current&&IsClientScriptContext(FindScriptNode(current.Id));
    private bool LocalChatServer()=>currentGameScript is {} current&&IsServerScriptContext(FindScriptNode(current.Id));
    private Table CreateLocalChatSignal(SceneNode node,Table instance,string eventName,bool onlyClient)
    {
        var signal=new Table(script);
        runtimeTypeTags.Add(signal,new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect",DynValue.NewCallback((_,args)=>
        {
            int i=args.Count>0&&args[0].Type==DataType.Table&&ReferenceEquals(args[0].Table,signal)?1:0;
            if(args.Count!=i+1||args[i].Type!=DataType.Function||!IsLiveInstance(node,instance))return DynValue.Nil;
            if(onlyClient&&!LocalChatClient())throw new ScriptRuntimeException("This chat event can only be connected in a client script.");
            return ConnectScriptCallback(propertyChangedSignalCallbacks,$"{node.Id}::property::{eventName}",args[i],eventName);
        }));
        return signal;
    }
    private void FireLocalChatSignal(SceneNode node,string eventName,params DynValue[] args)
    {
        if(!instances.ContainsKey(node.Id))return;
        if(propertyChangedSignalCallbacks.TryGetValue($"{node.Id}::property::{eventName}",out var callbacks))
            foreach(var callback in callbacks.ToArray())StartConnectedInteractionCallback(callback,args);
    }
    private void InstallLocalChatNode(SceneNode node,Table instance)
    {
        if(node.Type=="TextChatService")
        {
            instance.Set("SendingMessage",DynValue.NewTable(CreateLocalChatSignal(node,instance,"SendingMessage",true)));
            instance.Set("MessageReceived",DynValue.NewTable(CreateLocalChatSignal(node,instance,"MessageReceived",true)));
        }
        if(node.Type=="TextChatCommand")instance.Set("Triggered",DynValue.NewTable(CreateLocalChatSignal(node,instance,"Triggered",false)));
        if(node.Type!="TextChannel")return;
        instance.Set("MessageReceived",DynValue.NewTable(CreateLocalChatSignal(node,instance,"MessageReceived",true)));
        instance.Set("AddUserAsync",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(node,args);
            if(!LocalChatServer()||args.Count!=i+1||!LocalChatInService(node))throw new ScriptRuntimeException("AddUserAsync requires a local server script and attached channel.");
            var id=ReadLocalPlayerId(args[i]);
            var player=LiveLocalPlayers().FirstOrDefault(p=>EnsureLocalPlayerIdentity(p).UserId==id);
            if(player is null)return DynValue.NewTuple(DynValue.Nil,DynValue.False);
            var prior=node.Children.FirstOrDefault(c=>c.Type=="TextSource"&&c.ObjectValueId==player.Id&&instances.ContainsKey(c.Id));
            if(prior is not null)return DynValue.NewTuple(DynValue.NewTable(instances[prior.Id]),DynValue.False);
            if(node.Children.Count(c=>c.Type=="TextSource")>=256)throw new ScriptRuntimeException("Local membership limit.");
            var source=new SceneNode{Type="TextSource",Name=player.Name,ObjectValueId=player.Id,Archivable=false,Enabled=true};
            createdNodes[source.Id]=source;
            var sourceTable=CreateInstance(source);instances[source.Id]=sourceTable;
            if(!TrySetParent(source,DynValue.NewTable(instance)))throw new ScriptRuntimeException("Can't attach local text source.");
            return DynValue.NewTuple(DynValue.NewTable(sourceTable),DynValue.True);
        }));
        foreach(var method in new[]{"SendAsync","DisplaySystemMessage"})
            instance.Set(method,DynValue.NewCallback((_,args)=>DispatchLocalChat(node,args,method=="DisplaySystemMessage")));
    }
    private DynValue MakeLocalChatMessage(SceneNode channel,SceneNode? source,string message,string metadata,string status)
    {
        var result=new Table(script);
        runtimeTypeTags.Add(result,new LuaXTypeTag("TextChatMessage"));
        result.Set("ClassName",DynValue.NewString("TextChatMessage"));
        result.Set("Name",DynValue.NewString("TextChatMessage"));
        result.Set("Text",DynValue.NewString(message));
        result.Set("Metadata",DynValue.NewString(metadata));
        result.Set("PrefixText",DynValue.NewString(source?.Name??string.Empty));
        result.Set("Translation",DynValue.NewString(string.Empty));
        result.Set("MessageId",DynValue.NewString(Guid.NewGuid().ToString("N")));
        result.Set("Timestamp",DateTimeValue(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
        result.Set("Status",DynValue.NewString(status));
        result.Set("TextSource",source is not null&&instances.TryGetValue(source.Id,out var src)?DynValue.NewTable(src):DynValue.Nil);
        result.Set("TextChannel",instances.TryGetValue(channel.Id,out var c)?DynValue.NewTable(c):DynValue.Nil);
        result.Set("IsA",DynValue.NewCallback((_,args)=>
        {
            int i=args.Count>0&&args[0].Type==DataType.Table&&ReferenceEquals(args[0].Table,result)?1:0;
            return DynValue.NewBoolean(args.Count==i+1&&args[i].Type==DataType.String&&args[i].String is "TextChatMessage" or "Instance" or "Object");
        }));
        result.ReadOnly=true;
        return DynValue.NewTable(result);
    }
    private DynValue DispatchLocalChat(SceneNode channel,CallbackArguments args,bool system)
    {
        int i=GetInstanceMethodArgumentIndex(channel,args);
        if(!LocalChatClient()||!LocalChatInService(channel)||args.Count<i+1||args.Count>i+2||args[i].Type!=DataType.String||args.Count==i+2&&args[i+1].Type!=DataType.String)
            throw new ScriptRuntimeException("Local chat requires an attached channel, client context and string message.");
        var text=args[i].String;var metadata=args.Count==i+2?args[i+1].String:string.Empty;
        if(Encoding.UTF8.GetByteCount(text)>4096||metadata.EnumerateRunes().Count()>200)return MakeLocalChatMessage(channel,null,string.Empty,string.Empty,"MessageTooLong");
        if(localChatDispatchDepth>=8)throw new ScriptRuntimeException("Local chat dispatch depth exceeded.");
        var player=LiveLocalPlayers().FirstOrDefault(p=>p.Id==localPlayerId);
        var source=system?null:channel.Children.FirstOrDefault(c=>c.Type=="TextSource"&&c.ObjectValueId==player?.Id&&instances.ContainsKey(c.Id)&&c.Enabled);
        if(!system&&source is null)return MakeLocalChatMessage(channel,null,string.Empty,string.Empty,"InvalidTextChannelPermissions");
        localChatDispatchDepth++;
        try
        {
            if(!system)
            {
                var sourceValue=DynValue.NewTable(instances[source!.Id]);
                var matches=GameProjectStore.Flatten(project.TextChatService.Children)
                    .Where(node=>node.Type=="TextChatCommand"&&instances.ContainsKey(node.Id)&&
                        (LocalChatCommandChannel(node) is not {} scoped||scoped.Id==channel.Id))
                    .Select(n=>(Node:n,Data:n.LocalChat??new LocalChatData()))
                    .Select(n=>(n.Node,n.Data.DeliverMessage,Alias:n.Data.Match(text)))
                    .Where(n=>n.Alias is not null).Take(257).ToArray();
                if(matches.Length>256)throw new ScriptRuntimeException("Local command match limit exceeded.");
                bool sink=matches.Any(m=>!m.DeliverMessage);
                foreach(var match in matches)
                    if(!sink||!match.DeliverMessage)
                        FireLocalChatSignal(match.Node,"Triggered",sourceValue,DynValue.NewString(match.DeliverMessage?match.Alias!:text));
                if(sink)return MakeLocalChatMessage(channel,source,string.Empty,metadata,"Success");
                if(!instances.ContainsKey(channel.Id)||!LocalChatInService(channel))return MakeLocalChatMessage(channel,source,string.Empty,string.Empty,"Unknown");
            }
            var message=MakeLocalChatMessage(channel,source,text,metadata,"Success");
            if(!system)FireLocalChatSignal(project.TextChatService,"SendingMessage",message);
            if(instances.ContainsKey(channel.Id)&&LocalChatInService(channel))
                RecordLocalChatWindowMessage(channel,source?.Name??string.Empty,text);
            FireLocalChatSignal(channel,"MessageReceived",message);
            FireLocalChatSignal(project.TextChatService,"MessageReceived",message);
            return message;
        }
        finally{localChatDispatchDepth--;}
    }
}
