using System.IO;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;
var folder=Path.Combine(Path.GetTempPath(),"buller-local-global-store-"+Guid.NewGuid().ToString("N"));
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
local s=game:GetService("DataStoreService")
assert(type(s.GetGlobalDataStore)=="function","GetGlobalDataStore missing")
local store=s:GetGlobalDataStore()
assert(store==s:GetGlobalDataStore() and typeof(store)=="DataStore" and store:IsA("DataStore") and store:IsA("GlobalDataStore") and store:IsA("Instance"))
assert(store.Name=="GlobalDataStore")
assert(not pcall(function() s:GetGlobalDataStore("other") end))
assert(not pcall(function() s:GetDataStore("","u") end))
assert(store~=s:GetDataStore("GlobalDataStore","u") and store~=s:GetDataStore("global","u"))
local v,info=store:GetAsync("key")
assert(v==nil and info==nil)
local opts=Instance.new("DataStoreSetOptions")
opts:SetMetadata({source="default"})
local id=store:SetAsync("key",43,{11},opts)
local value,metadata=store:GetAsync("key")
assert(value==43 and metadata.Version==id and metadata:GetMetadata().source=="default" and metadata:GetUserIds()[1]==11)
store:SetAsync("kept",66)
store:SetAsync("gone",88)
store:RemoveAsync("gone")
store:SetAsync("scope/key",99)
local named=s:GetDataStore("GlobalDataStore","u")
named:SetAsync("key",101)
s:GetDataStore("global","u"):SetAsync("key",202)
s:GetDataStore("GlobalDataStore"):SetAsync("key",303)
s:GetOrderedDataStore("GlobalDataStore","u"):SetAsync("key",404)
assert(store:GetAsync("key")==43 and named:GetAsync("key")==101)
print("GLOBAL_WRITE_OK")
""","GLOBAL_WRITE_OK");
    var file=Path.Combine(folder,"bullerstudio-datastore-v1.json");
    var before=File.ReadAllBytes(file);
    using var document=JsonDocument.Parse(before);
    if(!document.RootElement.TryGetProperty(JsonSerializer.Serialize(new[]{"","u","key"}),out var defaultPath)
        ||!document.RootElement.TryGetProperty(JsonSerializer.Serialize(new[]{"GlobalDataStore","u","key"}),out var namedPath)
        ||defaultPath[0].GetProperty("Json").GetString()!="43"||namedPath[0].GetProperty("Json").GetString()!="101")
        throw new Exception("Actual persisted default namespace was not isolated");
    Run("""
