using System.IO;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;
var folder=Path.Combine(Path.GetTempPath(),"buller-local-versions-"+Guid.NewGuid().ToString("N"));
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
assert(type(store.ListVersionsAsync)=="function","ListVersionsAsync missing")
local empty=store:ListVersionsAsync("missing")
assert(typeof(empty)=="DataStoreVersionPages" and empty:IsA("Pages") and empty.IsFinished and #empty:GetCurrentPage()==0)
assert(not pcall(function() empty:AdvanceToNextPageAsync() end))
store:SetAsync("key",43)
print("VERSIONS_FIRST_WRITE_OK")
""","VERSIONS_FIRST_WRITE_OK");
    Thread.Sleep(20);
    Run("""
local s=game:GetService("DataStoreService")
local store=s:GetDataStore("alpha")
store:SetAsync("key",44)
s:GetDataStore("alpha","other"):SetAsync("key",51)
s:GetDataStore("beta"):SetAsync("key",61)
s:GetOrderedDataStore("alpha"):SetAsync("key",71)
print("VERSIONS_SECOND_WRITE_OK")
""","VERSIONS_SECOND_WRITE_OK");
    Thread.Sleep(20);
    Run("""
local store=game:GetService("DataStoreService"):GetDataStore("alpha")
assert(store:RemoveAsync("key")==44)
print("VERSIONS_DELETE_OK")
""","VERSIONS_DELETE_OK");
    Thread.Sleep(20);
    Run("""
local store=game:GetService("DataStoreService"):GetDataStore("alpha")
store:SetAsync("key",45)
print("VERSIONS_REVIVE_OK")
""","VERSIONS_REVIVE_OK");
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
local p=store:ListVersionsAsync("key",nil,nil,nil,2)
assert(p:IsA("DataStoreVersionPages") and p:IsA("Pages") and not p.IsFinished)
local first=p:GetCurrentPage()
assert(#first==2 and first[1].Version==expected[1] and first[2].Version==expected[2])
assert(typeof(first[1])=="DataStoreObjectVersionInfo" and first[1]:IsA("DataStoreObjectVersionInfo") and first[1]:IsA("Instance"))
assert(first[1].CreatedTime==timestamps[1] and first[2].CreatedTime==timestamps[2] and not first[2].IsDeleted)
assert(store:GetVersionAsync("key",first[1].Version)==43 and store:GetVersionAsync("key",first[2].Version)==44)
assert(not pcall(function() first[1].Version="bad" end))
assert(not pcall(function() first[1].CreatedTime=0 end))
assert(not pcall(function() first[1].IsDeleted=true end))
assert(not pcall(function() p.IsFinished=true end))
first[1]=nil
assert(#p:GetCurrentPage()==2)
p:AdvanceToNextPageAsync()
assert(p.IsFinished and #p:GetCurrentPage()==2)
local second=p:GetCurrentPage()
assert(second[1].Version==expected[3] and second[1].IsDeleted and second[1].CreatedTime==timestamps[3])
assert(second[2].Version==expected[4] and not second[2].IsDeleted and second[2].CreatedTime==timestamps[4])
assert(store:GetVersionAsync("key",second[1].Version)==nil and store:GetVersionAsync("key",second[2].Version)==45)
assert(not pcall(function() p:AdvanceToNextPageAsync() end))
local reverse=store:ListVersionsAsync("key",Enum.SortDirection.Descending)
assert(reverse.IsFinished and #reverse:GetCurrentPage()==4)
for i,v in ipairs(reverse:GetCurrentPage()) do assert(v.Version==expected[5-i] and v.CreatedTime==timestamps[5-i]) end
local ranged=store:ListVersionsAsync("key",Enum.SortDirection.Ascending,timestamps[2],timestamps[3],1)
assert(ranged:GetCurrentPage()[1].Version==expected[2] and not ranged.IsFinished)
ranged:AdvanceToNextPageAsync()
assert(ranged.IsFinished and ranged:GetCurrentPage()[1].Version==expected[3])
assert(#store:ListVersionsAsync("key",nil,timestamps[3],0):GetCurrentPage()==2)
assert(#store:ListVersionsAsync("key",nil,0,timestamps[2]):GetCurrentPage()==2)
assert(#store:ListVersionsAsync("key",nil,timestamps[4]+1):GetCurrentPage()==0)
assert(#store:ListVersionsAsync("key",nil,timestamps[2],timestamps[2]):GetCurrentPage()==1)
assert(not pcall(function() store:ListVersionsAsync("key",nil,timestamps[4],timestamps[1]) end))
assert(not pcall(function() store:ListVersionsAsync("key",nil,-1) end))
assert(not pcall(function() store:ListVersionsAsync("key",nil,0,0,1025) end))
assert(not pcall(function() store:ListVersionsAsync("key",nil,0,0,1.5) end))
assert(not pcall(function() store:ListVersionsAsync("key","bad") end))
assert(not pcall(function() store:ListVersionsAsync({}) end))
local opts=Instance.new("DataStoreOptions")
opts.AllScopes=true
local scoped=s:GetDataStore("alpha",nil,opts)
assert(#scoped:ListVersionsAsync("global/key"):GetCurrentPage()==4)
local other=scoped:ListVersionsAsync("other/key"):GetCurrentPage()
assert(#other==1 and scoped:GetVersionAsync("other/key",other[1].Version)==51)
assert(not pcall(function() scoped:ListVersionsAsync("key") end))
assert(#s:GetDataStore("beta"):ListVersionsAsync("key"):GetCurrentPage()==1)
assert(s:GetOrderedDataStore("alpha").ListVersionsAsync==nil)
assert(#store:ListVersionsAsync("key",nil,0,0,0):GetCurrentPage()==4)
print("VERSIONS_REOPEN_OK")
""","VERSIONS_REOPEN_OK");
    if(!before.SequenceEqual(File.ReadAllBytes(file))) throw new Exception("Version listing modified persisted values");
    Run("""
local s=game:GetService("DataStoreService")
local store=s:GetDataStore("alpha")
local ids={}
for i=1,20 do ids[i]=store:SetAsync("retained",i) end
local all=store:ListVersionsAsync("retained")
assert(all.IsFinished and #all:GetCurrentPage()==16)
for i,v in ipairs(all:GetCurrentPage()) do assert(v.Version==ids[i+4]) end
local reverse=store:ListVersionsAsync("retained",Enum.SortDirection.Descending)
for i,v in ipairs(reverse:GetCurrentPage()) do assert(v.Version==ids[21-i]) end
local snapshot=store:ListVersionsAsync("retained",nil,nil,nil,8)
local newID=store:SetAsync("retained",21)
assert(snapshot:GetCurrentPage()[1].Version==ids[5])
snapshot:AdvanceToNextPageAsync()
assert(snapshot.IsFinished and snapshot:GetCurrentPage()[8].Version==ids[20])
local latest=store:ListVersionsAsync("retained",Enum.SortDirection.Descending)
assert(latest:GetCurrentPage()[1].Version==newID and latest:GetCurrentPage()[16].Version==ids[6])
print("VERSIONS_RETENTION_SNAPSHOT_OK")
""","VERSIONS_RETENTION_SNAPSHOT_OK");
    var transfer=new SceneNode { Type="ModuleScript", Name="Transfer" };
    scene.ReplicatedStorage.Children.Add(transfer);
    scene.Scripts.Add(new GameScript { Id=transfer.Id, Name=transfer.Name, Source="return {}" });
    var server=new GameScript { Source="""
local t=require(game.ReplicatedStorage.Transfer)
t.store=game:GetService("DataStoreService"):GetDataStore("alpha")
t.pages=t.store:ListVersionsAsync("retained",nil,nil,nil,1)
print("VERSIONS_SERVER_READY")
""" };
    scene.Scripts.Add(server);
    var client=new SceneNode { Type="Script", Name="Client", RunContext="Client" };
    scene.Workspace.Children.Add(client);
    var clientScript=new GameScript { Id=client.Id, Name=client.Name, Source="""
local t=require(game.ReplicatedStorage.Transfer)
assert(t.store~=nil and t.pages~=nil and not t.pages.IsFinished)
assert(not pcall(function() t.store:ListVersionsAsync("retained") end))
assert(not pcall(function() t.pages:GetCurrentPage() end))
assert(not pcall(function() t.pages:AdvanceToNextPageAsync() end))
print("VERSIONS_CLIENT_REJECTED")
""" };
    scene.Scripts.Add(clientScript);
    var authRuntime=new LuaXRuntime(scene,output:logs.Add);
    authRuntime.Run(server.Id);authRuntime.Run(clientScript.Id);
    if(!logs.Contains("VERSIONS_SERVER_READY")||!logs.Contains("VERSIONS_CLIENT_REJECTED")) throw new Exception(string.Join(" | ",logs));
    Console.WriteLine("LOCAL_DATA_STORE_VERSIONS_OK");
}
finally { Directory.Delete(folder,true); }
