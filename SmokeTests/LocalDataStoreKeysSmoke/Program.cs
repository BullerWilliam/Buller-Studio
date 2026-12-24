using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;
var folder=Path.Combine(Path.GetTempPath(),"buller-local-keys-"+Guid.NewGuid().ToString("N"));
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
local service=game:GetService("DataStoreService")
local store=service:GetDataStore("alpha")
assert(type(store.ListKeysAsync)=="function","ListKeysAsync missing")
local empty=store:ListKeysAsync()
assert(typeof(empty)=="DataStoreKeyPages" and empty:IsA("Pages") and empty.IsFinished and empty.Cursor=="" and #empty:GetCurrentPage()==0)
assert(not pcall(function() empty:AdvanceToNextPageAsync() end))
store:SetAsync("itemA",11)
store:SetAsync("itemB",12)
store:RemoveAsync("itemB")
store:SetAsync("itemC",13)
store:SetAsync("itemD",14)
store:RemoveAsync("itemD")
store:SetAsync("itemD",15)
store:SetAsync("ø-key",16)
store:RemoveAsync("neverWritten")
service:GetDataStore("alpha","other"):SetAsync("itemA",31)
service:GetDataStore("alpha","other"):SetAsync("nested/key",32)
service:GetDataStore("beta"):SetAsync("secret",41)
service:GetOrderedDataStore("alpha"):SetAsync("orderedOnly",1)
print("KEYS_WRITE_OK")
""","KEYS_WRITE_OK");
    var file=Path.Combine(folder,"bullerstudio-datastore-v1.json");
    var before=File.ReadAllBytes(file);
    Run("""
local s=game:GetService("DataStoreService")
local store=s:GetDataStore("alpha")
local p=store:ListKeysAsync("item",2)
assert(p:IsA("DataStoreKeyPages") and p:IsA("Pages") and not p.IsFinished and p.Cursor~="")
local first=p:GetCurrentPage()
assert(#first==2 and first[1].KeyName=="itemA" and first[2].KeyName=="itemB")
assert(typeof(first[1])=="DataStoreKey" and first[1]:IsA("DataStoreKey") and first[1]:IsA("Instance"))
assert(store:GetAsync(first[1].KeyName)==11 and store:GetAsync(first[2].KeyName)==nil)
assert(not pcall(function() first[1].KeyName="bad" end))
assert(not pcall(function() p.Cursor="bad" end))
assert(not pcall(function() p.IsFinished=true end))
first[1]=nil
assert(#p:GetCurrentPage()==2)
local cursor=p.Cursor
local resumed=store:ListKeysAsync("item",2,cursor)
local page2=resumed:GetCurrentPage()
assert(#page2==2 and page2[1].KeyName=="itemC" and page2[2].KeyName=="itemD" and resumed.IsFinished and resumed.Cursor=="")
p:AdvanceToNextPageAsync()
assert(p.IsFinished and p.Cursor=="" and p:GetCurrentPage()[1].KeyName=="itemC")
assert(not pcall(function() p:AdvanceToNextPageAsync() end))
assert(not pcall(function() store:ListKeysAsync("it",1,cursor) end))
assert(not pcall(function() store:ListKeysAsync("item",1,cursor,true) end))
assert(not pcall(function() s:GetDataStore("beta"):ListKeysAsync("item",1,cursor) end))
assert(not pcall(function() s:GetDataStore("alpha","other"):ListKeysAsync("item",1,cursor) end))
assert(not pcall(function() store:ListKeysAsync("item",1,"bad") end))
assert(not pcall(function() store:ListKeysAsync("item",-1) end))
assert(not pcall(function() store:ListKeysAsync("item",1.5) end))
assert(not pcall(function() store:ListKeysAsync({},1) end))
assert(not pcall(function() store:ListKeysAsync("item",1,nil,"true") end))
local live=store:ListKeysAsync("item",2,nil,true)
assert(#live:GetCurrentPage()==2 and live:GetCurrentPage()[1].KeyName=="itemA" and live:GetCurrentPage()[2].KeyName=="itemC" and not live.IsFinished)
local liveCursor=live.Cursor
live:AdvanceToNextPageAsync()
assert(live.IsFinished and live:GetCurrentPage()[1].KeyName=="itemD" and store:GetAsync("itemD")==15)
assert(store:ListKeysAsync("item",1,liveCursor,true):GetCurrentPage()[1].KeyName=="itemD")
local all=store:ListKeysAsync(nil,0)
assert(all.IsFinished and #all:GetCurrentPage()==5 and all:GetCurrentPage()[5].KeyName=="ø-key")
assert(#store:ListKeysAsync("ordered"):GetCurrentPage()==0 and #store:ListKeysAsync("never"):GetCurrentPage()==0)
assert(#store:ListKeysAsync("missing"):GetCurrentPage()==0)
local opts=Instance.new("DataStoreOptions")
opts.AllScopes=true
local scoped=s:GetDataStore("alpha",nil,opts)
local ap=scoped:ListKeysAsync(nil,10)
assert(ap.IsFinished and #ap:GetCurrentPage()==7)
local keys=ap:GetCurrentPage()
assert(keys[1].KeyName=="global/itemA" and keys[6].KeyName=="other/itemA" and keys[7].KeyName=="other/nested/key")
assert(scoped:GetAsync(keys[6].KeyName)==31 and scoped:GetAsync(keys[7].KeyName)==32)
assert(#scoped:ListKeysAsync("other/"):GetCurrentPage()==2)
assert(not pcall(function() scoped:ListKeysAsync("item",1,cursor) end))
assert(#scoped:ListKeysAsync(nil,10,nil,true):GetCurrentPage()==6)
print("KEYS_REOPEN_OK")
""","KEYS_REOPEN_OK");
    if(!before.SequenceEqual(File.ReadAllBytes(file))) throw new Exception("Listing modified persisted store data");
    Run("""
local s=game:GetService("DataStoreService")
local store=s:GetDataStore("alpha")
local p=store:ListKeysAsync("item",1,nil,true)
assert(p:GetCurrentPage()[1].KeyName=="itemA")
store:SetAsync("itemAA",18)
store:RemoveAsync("itemC")
p:AdvanceToNextPageAsync()
assert(p:GetCurrentPage()[1].KeyName=="itemAA")
p:AdvanceToNextPageAsync()
assert(p:GetCurrentPage()[1].KeyName=="itemD" and p.IsFinished)
for i=1,51 do store:SetAsync(string.format("page%02d",i),i) end
local pages=store:ListKeysAsync("page")
assert(#pages:GetCurrentPage()==50 and not pages.IsFinished and pages:GetCurrentPage()[50].KeyName=="page50")
pages:AdvanceToNextPageAsync()
assert(pages.IsFinished and #pages:GetCurrentPage()==1 and pages:GetCurrentPage()[1].KeyName=="page51")
local prefix=string.rep("ø",60)
store:SetAsync(prefix.."A",1)
store:SetAsync(prefix.."B",2)
local long=store:ListKeysAsync(prefix,1)
assert(store:ListKeysAsync(prefix,1,long.Cursor):GetCurrentPage()[1].KeyName==prefix.."B")
print("KEYS_LIVE_AND_DEFAULT_OK")
""","KEYS_LIVE_AND_DEFAULT_OK");
    Run("""
local s=game:GetService("DataStoreService")
s:GetDataStore("edge","a"):SetAsync("b/c",1)
s:GetDataStore("edge","a/b"):SetAsync("c",2)
local options=Instance.new("DataStoreOptions")
options.AllScopes=true
local edge=s:GetDataStore("edge",nil,options)
local p=edge:ListKeysAsync("a/b/",1)
assert(p:GetCurrentPage()[1].KeyName=="a/b/c" and not p.IsFinished)
local second=edge:ListKeysAsync("a/b/",1,p.Cursor)
assert(second:GetCurrentPage()[1].KeyName=="a/b/c" and second.IsFinished)
p:AdvanceToNextPageAsync()
assert(#p:GetCurrentPage()==1 and p.IsFinished)
print("KEYS_AMBIGUOUS_DISPLAY_NOT_COLLAPSED_OK")
""","KEYS_AMBIGUOUS_DISPLAY_NOT_COLLAPSED_OK");
    var client=new SceneNode { Type="Script", Name="Client", RunContext="Client" };
    scene.Workspace.Children.Add(client);
    var transfer=new SceneNode { Type="ModuleScript", Name="Transfer" };
    scene.ReplicatedStorage.Children.Add(transfer);
    scene.Scripts.Add(new GameScript { Id=transfer.Id, Name=transfer.Name, Source="return {}" });
    var serverScript=new GameScript { Source="""
local t=require(game.ReplicatedStorage.Transfer)
t.store=game:GetService("DataStoreService"):GetDataStore("alpha")
t.pages=t.store:ListKeysAsync("page",1)
print("KEYS_SERVER_READY")
""" };
    scene.Scripts.Add(serverScript);
    var clientScript=new GameScript { Id=client.Id, Name=client.Name, Source="""
assert(not pcall(function() game:GetService("DataStoreService"):GetDataStore("alpha"):ListKeysAsync() end))
local t=require(game.ReplicatedStorage.Transfer)
assert(t.store~=nil and t.pages~=nil and not t.pages.IsFinished)
assert(not pcall(function() t.store:ListKeysAsync() end))
assert(not pcall(function() t.pages:GetCurrentPage() end))
assert(not pcall(function() t.pages:AdvanceToNextPageAsync() end))
print("KEYS_CLIENT_REJECTED")
""" };
    scene.Scripts.Add(clientScript);
    var authRuntime=new LuaXRuntime(scene,output:logs.Add);
    authRuntime.Run(serverScript.Id);
    authRuntime.Run(clientScript.Id);
    if(!logs.Contains("KEYS_CLIENT_REJECTED")) throw new Exception(string.Join(" | ",logs));
    var memory=new GameProject();
    var isolated=new GameScript { Source="""
assert(#game:GetService("DataStoreService"):GetDataStore("alpha"):ListKeysAsync():GetCurrentPage()==0)
print("KEYS_ISOLATED_OK")
""" };
    memory.Scripts.Add(isolated);
    new LuaXRuntime(memory,output:logs.Add).Run(isolated.Id);
    if(!logs.Contains("KEYS_ISOLATED_OK")) throw new Exception(string.Join(" | ",logs));
    Console.WriteLine("LOCAL_DATA_STORE_KEYS_OK");
}
finally { Directory.Delete(folder,true); }
