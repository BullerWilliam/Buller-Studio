using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var folder=Path.Combine(Path.GetTempPath(),"buller-local-store-smoke-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
    var scene=new GameProject{ProjectPath=folder};
    var lua=new GameScript{Source="""
        local service=game:GetService("DataStoreService")
        assert(service==game.DataStoreService and service==game:FindService("DataStoreService"))
        assert(typeof(service)=="DataStoreService" and service:IsA("Instance"))
        local data=service:GetDataStore("player")
        local same=service:GetDataStore("player")
        local other=service:GetDataStore("player","other")
        assert(data==same and data:IsA("GlobalDataStore") and data:IsA("DataStore"))
        local val,info=data:GetAsync("key")
        assert(val==nil and info==nil)
        local opts=Instance.new("DataStoreSetOptions")
        opts:SetMetadata({source="test"})
        local payload={nested={1,2}}
        local version=data:SetAsync("key",payload,{42},opts)
        assert(type(version)=="string")
        payload.nested[1]=100
        val,info=data:GetAsync("key")
        assert(val.nested[1]==1 and info.Version==version and info:GetMetadata().source=="test" and info:GetUserIds()[1]==42)
        assert(type(info.CreatedTime)=="number" and info.UpdatedTime>=info.CreatedTime)
        val.nested[1]=99
        assert(same:GetAsync("key").nested[1]==1 and other:GetAsync("key")==nil)
        local new,updated=data:UpdateAsync("key",function(old,oldInfo)
            old.nested[1]=3
            return old,oldInfo:GetUserIds(),oldInfo:GetMetadata()
        end)
        assert(new.nested[1]==3 and updated.Version~=version and updated:GetMetadata().source=="test")
        local old,oldInfo=data:GetVersionAsync("key",version)
        assert(old.nested[1]==1 and oldInfo.Version==version)
        assert(data:UpdateAsync("key",function() return nil end)==nil and data:GetAsync("key").nested[1]==3)
        assert(data:IncrementAsync("counter",2)==2)
        assert(data:IncrementAsync("counter",3)==5)
        assert(not pcall(function() data:IncrementAsync("counter",1.5) end))
        local removed,previous=data:RemoveAsync("key")
        assert(removed.nested[1]==3 and previous.Version==updated.Version and data:GetAsync("key")==nil)
        assert(data:GetVersionAsync("key",version).nested[1]==1)
        local bad={}; bad.self=bad
        assert(not pcall(function() data:SetAsync("invalid",bad) end))
        other:SetAsync("key","isolated")
        local all=Instance.new("DataStoreOptions")
        all.AllScopes=true
        local scoped=service:GetDataStore("player",nil,all)
        assert(scoped:GetAsync("other/key")=="isolated")
        scoped:SetAsync("third/key","third")
        assert(service:GetDataStore("player","third"):GetAsync("key")=="third")
        assert(not pcall(function() scoped:SetAsync("invalid","bad") end))
        print("LOCAL_DATA_STORE_FIRST_OK")
        """};
    scene.Scripts.Add(lua);
    var logs=new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
    if(!logs.Contains("LOCAL_DATA_STORE_FIRST_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
    lua.Source="""
        local service=game:GetService("DataStoreService")
        local data=service:GetDataStore("player")
        assert(data:GetAsync("counter")==5 and data:GetAsync("key")==nil)
        assert(service:GetDataStore("player","other"):GetAsync("key")=="isolated")
        local retries=0
        local v=data:UpdateAsync("counter",function(old)
            retries=retries+1
            if retries==1 then data:SetAsync("counter",10) end
            return old+1
        end)
        assert(v==11 and retries==2)
        print("LOCAL_DATA_STORE_REOPEN_OK")
        """;
    logs.Clear();
    new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
    if(!logs.Contains("LOCAL_DATA_STORE_REOPEN_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
    var path=Path.Combine(folder,"bullerstudio-datastore-v1.json");
    if(!File.Exists(path) || Directory.GetFiles(folder,"*.tmp").Length!=0) throw new Exception("Missing durable sidecar or temporary file remained.");
    var good=File.ReadAllBytes(path);
    File.WriteAllText(path,"{corrupt");
    lua.Source="""
        local data=game:GetService("DataStoreService"):GetDataStore("player")
        assert(not pcall(function() data:SetAsync("key",3) end))
        print("LOCAL_DATA_STORE_CORRUPTION_REFUSED_OK")
        """;
    logs.Clear();
    new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
    if(!logs.Contains("LOCAL_DATA_STORE_CORRUPTION_REFUSED_OK") || File.ReadAllText(path)!="{corrupt")
        throw new Exception("Corrupt sidecar was overwritten: "+string.Join(Environment.NewLine,logs));
    File.WriteAllBytes(path,good);
    using(var held=new FileStream(path+".lock",FileMode.Open,FileAccess.ReadWrite,FileShare.None))
    {
        logs.Clear();
        lua.Source="""
            local data=game:GetService("DataStoreService"):GetDataStore("player")
            assert(not pcall(function() data:SetAsync("key",5) end))
            print("LOCAL_DATA_STORE_LOCK_REFUSED_OK")
            """;
        new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
        if(!logs.Contains("LOCAL_DATA_STORE_LOCK_REFUSED_OK") || !File.ReadAllBytes(path).SequenceEqual(good))
            throw new Exception("Contended data store was modified: "+string.Join(Environment.NewLine,logs));
    }
    Console.WriteLine("LOCAL_DATA_STORE_FIRST_OK");
    Console.WriteLine("LOCAL_DATA_STORE_REOPEN_OK");
    Console.WriteLine("LOCAL_DATA_STORE_CORRUPTION_REFUSED_OK");
    Console.WriteLine("LOCAL_DATA_STORE_LOCK_REFUSED_OK");
}
finally { Directory.Delete(folder,true); }
