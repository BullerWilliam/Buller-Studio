using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var folder=Path.Combine(Path.GetTempPath(),"buller-local-listing-"+Guid.NewGuid().ToString("N"));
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
assert(type(service.ListDataStoresAsync)=="function","ListDataStoresAsync missing")
local empty=service:ListDataStoresAsync()
assert(typeof(empty)=="DataStoreListingPages" and empty:IsA("Pages") and empty.IsFinished and empty.Cursor=="" and #empty:GetCurrentPage()==0)
assert(not pcall(function() empty:AdvanceToNextPageAsync() end))
service:GetDataStore("alpha"):SetAsync("key",43)
service:GetDataStore("alpha","scope"):SetAsync("key",44)
service:GetDataStore("alphaB"):SetAsync("key",1)
service:GetDataStore("alphaC"):SetAsync("key",2)
local deleted=service:GetDataStore("alphaD")
deleted:SetAsync("key",3)
deleted:RemoveAsync("key")
service:GetDataStore("beta"):SetAsync("key",5)
service:GetDataStore("unused")
service:GetOrderedDataStore("alphaOrdered"):SetAsync("key",100)
service:GetDataStore("ø-test"):SetAsync("key",6)
print("LISTING_WRITE_OK")
""","LISTING_WRITE_OK");
    var file=Path.Combine(folder,"bullerstudio-datastore-v1.json");
    var before=File.ReadAllBytes(file);
    Run("""
local s=game:GetService("DataStoreService")
local p=s:ListDataStoresAsync("alpha",2)
assert(typeof(p)=="DataStoreListingPages" and p:IsA("Instance") and not p.IsFinished and p.Cursor~="")
local first=p:GetCurrentPage()
assert(#first==2 and first[1].DataStoreName=="alpha" and first[2].DataStoreName=="alphaB")
assert(typeof(first[1])=="DataStoreInfo" and first[1]:IsA("DataStoreInfo") and first[1]:IsA("Instance"))
assert(first[1].CreatedTime>0 and first[1].UpdatedTime>=first[1].CreatedTime)
local _,keyA=s:GetDataStore("alpha"):GetAsync("key")
local _,keyB=s:GetDataStore("alpha","scope"):GetAsync("key")
assert(first[1].CreatedTime==math.min(keyA.CreatedTime,keyB.CreatedTime) and first[1].UpdatedTime==math.max(keyA.UpdatedTime,keyB.UpdatedTime))
assert(not pcall(function() first[1].DataStoreName="bad" end))
assert(not pcall(function() p.Cursor="bad" end))
assert(not pcall(function() p.IsFinished=true end))
first[1]=nil
assert(#p:GetCurrentPage()==2)
local cursor=p.Cursor
local resumed=s:ListDataStoresAsync("alpha",2,cursor)
local page2=resumed:GetCurrentPage()
assert(#page2==2 and page2[1].DataStoreName=="alphaC" and page2[2].DataStoreName=="alphaD")
assert(resumed.IsFinished and resumed.Cursor=="")
p:AdvanceToNextPageAsync()
assert(p.IsFinished and p.Cursor=="" and p:GetCurrentPage()[1].DataStoreName=="alphaC")
assert(not pcall(function() p:AdvanceToNextPageAsync() end))
assert(not pcall(function() s:ListDataStoresAsync("beta",1,cursor) end))
assert(not pcall(function() s:ListDataStoresAsync("alpha",1,"bad") end))
assert(not pcall(function() s:ListDataStoresAsync("alpha",-1) end))
assert(not pcall(function() s:ListDataStoresAsync("alpha",1.5) end))
assert(not pcall(function() s:ListDataStoresAsync({},1) end))
local all=s:ListDataStoresAsync(nil,0)
assert(all.IsFinished and #all:GetCurrentPage()==6)
assert(all:GetCurrentPage()[6].DataStoreName=="ø-test")
assert(s:ListDataStoresAsync("ø",1):GetCurrentPage()[1].DataStoreName=="ø-test")
assert(#s:ListDataStoresAsync("missing"):GetCurrentPage()==0)
print("LISTING_REOPEN_OK")
""","LISTING_REOPEN_OK");
    if(!before.SequenceEqual(File.ReadAllBytes(file))) throw new Exception("Listing modified persisted store data");
    Run("""
local s=game:GetService("DataStoreService")
local p=s:ListDataStoresAsync("alpha",1)
assert(p:GetCurrentPage()[1].DataStoreName=="alpha")
s:GetDataStore("alphaA"):SetAsync("key",1)
p:AdvanceToNextPageAsync()
assert(p:GetCurrentPage()[1].DataStoreName=="alphaA")
print("LISTING_LIVE_ADVANCE_OK")
""","LISTING_LIVE_ADVANCE_OK");
    Run("""
local s=game:GetService("DataStoreService")
for i=1,33 do s:GetDataStore(string.format("page%02d",i)):SetAsync("key",i) end
local p=s:ListDataStoresAsync("page")
assert(#p:GetCurrentPage()==32 and p:GetCurrentPage()[32].DataStoreName=="page32" and not p.IsFinished)
p:AdvanceToNextPageAsync()
assert(#p:GetCurrentPage()==1 and p:GetCurrentPage()[1].DataStoreName=="page33" and p.IsFinished and p.Cursor=="")
local prefix=string.rep("ø",60)
s:GetDataStore(prefix.."A"):SetAsync("key",1)
s:GetDataStore(prefix.."B"):SetAsync("key",2)
local long=s:ListDataStoresAsync(prefix,1)
assert(long:GetCurrentPage()[1].DataStoreName==prefix.."A")
assert(s:ListDataStoresAsync(prefix,1,long.Cursor):GetCurrentPage()[1].DataStoreName==prefix.."B")
print("LISTING_DEFAULT_AND_LONG_CURSOR_OK")
""","LISTING_DEFAULT_AND_LONG_CURSOR_OK");
    var client=new SceneNode { Type="Script", Name="Client", RunContext="Client" };
    scene.Workspace.Children.Add(client);
    var clientScript=new GameScript { Id=client.Id, Name=client.Name, Source="""
assert(not pcall(function() game:GetService("DataStoreService"):ListDataStoresAsync() end))
print("LISTING_CLIENT_REJECTED")
""" };
    scene.Scripts.Add(clientScript);
    new LuaXRuntime(scene,output:logs.Add).Run(clientScript.Id);
    if(!logs.Contains("LISTING_CLIENT_REJECTED")) throw new Exception(string.Join(" | ",logs));
    var memory=new GameProject();
    var isolated=new GameScript { Source="""
assert(#game:GetService("DataStoreService"):ListDataStoresAsync():GetCurrentPage()==0)
print("LISTING_ISOLATED_OK")
""" };
    memory.Scripts.Add(isolated);
    new LuaXRuntime(memory,output:logs.Add).Run(isolated.Id);
    if(!logs.Contains("LISTING_ISOLATED_OK")) throw new Exception(string.Join(" | ",logs));
    Console.WriteLine("LOCAL_DATA_STORE_LISTING_OK");
}
finally { Directory.Delete(folder,true); }
