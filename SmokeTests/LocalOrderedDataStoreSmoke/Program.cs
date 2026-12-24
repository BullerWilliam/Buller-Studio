using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var folder=Path.Combine(Path.GetTempPath(),"buller-ordered-store-smoke-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
    var scene=new GameProject{ProjectPath=folder};
    var lua=new GameScript {Source="""
        local service=game:GetService("DataStoreService")
        local scores=service:GetOrderedDataStore("Scores")
        assert(typeof(scores)=="OrderedDataStore" and scores:IsA("GlobalDataStore") and not scores:IsA("DataStore"))
        assert(scores==service:GetOrderedDataStore("Scores","global"))
        local other=service:GetOrderedDataStore("Scores","other")
        local normal=service:GetDataStore("Scores")
        normal:SetAsync("Alex","standard")
        assert(scores:GetAsync("Alex")==nil)
        scores:SetAsync("Alex",55)
        scores:SetAsync("Charley",32)
        scores:SetAsync("Sydney",68)
        scores:SetAsync("Bob",55)
        scores:SetAsync("Negative",-10)
        other:SetAsync("Alex",999)
        local value,info=scores:GetAsync("Alex")
        assert(value==55 and info==nil and normal:GetAsync("Alex")=="standard" and other:GetAsync("Alex")==999)
        local pages=scores:GetSortedAsync(false,2)
        assert(typeof(pages)=="DataStorePages" and pages:IsA("Pages") and not pages.IsFinished)
        local first=pages:GetCurrentPage()
        assert(#first==2 and first[1].key=="Sydney" and first[1].value==68 and first[2].key=="Alex")
        first[1].value=100
        assert(pages:GetCurrentPage()[1].value==68)
        scores:SetAsync("NewTop",100)
        pages:AdvanceToNextPageAsync()
        local second=pages:GetCurrentPage()
        assert(second[1].key=="Bob" and second[2].key=="Charley" and not pages.IsFinished)
        pages:AdvanceToNextPageAsync()
        assert(pages.IsFinished and #pages:GetCurrentPage()==1 and pages:GetCurrentPage()[1].key=="Negative")
        assert(not pcall(function() pages:AdvanceToNextPageAsync() end))
        local filtered=scores:GetSortedAsync(true,10,32,55):GetCurrentPage()
        assert(#filtered==3 and filtered[1].key=="Charley" and filtered[2].key=="Alex" and filtered[3].key=="Bob")
        local empty=scores:GetSortedAsync(true,10,200,300)
        assert(empty.IsFinished and #empty:GetCurrentPage()==0)
        assert(scores:IncrementAsync("Alex",5)==60)
        assert(scores:IncrementAsync("Counter")==1)
        local result,updatedInfo=scores:UpdateAsync("Alex",function(old,oldInfo) assert(oldInfo==nil); return old+10 end)
        assert(result==70 and updatedInfo==nil)
        assert(scores:UpdateAsync("Alex",function() return nil end)==nil and scores:GetAsync("Alex")==70)
        local removed,removedInfo=scores:RemoveAsync("Charley")
        assert(removed==32 and removedInfo==nil and scores:GetAsync("Charley")==nil)
        assert(not pcall(function() scores:SetAsync("bad","not number") end))
        assert(not pcall(function() scores:SetAsync("bad",1.25) end))
        assert(not pcall(function() scores:SetAsync("bad",3,{42}) end))
        assert(not pcall(function() scores:GetSortedAsync(true,101) end))
        assert(not pcall(function() scores:GetSortedAsync(true,10,99,1) end))
        assert(not pcall(function() scores:GetSortedAsync(true,10,1.5,9) end))
        assert(not pcall(function() scores:UpdateAsync("Alex",function(old) return old,{42} end) end))
        assert(scores:GetAsync("Alex")==70)
        local limits=service:GetOrderedDataStore("Limits")
        limits:SetAsync("max",9007199254740991)
        assert(not pcall(function() limits:IncrementAsync("max",1) end))
        assert(limits:GetAsync("max")==9007199254740991)
        print("LOCAL_ORDERED_STORE_OK")
        """};
    scene.Scripts.Add(lua);
    var logs=new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
    if(!logs.Contains("LOCAL_ORDERED_STORE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
    lua.Source="""
        local service=game:GetService("DataStoreService")
        local scores=service:GetOrderedDataStore("Scores")
        assert(scores:GetAsync("Alex")==70 and scores:GetAsync("Charley")==nil and scores:GetAsync("Counter")==1)
        assert(service:GetDataStore("Scores"):GetAsync("Alex")=="standard")
        local top=scores:GetSortedAsync(false,1)
        assert(top:GetCurrentPage()[1].key=="NewTop")
        local attempts=0
        assert(scores:UpdateAsync("Counter",function(old)
            attempts=attempts+1
            if attempts==1 then scores:SetAsync("Counter",10) end
            return old+1
        end)==11 and attempts==2)
        print("LOCAL_ORDERED_STORE_REOPEN_OK")
        """;
    logs.Clear();
    new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
    if(!logs.Contains("LOCAL_ORDERED_STORE_REOPEN_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
    using var stored=System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(Path.Combine(folder,"bullerstudio-datastore-v1.json")));
    var orderedCount=0;
    foreach(var item in stored.RootElement.EnumerateObject())
    {
        var key=System.Text.Json.JsonSerializer.Deserialize<string[]>(item.Name);
        if(key is not {Length:4} || key[0]!="ordered") continue;
        orderedCount++;
        if(item.Value.GetArrayLength()!=1 || key[3]=="Charley")
            throw new Exception("Ordered store retained version history or a removed key.");
    }
    if(orderedCount!=8) throw new Exception("Unexpected persisted ordered key count: "+orderedCount);
    Console.WriteLine("LOCAL_ORDERED_STORE_OK");
    Console.WriteLine("LOCAL_ORDERED_STORE_REOPEN_OK");
}
finally { Directory.Delete(folder,true); }
