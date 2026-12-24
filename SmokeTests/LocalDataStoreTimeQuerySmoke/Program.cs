using System.IO;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;
var folder=Path.Combine(Path.GetTempPath(),"buller-local-time-query-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
    var scene=new GameProject { ProjectPath=folder };
    var logs=new List<string>();
    void Run(string source,string expected)
    {
        var lua=new GameScript { Source=source };
        scene.Scripts.Add(lua);
        var prior=logs.Count;
        new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
        if(!logs.Skip(prior).SequenceEqual([expected,$"{lua.Name} finished."])) throw new Exception(string.Join(" | ",logs));
    }
    Run("""
local store=game:GetService("DataStoreService"):GetDataStore("alpha")
assert(type(store.GetVersionAtTimeAsync)=="function","GetVersionAtTimeAsync missing")
local opts=Instance.new("DataStoreSetOptions")
opts:SetMetadata({stage="first"})
store:SetAsync("key",{value=43},{13},opts)
print("TIME_FIRST_OK")
""","TIME_FIRST_OK");
    Thread.Sleep(20);
    Run("""
local s=game:GetService("DataStoreService")
local store=s:GetDataStore("alpha")
local opts=Instance.new("DataStoreSetOptions")
opts:SetMetadata({stage="second"})
store:SetAsync("key",{value=44},{14,15},opts)
s:GetDataStore("alpha","other"):SetAsync("key",51)
s:GetDataStore("beta"):SetAsync("key",61)
s:GetOrderedDataStore("alpha"):SetAsync("key",71)
print("TIME_SECOND_OK")
""","TIME_SECOND_OK");
    Thread.Sleep(20);
    Run("""
local store=game:GetService("DataStoreService"):GetDataStore("alpha")
assert(store:RemoveAsync("key").value==44)
print("TIME_DELETE_OK")
""","TIME_DELETE_OK");
    Thread.Sleep(20);
    Run("""
local store=game:GetService("DataStoreService"):GetDataStore("alpha")
store:SetAsync("key",{value=45})
print("TIME_REVIVE_OK")
""","TIME_REVIVE_OK");
    var file=Path.Combine(folder,"bullerstudio-datastore-v1.json");
    var before=File.ReadAllBytes(file);
    using var document=JsonDocument.Parse(before);
    var persisted=document.RootElement.GetProperty(JsonSerializer.Serialize(new[]{"alpha","global","key"})).EnumerateArray().ToArray();
    if(persisted.Length!=4)throw new Exception("Unexpected actual version count");
    var ids=persisted.Select(v=>v.GetProperty("Id").GetString()).ToArray();
    var times=persisted.Select(v=>v.GetProperty("Updated").GetInt64()).ToArray();
    if(!times.Zip(times.Skip(1),(a,b)=>a<b).All(v=>v)) throw new Exception("Host clock did not advance between real writes");
    if(persisted[1].GetProperty("Created").GetInt64()!=times[0])throw new Exception("Expected existing key creation versus per-write time distinction");
    Run($$"""
local s=game:GetService("DataStoreService")
local store=s:GetDataStore("alpha")
local expected={"{{ids[0]}}","{{ids[1]}}","{{ids[2]}}","{{ids[3]}}"}
local timestamps={{{times[0]}},{{times[1]}},{{times[2]}},{{times[3]}}}
local function absent(k,t)
  local v,info=store:GetVersionAtTimeAsync(k,t)
  assert(v==nil and info==nil and select("#",store:GetVersionAtTimeAsync(k,t))==2)
end
absent("key",timestamps[1]-1)
absent("missing",timestamps[1])
for _,t in ipairs({timestamps[1],timestamps[2]-1}) do
  local v,info=store:GetVersionAtTimeAsync("key",t)
  assert(v.value==43 and info.Version==expected[1] and typeof(info)=="DataStoreKeyInfo")
  assert(info.CreatedTime==timestamps[1] and info.UpdatedTime==timestamps[1] and info:GetMetadata().stage=="first" and info:GetUserIds()[1]==13)
  assert(select("#",store:GetVersionAtTimeAsync("key",t))==2)
end
for _,t in ipairs({timestamps[2],timestamps[3]-1}) do
  local v,info=store:GetVersionAtTimeAsync("key",t)
  assert(v.value==44 and info.Version==expected[2] and info.CreatedTime==timestamps[1] and info.UpdatedTime==timestamps[2])
  assert(info:GetMetadata().stage=="second" and #info:GetUserIds()==2 and info:GetUserIds()[2]==15)
  v.value=999
  info:GetMetadata().stage="bad"
  info:GetUserIds()[1]=99
  local again,againInfo=store:GetVersionAtTimeAsync("key",t)
  assert(again.value==44 and againInfo:GetMetadata().stage=="second" and againInfo:GetUserIds()[1]==14)
end
absent("key",timestamps[3])
absent("key",timestamps[4]-1)
local restored,info=store:GetVersionAtTimeAsync("key",timestamps[4])
assert(restored.value==45 and info.Version==expected[4] and info.CreatedTime==timestamps[4])
assert(store:GetVersionAtTimeAsync("key",timestamps[4]+1000).value==45)
assert(store:GetVersionAtTimeAsync("key",DateTime.now().UnixTimestampMillis+599000).value==45)
assert(not pcall(function() store:GetVersionAtTimeAsync("key",DateTime.now().UnixTimestampMillis+601000) end))
for _,bad in ipairs({0,-1,1.5,math.huge,0/0,"123",{} }) do assert(not pcall(function() store:GetVersionAtTimeAsync("key",bad) end)) end
assert(not pcall(function() store:GetVersionAtTimeAsync("key") end))
assert(not pcall(function() store:GetVersionAtTimeAsync("key",timestamps[1],0) end))
assert(not pcall(function() store:GetVersionAtTimeAsync({},timestamps[1]) end))
local opts=Instance.new("DataStoreOptions")
opts.AllScopes=true
local scoped=s:GetDataStore("alpha",nil,opts)
assert(scoped:GetVersionAtTimeAsync("global/key",timestamps[2]).value==44)
assert(scoped:GetVersionAtTimeAsync("other/key",timestamps[4])==51)
assert(not pcall(function() scoped:GetVersionAtTimeAsync("key",timestamps[2]) end))
assert(s:GetDataStore("beta"):GetVersionAtTimeAsync("key",timestamps[4])==61)
assert(s:GetOrderedDataStore("alpha").GetVersionAtTimeAsync==nil)
print("TIME_REOPEN_OK")
""","TIME_REOPEN_OK");
    if(!before.SequenceEqual(File.ReadAllBytes(file))) throw new Exception("Time query modified persisted values");
    Run("""
local store=game:GetService("DataStoreService"):GetDataStore("alpha")
local ids={}
local ts={}
for i=1,20 do
  ids[i]=store:SetAsync("retained",i)
  local _,info=store:GetAsync("retained")
  ts[i]=info.UpdatedTime
end
local v,info=store:GetVersionAtTimeAsync("retained",ts[20])
assert(v==20 and info.Version==ids[20])
assert(store:GetVersionAtTimeAsync("retained",ts[5]-1)==nil)
for i=5,20 do
  local latest=i
  for j=i+1,20 do if ts[j]==ts[i] then latest=j end end
  local value,version=store:GetVersionAtTimeAsync("retained",ts[i])
  assert(value==latest and version.Version==ids[latest])
end
print("TIME_RETENTION_AND_TIES_OK")
""","TIME_RETENTION_AND_TIES_OK");
    var transfer=new SceneNode { Type="ModuleScript", Name="Transfer" };
    scene.ReplicatedStorage.Children.Add(transfer);
    scene.Scripts.Add(new GameScript { Id=transfer.Id, Name=transfer.Name, Source="return {}" });
    var server=new GameScript { Source="""
require(game.ReplicatedStorage.Transfer).store=game:GetService("DataStoreService"):GetDataStore("alpha")
print("TIME_SERVER_READY")
""" };
    scene.Scripts.Add(server);
    var client=new SceneNode { Type="Script", Name="Client", RunContext="Client" };
    scene.Workspace.Children.Add(client);
    var clientScript=new GameScript { Id=client.Id, Name=client.Name, Source="""
local t=require(game.ReplicatedStorage.Transfer)
assert(t.store~=nil)
assert(not pcall(function() t.store:GetVersionAtTimeAsync("key",DateTime.now().UnixTimestampMillis) end))
print("TIME_CLIENT_REJECTED")
""" };
    scene.Scripts.Add(clientScript);
    var authRuntime=new LuaXRuntime(scene,output:logs.Add);
    authRuntime.Run(server.Id);authRuntime.Run(clientScript.Id);
    if(!logs.Contains("TIME_SERVER_READY")||!logs.Contains("TIME_CLIENT_REJECTED")) throw new Exception(string.Join(" | ",logs));
    var isolated=new GameProject();
    var isolatedScript=new GameScript { Source="""
local store=game:GetService("DataStoreService"):GetDataStore("alpha")
assert(store:GetVersionAtTimeAsync("key",DateTime.now().UnixTimestampMillis)==nil)
local id=store:SetAsync("key",99)
local _,info=store:GetAsync("key")
local val,history=store:GetVersionAtTimeAsync("key",info.UpdatedTime)
assert(val==99 and history.Version==id)
print("TIME_ISOLATED_MEMORY_OK")
""" };
    isolated.Scripts.Add(isolatedScript);
    new LuaXRuntime(isolated,output:logs.Add).Run(isolatedScript.Id);
    if(!logs.Contains("TIME_ISOLATED_MEMORY_OK")) throw new Exception(string.Join(" | ",logs));
    Console.WriteLine("LOCAL_DATA_STORE_TIME_QUERY_OK");
}
finally { Directory.Delete(folder,true); }
