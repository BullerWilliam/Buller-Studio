using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;
var folder=Path.Combine(Path.GetTempPath(),"buller-local-batch-"+Guid.NewGuid().ToString("N"));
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
local store=s:GetOrderedDataStore("scores")
assert(type(store.BatchGetAsync)=="function","BatchGetAsync missing")
store:SetAsync("positive",43)
store:SetAsync("zero",0)
store:SetAsync("negative",-7)
store:SetAsync("removed",9)
store:RemoveAsync("removed")
store:SetAsync("ø-key",8)
store:SetAsync("__index",10)
s:GetOrderedDataStore("scores","other"):SetAsync("positive",202)
s:GetOrderedDataStore("other"):SetAsync("positive",303)
s:GetDataStore("scores"):SetAsync("positive",{value=404})
print("BATCH_WRITE_OK")
""","BATCH_WRITE_OK");
    var file=Path.Combine(folder,"bullerstudio-datastore-v1.json");
    var before=File.ReadAllBytes(file);
    Run("""
local s=game:GetService("DataStoreService")
local store=s:GetOrderedDataStore("scores")
local r=store:BatchGetAsync({"positive","zero","negative","removed","missing","ø-key","positive","__index"})
assert(type(r)=="table" and r.positive.value==43 and r.zero.value==0 and r.negative.value==-7 and r["ø-key"].value==8 and r.__index.value==10)
assert(r.removed==nil and r.missing==nil)
local n=0
for k,v in pairs(r) do
    n=n+1
    assert(type(k)=="string" and type(v)=="table" and type(v.value)=="number")
    local fields=0
    for name in pairs(v) do assert(name=="value");fields=fields+1 end
    assert(fields==1)
    local value,info=store:GetAsync(k)
    assert(value==v.value and info==nil)
end
assert(n==5 and select("#",store:BatchGetAsync({"positive"}))==1)
assert(type(s:GetDataStore("scores").BatchGetAsync)=="function")
local ok,message=pcall(function() s:GetDataStore("scores"):BatchGetAsync({"positive"}) end)
assert(not ok and string.find(tostring(message),"OrderedDataStore",1,true))
assert(s:GetOrderedDataStore("scores","other"):BatchGetAsync({"positive","zero"}).positive.value==202)
assert(s:GetOrderedDataStore("scores","other"):BatchGetAsync({"positive","zero"}).zero==nil)
assert(s:GetOrderedDataStore("other"):BatchGetAsync({"positive"}).positive.value==303)
assert(next(store:BatchGetAsync({"missing","removed"}))==nil)
assert(store:BatchGetAsync({"positive"},{unused=true}).positive.value==43)
r.positive.value=999
r.zero=nil
assert(store:BatchGetAsync({"positive","zero"}).positive.value==43 and store:BatchGetAsync({"zero"}).zero.value==0)
local hundred={}
for i=1,100 do hundred[i]="positive" end
assert(store:BatchGetAsync(hundred).positive.value==43)
hundred[101]="positive"
assert(not pcall(function() store:BatchGetAsync(hundred) end))
assert(not pcall(function() store:BatchGetAsync({}) end))
assert(not pcall(function() store:BatchGetAsync({[1]="positive",[3]="zero"}) end))
assert(not pcall(function() store:BatchGetAsync({"positive",named="negative"}) end))
assert(not pcall(function() store:BatchGetAsync({"positive",7}) end))
assert(not pcall(function() store:BatchGetAsync({""}) end))
assert(not pcall(function() store:BatchGetAsync({string.rep("x",129)}) end))
assert(not pcall(function() store:BatchGetAsync("positive") end))
assert(not pcall(function() store:BatchGetAsync({"positive"},7) end))
assert(not pcall(function() store:BatchGetAsync({"positive"},nil,1) end))
assert(not pcall(function() store:BatchGetAsync(Instance.new("Folder")) end))
print("BATCH_REOPEN_OK")
""","BATCH_REOPEN_OK");
    if(!before.SequenceEqual(File.ReadAllBytes(file)))throw new Exception("Batch read modified persisted values");
    using(var guard=new FileStream(file+".lock",FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        Run("""
local store=game:GetService("DataStoreService"):GetOrderedDataStore("scores")
assert(not pcall(function() store:BatchGetAsync({"positive","zero"}) end))
print("BATCH_LOCK_REFUSED_OK")
""","BATCH_LOCK_REFUSED_OK");
    if(!before.SequenceEqual(File.ReadAllBytes(file)))throw new Exception("Failed batch read modified persisted values");
    Run("""
local store=game:GetService("DataStoreService"):GetOrderedDataStore("scores")
local snapshot=store:BatchGetAsync({"positive","zero"})
store:IncrementAsync("positive",1)
store:RemoveAsync("zero")
assert(snapshot.positive.value==43 and snapshot.zero.value==0)
local later=store:BatchGetAsync({"positive","zero"})
assert(later.positive.value==44 and later.zero==nil)
print("BATCH_LATEST_OK")
""","BATCH_LATEST_OK");
    var transfer=new SceneNode { Type="ModuleScript",Name="Transfer" };
    scene.ReplicatedStorage.Children.Add(transfer);
    scene.Scripts.Add(new GameScript { Id=transfer.Id,Name=transfer.Name,Source="return {}" });
    var server=new GameScript { Source="""
require(game.ReplicatedStorage.Transfer).store=game:GetService("DataStoreService"):GetOrderedDataStore("scores")
print("BATCH_SERVER_READY")
""" };
    scene.Scripts.Add(server);
    var client=new SceneNode { Type="Script",Name="Client",RunContext="Client" };
    scene.Workspace.Children.Add(client);
    var clientScript=new GameScript { Id=client.Id,Name=client.Name,Source="""
local handle=require(game.ReplicatedStorage.Transfer).store
assert(handle~=nil and not pcall(function() handle:BatchGetAsync({"positive"}) end))
print("BATCH_CLIENT_REJECTED")
""" };
    scene.Scripts.Add(clientScript);
    var runtime=new LuaXRuntime(scene,output:logs.Add);
    runtime.Run(server.Id);runtime.Run(clientScript.Id);
    if(!logs.Contains("BATCH_SERVER_READY")||!logs.Contains("BATCH_CLIENT_REJECTED"))throw new Exception(string.Join(" | ",logs));
    var isolated=new GameProject();
    var isolatedScript=new GameScript { Source="""
local store=game:GetService("DataStoreService"):GetOrderedDataStore("scores")
assert(next(store:BatchGetAsync({"positive"}))==nil)
store:SetAsync("positive",11)
assert(store:BatchGetAsync({"positive"}).positive.value==11)
print("BATCH_MEMORY_ISOLATED_OK")
""" };
    isolated.Scripts.Add(isolatedScript);
    new LuaXRuntime(isolated,output:logs.Add).Run(isolatedScript.Id);
    if(!logs.Contains("BATCH_MEMORY_ISOLATED_OK"))throw new Exception(string.Join(" | ",logs));
    Console.WriteLine("LOCAL_ORDERED_BATCH_GET_OK");
}
finally { Directory.Delete(folder,true); }
