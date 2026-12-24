using System.Diagnostics;
using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var folder=Path.Combine(Path.GetTempPath(),"buller-local-budget-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
    var scene=new GameProject{ProjectPath=folder};
    scene.Players.Children.Add(new SceneNode{Type="Player",Name="BudgetPlayer"});
    var lua=new GameScript{Source="""
local service=game:GetService("DataStoreService")
assert(type(service.GetRequestBudgetForRequestType)=="function","data store request budget missing")
local e=Enum.DataStoreRequestType
local function budget(t) return service:GetRequestBudgetForRequestType(t) end
local function limit(t,n,p) service:SetRateLimitForRequestType(t,n,p or 0) end
local function bad(fn) assert(not pcall(fn)) end
local count=#game:GetService("Players"):GetPlayers()
assert(count>0 and budget(e.StandardWrite)==3*(60+40*count) and budget(e.OrderedWrite)==3*(30+5*count))
local data=service:GetDataStore("budget")
limit(e.StandardWrite,1)
assert(budget(e.StandardWrite)==1)
data:SetAsync("key",7)
assert(budget(e.StandardWrite)==0)
limit(e.StandardWrite,1)
assert(budget(e.StandardWrite)==0)
bad(function() data:SetAsync("key",99) end)
assert(data:GetAsync("key")==7)
limit(e.StandardRead,2)
assert(budget(e.StandardRead)==2)
assert(data:UpdateAsync("key",function(v) assert(v==7);return nil end)==nil)
assert(budget(e.StandardRead)==1 and budget(e.StandardWrite)==0)
bad(function() data:UpdateAsync("key",function(v) return 99 end) end)
assert(budget(e.StandardRead)==0)
bad(function() data:GetAsync("key") end)
local ordered=service:GetOrderedDataStore("budget")
limit(e.OrderedWrite,2)
ordered:SetAsync("a",1)
ordered:SetAsync("b",2)
assert(budget(e.OrderedWrite)==0)
bad(function() ordered:IncrementAsync("a") end)
limit(e.OrderedRead,1)
local got=ordered:BatchGetAsync({"a","b"})
assert(got.a.value==1 and got.b.value==2 and budget(e.OrderedRead)==0)
bad(function() ordered:GetAsync("a") end)
limit(e.OrderedList,1)
local sorted=ordered:GetSortedAsync(true,1)
assert(sorted:GetCurrentPage()[1].key=="a" and budget(e.OrderedList)==0)
bad(function() sorted:AdvanceToNextPageAsync() end)
assert(not sorted.IsFinished and sorted:GetCurrentPage()[1].key=="a")
limit(e.StandardList,1)
local listed=service:ListDataStoresAsync("budget")
assert(listed:GetCurrentPage()[1].DataStoreName=="budget" and budget(e.StandardList)==0)
bad(function() data:ListKeysAsync() end)
limit(e.StandardRemove,0)
bad(function() data:RemoveAsync("key") end)
limit(e.OrderedRemove,1)
assert(ordered:RemoveAsync("b")==2 and budget(e.OrderedRemove)==0)
bad(function() ordered:RemoveAsync("a") end)
local n=#game:GetService("Players"):GetPlayers()
assert(n>0)
limit(e.StandardRemove,0,60)
assert(budget(e.StandardRemove)==0)
limit(e.StandardRead,60)
bad(function() limit(e.StandardRead,-1) end)
bad(function() limit(e.StandardRead,1.5) end)
bad(function() limit(e.StandardRead,10001) end)
bad(function() limit(e.StandardRead,1,201) end)
bad(function() limit(e.GetAsync,1) end)
bad(function() budget("not-valid") end)
print("LOCAL_DATA_STORE_BUDGET_FIRST_OK")
"""};
    scene.Scripts.Add(lua);
    var logs=new List<string>();
    long ticks=0;
    var runtime=new LuaXRuntime(scene,output:logs.Add,localStoreBudgetTimestamp:()=>ticks);
    runtime.Run(lua.Id);
    if(!logs.Contains("LOCAL_DATA_STORE_BUDGET_FIRST_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    ticks+=Stopwatch.Frequency;
    var newcomer=new SceneNode{Type="Player",Name="BudgetNewcomer"};
    scene.Players.Children.Add(newcomer);runtime.RegisterExternalSubtree(newcomer);
    ticks+=Stopwatch.Frequency;
    lua.Source="""
local service=game:GetService("DataStoreService")
local e=Enum.DataStoreRequestType
assert(service:GetRequestBudgetForRequestType(e.StandardRead)==2)
assert(service:GetRequestBudgetForRequestType(e.StandardRemove)==2*#game:GetService("Players"):GetPlayers()-1)
assert(service:GetDataStore("budget"):GetAsync("key")==7)
assert(service:GetRequestBudgetForRequestType(e.StandardRead)==1)
print("LOCAL_DATA_STORE_BUDGET_REFILL_OK")
""";
    logs.Clear();runtime.Run(lua.Id);
    if(!logs.Contains("LOCAL_DATA_STORE_BUDGET_REFILL_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    runtime.RemoveExternalSubtree(newcomer);
    ticks+=Stopwatch.Frequency;
    lua.Source="""
local service=game:GetService("DataStoreService")
assert(service:GetRequestBudgetForRequestType(Enum.DataStoreRequestType.StandardRemove)==3*#game:GetService("Players"):GetPlayers()+1)
print("LOCAL_DATA_STORE_BUDGET_ROSTER_OK")
""";
    logs.Clear();runtime.Run(lua.Id);
    if(!logs.Contains("LOCAL_DATA_STORE_BUDGET_ROSTER_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    var client=new SceneNode{Type="Script",Name="BudgetClient",RunContext="Client"};
    scene.Workspace.Children.Add(client);
    var clientLua=new GameScript{Id=client.Id,Source="""
local s=game:GetService("DataStoreService")
assert(not pcall(function() s:GetRequestBudgetForRequestType(Enum.DataStoreRequestType.StandardRead) end))
assert(not pcall(function() s:SetRateLimitForRequestType(Enum.DataStoreRequestType.StandardRead,0,0) end))
print("LOCAL_DATA_STORE_BUDGET_CLIENT_REFUSED_OK")
"""};
    scene.Scripts.Add(clientLua);runtime.RegisterExternalSubtree(client);
    logs.Clear();runtime.Run(clientLua.Id);
    if(!logs.Contains("LOCAL_DATA_STORE_BUDGET_CLIENT_REFUSED_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    runtime.RemoveExternalSubtree(client);scene.Scripts.Remove(clientLua);
    lua.Source="""
local service=game:GetService("DataStoreService")
local e=Enum.DataStoreRequestType
assert(service:GetRequestBudgetForRequestType(e.StandardRead)>10)
assert(service:GetDataStore("budget"):GetAsync("key")==7)
assert(service:GetOrderedDataStore("budget"):GetAsync("a")==1)
assert(service:GetOrderedDataStore("budget"):GetAsync("b")==nil)
print("LOCAL_DATA_STORE_BUDGET_RESET_OK")
""";
    logs.Clear();runtime.RunAll();
    if(!logs.Contains("LOCAL_DATA_STORE_BUDGET_RESET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    foreach(var log in logs)Console.WriteLine(log);
    Console.WriteLine("LOCAL_DATA_STORE_BUDGET_FIRST_OK");
    Console.WriteLine("LOCAL_DATA_STORE_BUDGET_REFILL_OK");
    Console.WriteLine("LOCAL_DATA_STORE_BUDGET_CLIENT_REFUSED_OK");
    Console.WriteLine("LOCAL_DATA_STORE_BUDGET_ROSTER_OK");
}
finally { Directory.Delete(folder,true); }
