using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly HashSet<string> changingDescriptionEmotes=new(StringComparer.Ordinal);

    private static string ReadLocalEmoteName(DynValue value)
    {
        if(value.Type!=DataType.String||!HumanoidDescriptionData.ValidEmoteName(value.String))
            throw new ScriptRuntimeException("Expected a bounded nonempty emote name.");
        return value.String;
    }
    private static long ReadLocalEmoteId(DynValue value)
    {
        if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number<1||value.Number>9007199254740991d||Math.Truncate(value.Number)!=value.Number)
            throw new ScriptRuntimeException("Expected an exact positive emote asset ID.");
        return (long)value.Number;
    }
    private static Table ReadLocalEmoteArray(DynValue value,int limit)
    {
        if(value.Type!=DataType.Table||value.Table.Length>limit)
            throw new ScriptRuntimeException("Expected a bounded dense array.");
        if(value.Table.Pairs.Any(p=>p.Key.Type!=DataType.Number||p.Key.Number<1||p.Key.Number>value.Table.Length||Math.Truncate(p.Key.Number)!=p.Key.Number))
            throw new ScriptRuntimeException("Expected a bounded dense array.");
        return value.Table;
    }
    private Dictionary<string,List<long>> ReadLocalEmotes(DynValue value)
    {
        if(value.Type!=DataType.Table)throw new ScriptRuntimeException("SetEmotes expects a dictionary.");
        var result=new Dictionary<string,List<long>>(StringComparer.Ordinal);int total=0;
        foreach(var entry in value.Table.Pairs)
        {
            var name=ReadLocalEmoteName(entry.Key);var ids=ReadLocalEmoteArray(entry.Value,HumanoidDescriptionData.MaxEmoteIdsPerName);
            if(result.Count>=HumanoidDescriptionData.MaxEmoteNames||ids.Length==0)throw new ScriptRuntimeException("Invalid or oversized emote dictionary.");
            var list=new List<long>();
            for(int i=1;i<=ids.Length;i++)
            {
                long id=ReadLocalEmoteId(ids.Get(i));
                if(!list.Contains(id))list.Add(id);
            }
            total+=list.Count;
            if(total>HumanoidDescriptionData.MaxEmoteIds)throw new ScriptRuntimeException("Local emote ID limit exceeded.");
            result[name]=list;
        }
        return result;
    }
    private List<HumanoidEquippedEmoteData> ReadLocalEquippedEmotes(DynValue value,HumanoidDescriptionData data)
    {
        var array=ReadLocalEmoteArray(value,HumanoidDescriptionData.MaxEquippedEmotes);
        var result=new List<HumanoidEquippedEmoteData>();var seen=new HashSet<int>();bool? explicitSlots=null;
        for(int i=1;i<=array.Length;i++)
        {
            var item=array.Get(i);string name;int slot=i;long? id=null;
            bool explicitSlot=item.Type==DataType.Table;
            if(explicitSlots.HasValue&&explicitSlots!=explicitSlot)throw new ScriptRuntimeException("Do not mix equipped emote array formats.");
            explicitSlots=explicitSlot;
            if(explicitSlot)
            {
                if(item.Table.Pairs.Any(p=>p.Key.Type!=DataType.String||p.Key.String is not ("Name" or "Slot" or "Id")))
                    throw new ScriptRuntimeException("Unexpected equipped emote field.");
                name=ReadLocalEmoteName(item.Table.Get("Name"));var index=item.Table.Get("Slot");
                if(index.Type!=DataType.Number||index.Number<1||index.Number>HumanoidDescriptionData.MaxEquippedEmotes||Math.Truncate(index.Number)!=index.Number)
                    throw new ScriptRuntimeException("Invalid equipped emote slot.");
                slot=(int)index.Number;var asset=item.Table.Get("Id");
                if(asset.Type!=DataType.Nil)id=ReadLocalEmoteId(asset);
            }
            else name=ReadLocalEmoteName(item);
            if(!seen.Add(slot)||!data.Emotes.TryGetValue(name,out var ids)||id.HasValue&&!ids.Contains(id.Value))
                throw new ScriptRuntimeException("Equipped emote requires a known emote, valid ID and distinct slot.");
            result.Add(new(slot,name,id));
        }
        return result;
    }
    private DynValue LocalEmotesTable(Dictionary<string,List<long>> values)
    {
        var result=new Table(script);
        foreach(var (name,ids) in values)
        {
            var array=new Table(script);
            for(int i=0;i<ids.Count;i++)array.Set(i+1,DynValue.NewNumber(ids[i]));
            result.Set(name,DynValue.NewTable(array));
        }
        return DynValue.NewTable(result);
    }
    private DynValue LocalEquippedEmotesTable(List<HumanoidEquippedEmoteData> values)
    {
        var result=new Table(script);
        for(int i=0;i<values.Count;i++)
        {
            var slot=values[i];var item=new Table(script);
            item.Set("Slot",DynValue.NewNumber(slot.Slot));item.Set("Name",DynValue.NewString(slot.Name));
            if(slot.Id.HasValue)item.Set("Id",DynValue.NewNumber(slot.Id.Value));
            result.Set(i+1,DynValue.NewTable(item));
        }
        return DynValue.NewTable(result);
    }
    private void PublishLocalEmoteSignal(SceneNode node,string name,Func<DynValue> snapshot)
    {
        if(propertyChangedSignalCallbacks.TryGetValue($"{node.Id}::property::@{name}",out var listeners))
            foreach(var listener in listeners.ToArray())
                if(instances.ContainsKey(node.Id))StartConnectedInteractionCallback(listener,snapshot());
    }
    private static bool PruneLocalEquippedEmotes(HumanoidDescriptionData data)=>data.EquippedEmotes.RemoveAll(slot=>
        !data.Emotes.TryGetValue(slot.Name,out var ids)||slot.Id.HasValue&&!ids.Contains(slot.Id.Value))>0;

    private void InstallHumanoidEmotes(SceneNode node,Table instance)
    {
        node.HumanoidDescription?.NormalizeEmotes();
        foreach(var signalName in new[]{"EmotesChanged","EquippedEmotesChanged"})
        {
            var signal=new Table(script);runtimeTypeTags.Add(signal,new LuaXTypeTag("RBXScriptSignal"));
            var key=$"{node.Id}::property::@{signalName}";
            signal.Set("Connect",DynValue.NewCallback((_,args)=>
            {
                int i=GetServiceMethodArgumentIndex(signal,args);
                return IsLiveInstance(node,instance)&&args.Count==i+1&&args[i].Type==DataType.Function
                    ?ConnectScriptCallback(propertyChangedSignalCallbacks,key,args[i],signalName):DynValue.Nil;
            }));
            instance.Set(signalName,DynValue.NewTable(signal));
        }
        foreach(var method in HumanoidDescriptionData.EmoteMembers.Where(n=>!n.EndsWith("Changed",StringComparison.Ordinal)))
            instance.Set(method,DynValue.NewCallback((_,args)=>
            {
                if(!IsLiveInstance(node,instance))throw new ScriptRuntimeException("Expected a live HumanoidDescription.");
                int i=GetInstanceMethodArgumentIndex(node,args),count=args.Count-i;
                var data=node.HumanoidDescription??new();
                if(method=="GetEmotes"&&count==0)return LocalEmotesTable(data.Emotes);
                if(method=="GetEquippedEmotes"&&count==0)return LocalEquippedEmotesTable(data.EquippedEmotes);
                if(!changingDescriptionEmotes.Add(node.Id))throw new ScriptRuntimeException("Reentrant local emote modification is not supported.");
                try
                {
                    bool prune=false;
                    switch(method)
                    {
                        case "AddEmote" when count==2:
                            var name=ReadLocalEmoteName(args[i]);long id=ReadLocalEmoteId(args[i+1]);
                            bool exists=data.Emotes.TryGetValue(name,out var list);list??=[];
                            if(!list.Contains(id))
                            {
                                if(!exists&&data.Emotes.Count>=HumanoidDescriptionData.MaxEmoteNames||list.Count>=HumanoidDescriptionData.MaxEmoteIdsPerName||
                                    data.Emotes.Values.Sum(ids=>ids.Count)>=HumanoidDescriptionData.MaxEmoteIds)
                                    throw new ScriptRuntimeException("Local emote limit exceeded.");
                                list.Add(id);data.Emotes[name]=list;
                            }
                            break;
                        case "RemoveEmote" when count==1:
                            if(!data.Emotes.Remove(ReadLocalEmoteName(args[i])))return DynValue.Nil;
                            prune=PruneLocalEquippedEmotes(data);break;
                        case "SetEmotes" when count==1:
                            data.Emotes=ReadLocalEmotes(args[i]);
                            prune=PruneLocalEquippedEmotes(data);break;
                        case "SetEquippedEmotes" when count==1:
                            data.EquippedEmotes=ReadLocalEquippedEmotes(args[i],data);node.HumanoidDescription=data;
                            PublishLocalEmoteSignal(node,"EquippedEmotesChanged",()=>LocalEquippedEmotesTable(data.EquippedEmotes));
                            return DynValue.Nil;
                        default:throw new ScriptRuntimeException("Invalid HumanoidDescription emote arguments.");
                    }
                    node.HumanoidDescription=data;
                    PublishLocalEmoteSignal(node,"EmotesChanged",()=>LocalEmotesTable(data.Emotes));
                    if(prune)PublishLocalEmoteSignal(node,"EquippedEmotesChanged",()=>LocalEquippedEmotesTable(data.EquippedEmotes));
                    return DynValue.Nil;
                }
                finally{changingDescriptionEmotes.Remove(node.Id);}
            }));
    }
}
