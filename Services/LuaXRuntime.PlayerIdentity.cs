using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalPlayerIdentity(long UserId,string Username,string DisplayName);
    private readonly Dictionary<string,LocalPlayerIdentity> localPlayerIdentities=new(StringComparer.Ordinal);
    private readonly Dictionary<string,List<ScriptCallback>> localPlayerLifecycleCallbacks=new(StringComparer.Ordinal);
    private readonly HashSet<string> localPlayersNotifiedAdded=new(StringComparer.Ordinal);
    private readonly HashSet<string> localPlayersNotifiedRemoving=new(StringComparer.Ordinal);
    private readonly HashSet<string> localPlayerRemovalsInProgress=new(StringComparer.Ordinal);

    private LocalPlayerIdentity EnsureLocalPlayerIdentity(SceneNode node)
    {
        if(localPlayerIdentities.TryGetValue(node.Id,out var identity)) return identity;
        long userId;
        if(node.Id==localPlayerId) userId=-1;
        else
        {
            var bytes=SHA256.HashData(Encoding.UTF8.GetBytes(node.Id));
            userId=-(long)((BinaryPrimitives.ReadUInt64LittleEndian(bytes)&((1UL<<52)-1))+2);
            while(localPlayerIdentities.Values.Any(existing=>existing.UserId==userId))
                userId=userId<=-9007199254740991L?-2:userId-1;
        }
        identity=new LocalPlayerIdentity(userId,node.Name,node.Name);
        localPlayerIdentities.Add(node.Id,identity);
        return identity;
    }

    private static bool IsLocalPlayerIdentityProperty(SceneNode node,string name)=>
        node.Type=="Player" && name.ToLowerInvariant() is "userid" or "displayname" or "localeid";

    private DynValue GetLocalPlayerIdentityProperty(SceneNode node,string name)
    {
        if(name.Equals("LocaleId",StringComparison.OrdinalIgnoreCase))
            return IsKnownLocalePlayer(node)?DynValue.NewString(localSystemLocaleId):DynValue.Nil;
        var identity=EnsureLocalPlayerIdentity(node);
        return name.Equals("UserId",StringComparison.OrdinalIgnoreCase)
            ?DynValue.NewNumber(identity.UserId):DynValue.NewString(identity.DisplayName);
    }

    private IEnumerable<SceneNode> LiveLocalPlayers() =>
        project.Players.Children.Where(player=>player.Type=="Player" && instances.ContainsKey(player.Id));

    private static long ReadLocalPlayerId(DynValue value)
    {
        if(value.Type!=DataType.Number || !double.IsFinite(value.Number) || Math.Abs(value.Number)>9007199254740991d
            || Math.Truncate(value.Number)!=value.Number)
            throw new ScriptRuntimeException("Player user ID must be an exact integer.");
        return (long)value.Number;
    }

    private void InstallLocalPlayersApi(SceneNode node,Table instance)
    {
        int Args(CallbackArguments args)
        {
            var i=GetInstanceMethodArgumentIndex(node,args);
            if(args.Count!=i+1) throw new ScriptRuntimeException("Player lookup expects one argument.");
            return i;
        }
        instance.Set("GetPlayerByUserId",DynValue.NewCallback((_,args)=>
        {
            var id=ReadLocalPlayerId(args[Args(args)]);
            var found=LiveLocalPlayers().FirstOrDefault(player=>EnsureLocalPlayerIdentity(player).UserId==id);
            return found is null?DynValue.Nil:DynValue.NewTable(instances[found.Id]);
        }));
        instance.Set("GetNameFromUserIdAsync",DynValue.NewCallback((_,args)=>
        {
            var id=ReadLocalPlayerId(args[Args(args)]);
            var found=LiveLocalPlayers().FirstOrDefault(player=>EnsureLocalPlayerIdentity(player).UserId==id);
            if(found is null) throw new ScriptRuntimeException("No matching connected local player; Roblox profile lookup is unavailable offline.");
            return DynValue.NewString(EnsureLocalPlayerIdentity(found).Username);
        }));
        instance.Set("GetUserIdFromNameAsync",DynValue.NewCallback((_,args)=>
        {
            var value=args[Args(args)];
            if(value.Type!=DataType.String || string.IsNullOrEmpty(value.String)) throw new ScriptRuntimeException("Player name must be a nonempty string.");
            var matches=LiveLocalPlayers().Where(player=>EnsureLocalPlayerIdentity(player).Username.Equals(value.String,StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            if(matches.Length!=1) throw new ScriptRuntimeException("No unique matching connected local player; Roblox profile lookup is unavailable offline.");
            return DynValue.NewNumber(EnsureLocalPlayerIdentity(matches[0]).UserId);
        }));
        foreach(var name in new[]{"PlayerAdded","PlayerRemoving"})
        {
            var signal=new Table(script);
            runtimeTypeTags.Add(signal,new LuaXTypeTag("RBXScriptSignal"));
            signal.Set("Connect",DynValue.NewCallback((_,args)=>
            {
                var i=GetServiceMethodArgumentIndex(signal,args);
                return args.Count==i+1 && args[i].Type==DataType.Function
                    ?ConnectScriptCallback(localPlayerLifecycleCallbacks,name,args[i],"Players."+name):DynValue.Nil;
            }));
            signal.ReadOnly=true;
            instance.Set(name,DynValue.NewTable(signal));
        }
    }

    public void NotifyInitialLocalPlayers()
    {
        foreach(var player in LiveLocalPlayers().ToArray()) NotifyLocalPlayerAdded(player);
    }

    private void NotifyLocalPlayerAdded(SceneNode player)
    {
        if(player.Type!="Player" || !project.Players.Children.Contains(player) || !instances.ContainsKey(player.Id)
            || !localPlayersNotifiedAdded.Add(player.Id)) return;
        FireLocalPlayerLifecycle("PlayerAdded",player);
    }

    public void NotifyLocalPlayersLeaving()
    {
        foreach(var player in LiveLocalPlayers().ToArray()) NotifyLocalPlayerRemoving(player);
    }

    private void NotifyLocalPlayerRemoving(SceneNode player)
    {
        if(player.Type!="Player" || !project.Players.Children.Contains(player) || !instances.ContainsKey(player.Id)
            || !localPlayersNotifiedRemoving.Add(player.Id)) return;
        localPlayerRemovalsInProgress.Add(player.Id);
        try { FireLocalPlayerLifecycle("PlayerRemoving",player); }
        finally { localPlayerRemovalsInProgress.Remove(player.Id); }
    }

    private void FireLocalPlayerLifecycle(string eventName,SceneNode player)
    {
        if(!instances.TryGetValue(player.Id,out var instance) || !localPlayerLifecycleCallbacks.TryGetValue(eventName,out var callbacks)) return;
        var value=DynValue.NewTable(instance);
        foreach(var callback in callbacks.ToArray()) StartConnectedInteractionCallback(callback,value);
    }

    private void ClearLocalPlayerLifecycle()
    {
        DisconnectCallbacksInRegistry(localPlayerLifecycleCallbacks);
        localPlayerLifecycleCallbacks.Clear();
        localPlayersNotifiedAdded.Clear();
        localPlayersNotifiedRemoving.Clear();
        localPlayerRemovalsInProgress.Clear();
    }
}
