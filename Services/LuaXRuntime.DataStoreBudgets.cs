using System.Diagnostics;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly Dictionary<string,(int Base,int PerPlayer)> LocalStoreDefaultRates=new(StringComparer.Ordinal)
    {
        ["StandardRead"]=(60,40),["StandardWrite"]=(60,40),["StandardList"]=(5,2),["StandardRemove"]=(60,40),
        ["OrderedRead"]=(60,40),["OrderedWrite"]=(30,5),["OrderedList"]=(5,2),["OrderedRemove"]=(30,5)
    };
    private static readonly string[] LocalStoreLegacyRequests=["GetAsync","SetIncrementAsync","UpdateAsync","GetSortedAsync","SetIncrementSortedAsync","OnUpdate","ListAsync","GetVersionAsync","RemoveVersionAsync"];
    private sealed class LocalStoreBucket(int baseLimit,int perPlayer,int players,long timestamp)
    {
        public int Base=baseLimit,PerPlayer=perPlayer,LastPlayers=players;
        public long LastTimestamp=timestamp;
        public double Tokens=3d*(baseLimit+perPlayer*players);
        public bool Configured;
        public double Rate=>Base+(double)PerPlayer*LastPlayers;
        public double Capacity=>Rate*(Configured?1:3);
    }
    private readonly Dictionary<string,LocalStoreBucket> localStoreBuckets=new(StringComparer.Ordinal);
    private readonly Func<long> localStoreBudgetTimestamp;

    private void InstallLocalStoreBudgetEnums(Table enums)
    {
        var values=new Table(script);
        foreach(var name in LocalStoreLegacyRequests.Concat(LocalStoreDefaultRates.Keys))values.Set(name,DynValue.NewString(name));
        values.ReadOnly=true;
        enums.Set("DataStoreRequestType",DynValue.NewTable(values));
    }

    private LocalStoreBucket GetLocalStoreBucket(string category)
    {
        var now=localStoreBudgetTimestamp();
        var players=project.Players.Children.Count(n=>n.Type=="Player");
        if(!localStoreBuckets.TryGetValue(category,out var bucket))
        {
            var defaults=LocalStoreDefaultRates[category];
            localStoreBuckets[category]=bucket=new LocalStoreBucket(defaults.Base,defaults.PerPlayer,players,now);
        }
        else RefreshLocalStoreBucket(bucket,players,now);
        return bucket;
    }

    private static void RefreshLocalStoreBucket(LocalStoreBucket bucket,int players,long now)
    {
        var elapsed=Math.Max(0,Stopwatch.GetElapsedTime(bucket.LastTimestamp,now).TotalSeconds);
        bucket.Tokens=Math.Min(bucket.Capacity,bucket.Tokens+elapsed*bucket.Rate/60d);
        bucket.LastTimestamp=Math.Max(bucket.LastTimestamp,now);
        bucket.LastPlayers=players;
        bucket.Tokens=Math.Min(bucket.Capacity,bucket.Tokens);
    }

    private void RefreshLocalStoreBudgetRosters()
    {
        if(localStoreBuckets.Count==0)return;
        var players=project.Players.Children.Count(n=>n.Type=="Player");
        var now=localStoreBudgetTimestamp();
        foreach(var bucket in localStoreBuckets.Values)
            if(bucket.LastPlayers!=players)RefreshLocalStoreBucket(bucket,players,now);
    }

    private void ConsumeLocalStoreBudget(string category)
    {
        var bucket=GetLocalStoreBucket(category);
        if(bucket.Tokens<1)throw new ScriptRuntimeException("Local data store request throttled: "+category+" budget exhausted.");
        bucket.Tokens-=1;
    }

    private void InstallLocalStoreBudgetMethods(Table service)
    {
        service.Set("GetRequestBudgetForRequestType",DynValue.NewCallback((_,args)=>
        {
            RequireLocalDataStoreServer();
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count!=i+1||args[i].Type!=DataType.String)throw new ScriptRuntimeException("Expected DataStoreRequestType.");
            var name=args[i].String;
            double Budget(string category)=>Math.Floor(GetLocalStoreBucket(category).Tokens);
            return DynValue.NewNumber(LocalStoreDefaultRates.ContainsKey(name)?Budget(name):name switch
            {
                "GetAsync" or "GetVersionAsync"=>Budget("StandardRead"),
                "SetIncrementAsync"=>Math.Min(Budget("StandardWrite"),Budget("StandardRemove")),
                "UpdateAsync"=>Math.Min(Budget("StandardRead"),Budget("StandardWrite")),
                "GetSortedAsync"=>Budget("OrderedList"),
                "SetIncrementSortedAsync"=>Math.Min(Budget("OrderedWrite"),Budget("OrderedRemove")),
                "ListAsync"=>Budget("StandardList"),
                _=>throw new ScriptRuntimeException("Unsupported local data store request category.")
            });
        }));
        service.Set("SetRateLimitForRequestType",DynValue.NewCallback((_,args)=>
        {
            RequireLocalDataStoreServer();
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count!=i+3||args[i].Type!=DataType.String||!LocalStoreDefaultRates.ContainsKey(args[i].String))
                throw new ScriptRuntimeException("Expected modern DataStoreRequestType and limits.");
            var baseLimit=ExactStoreInteger(args[i+1]);
            var perPlayer=ExactStoreInteger(args[i+2]);
            if(baseLimit<0||baseLimit>10000||perPlayer<0||perPlayer>200)
                throw new ScriptRuntimeException("Local data store rate limits require base 0–10000 and per-player 0–200.");
            var bucket=GetLocalStoreBucket(args[i].String);
            bucket.Base=(int)baseLimit;
            bucket.PerPlayer=(int)perPlayer;
            bucket.Configured=true;
            bucket.Tokens=Math.Min(bucket.Capacity,bucket.Tokens);
            return DynValue.Nil;
        }));
    }
}