local s=game:GetService("DataStoreService")
local store=s:GetGlobalDataStore()
assert(store==s:GetGlobalDataStore())
local value,info=store:GetAsync("key")
assert(value==43 and info:GetMetadata().source=="default" and info:GetUserIds()[1]==11)
assert(store:GetVersionAsync("key",info.Version)==43 and store:GetVersionAtTimeAsync("key",info.UpdatedTime)==43)
local vv=store:ListVersionsAsync("gone"):GetCurrentPage()
assert(#vv==2 and not vv[1].IsDeleted and vv[2].IsDeleted and store:GetVersionAsync("gone",vv[1].Version)==88)
assert(store:GetAsync("gone")==nil and store:GetVersionAtTimeAsync("gone",vv[2].CreatedTime)==nil)
assert(store:GetAsync("scope/key")==99)
local paged=store:ListKeysAsync("k",1)
assert(paged:GetCurrentPage()[1].KeyName=="kept" and not paged.IsFinished)
local cursor=paged.Cursor
assert(store:ListKeysAsync("k",1,cursor):GetCurrentPage()[1].KeyName=="key")
assert(not pcall(function() s:GetDataStore("GlobalDataStore","u"):ListKeysAsync("k",1,cursor) end))
local keys=store:ListKeysAsync():GetCurrentPage()
assert(#keys==4 and keys[1].KeyName=="gone" and keys[4].KeyName=="scope/key")
assert(#store:ListKeysAsync(nil,nil,nil,true):GetCurrentPage()==3)
local named=s:GetDataStore("GlobalDataStore","u")
assert(named:GetAsync("key")==101 and #named:ListKeysAsync():GetCurrentPage()==1)
assert(s:GetDataStore("GlobalDataStore"):GetAsync("key")==303)
assert(s:GetDataStore("global","u"):GetAsync("key")==202)
assert(s:GetOrderedDataStore("GlobalDataStore","u"):GetAsync("key")==404)
local all=s:ListDataStoresAsync():GetCurrentPage()
assert(#all==2 and all[1].DataStoreName=="GlobalDataStore" and all[2].DataStoreName=="global")
print("GLOBAL_REOPEN_OK")
""","GLOBAL_REOPEN_OK");
    if(!before.SequenceEqual(File.ReadAllBytes(file)))throw new Exception("Default store read modified persisted values");
    Run("""
local s=game:GetService("DataStoreService")
local store=s:GetGlobalDataStore()
assert(store:IncrementAsync("key",1)==44)
local value,info=store:UpdateAsync("key",function(old,prior) return old+1,{22},{source="updated"} end)
assert(value==45 and info:GetUserIds()[1]==22 and info:GetMetadata().source=="updated")
assert(s:GetDataStore("GlobalDataStore","u"):GetAsync("key")==101)
print("GLOBAL_UPDATE_OK")
""","GLOBAL_UPDATE_OK");
    var transfer=new SceneNode { Type="ModuleScript",Name="Transfer" };
    scene.ReplicatedStorage.Children.Add(transfer);
    scene.Scripts.Add(new GameScript { Id=transfer.Id,Name=transfer.Name,Source="return {}" });
    var server=new GameScript { Source="""
require(game.ReplicatedStorage.Transfer).store=game:GetService("DataStoreService"):GetGlobalDataStore()
print("GLOBAL_SERVER_READY")
""" };
    scene.Scripts.Add(server);
    var client=new SceneNode { Type="Script",Name="Client",RunContext="Client" };
    scene.Workspace.Children.Add(client);
    var clientScript=new GameScript { Id=client.Id,Name=client.Name,Source="""
assert(not pcall(function() game:GetService("DataStoreService"):GetGlobalDataStore() end))
local handle=require(game.ReplicatedStorage.Transfer).store
assert(handle~=nil and not pcall(function() handle:GetAsync("key") end))
assert(not pcall(function() handle:SetAsync("key",999) end))
print("GLOBAL_CLIENT_REJECTED")
""" };
    scene.Scripts.Add(clientScript);
    var runtime=new LuaXRuntime(scene,output:logs.Add);
    runtime.Run(server.Id);runtime.Run(clientScript.Id);
    if(!logs.Contains("GLOBAL_SERVER_READY")||!logs.Contains("GLOBAL_CLIENT_REJECTED"))throw new Exception(string.Join(" | ",logs));
    var isolated=new GameProject();
    var isolatedScript=new GameScript { Source="""
local s=game:GetService("DataStoreService")
local store=s:GetGlobalDataStore()
assert(store:GetAsync("key")==nil)
store:SetAsync("key",11)
assert(store:GetAsync("key")==11 and #s:ListDataStoresAsync():GetCurrentPage()==0)
print("GLOBAL_MEMORY_ISOLATED_OK")
""" };
    isolated.Scripts.Add(isolatedScript);
    new LuaXRuntime(isolated,output:logs.Add).Run(isolatedScript.Id);
    if(!logs.Contains("GLOBAL_MEMORY_ISOLATED_OK"))throw new Exception(string.Join(" | ",logs));
    Console.WriteLine("LOCAL_GLOBAL_DATA_STORE_OK");
}
finally { Directory.Delete(folder,true); }
