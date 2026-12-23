using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local s=game:GetService("MemoryStoreService")
        local m=s:GetHashMap("items")
        local same=s:GetHashMap("items")
        local other=s:GetHashMap("other")
        assert(typeof(m)=="MemoryStoreHashMap" and m:IsA("Instance"))
        assert(m:GetAsync("missing")==nil)
        local data={n={1,2}}
        assert(m:SetAsync("a",data,10)==false)
        data.n[1]=99
        local got=same:GetAsync("a")
        assert(got.n[1]==1 and other:GetAsync("a")==nil)
        got.n[1]=88
        assert(m:GetAsync("a").n[1]==1)
        assert(m:SetAsync("a",false,10)==true and same:GetAsync("a")==false)
        assert(m:SetAsync("b","hello",10)==false)
        assert(m:SetAsync("c",3,10)==false)
        local pages=m:ListItemsAsync(2)
        assert(typeof(pages)=="MemoryStoreHashMapPages" and pages:IsA("Pages") and not pages.IsFinished)
        local found={}
        while true do
            for _,entry in ipairs(pages:GetCurrentPage()) do found[entry.key]=entry.value end
            if pages.IsFinished then break end
            pages:AdvanceToNextPageAsync()
        end
        assert(found.a==false and found.b=="hello" and found.c==3)
        assert(not pcall(function() pages:AdvanceToNextPageAsync() end))
        assert(m:UpdateAsync("c",function(v) return v+1 end,10)==4)
        assert(m:UpdateAsync("c",function(v) return nil end,10)==nil and m:GetAsync("c")==4)
        assert(m:UpdateAsync("new",function(v) assert(v==nil); return {x=2} end,10).x==2)
        assert(not pcall(function() m:UpdateAsync("c",function() error("stop") end,10) end))
        assert(m:GetAsync("c")==4)
        local retries=0
        assert(m:UpdateAsync("c",function(v)
            retries=retries+1
            if retries==1 then same:SetAsync("c",10,10) end
            return v+1
        end,10)==11 and retries==2)
        assert(not pcall(function() pages.IsFinished=false end))
        m:RemoveAsync("a")
        assert(same:GetAsync("a")==nil)
        m:SetAsync("expires",99,0.2)
        task.wait(0.5)
        assert(m:GetAsync("expires")==nil)
        assert(not pcall(function() m:SetAsync("bad",nil,10) end))
        local cyclic={}; cyclic.self=cyclic
        assert(not pcall(function() m:SetAsync("bad",cyclic,10) end))
        assert(not pcall(function() m:SetAsync("bad",3,-1) end))
        assert(not pcall(function() m:ListItemsAsync(201) end))
        m:SetAsync("cross",true,10)
        print("LOCAL_MEMORY_HASH_MAP_OK")
        """
};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output:logs.Add);
runtime.Run(lua.Id);
for (var i=0;i<20;i++) runtime.Update(0.05f);
if (!logs.SequenceEqual(["LOCAL_MEMORY_HASH_MAP_OK", $"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
var verify = new GameScript { Source = """
    local m=game:GetService("MemoryStoreService"):GetHashMap("items")
    assert(m:GetAsync("cross")==true)
    print("LOCAL_MEMORY_HASH_MAP_CROSS_SCRIPT_OK")
    """ };
logs.Clear();
scene.Scripts.Clear();
scene.Scripts.Add(verify);
runtime.Run(verify.Id);
if (!logs.SequenceEqual(["LOCAL_MEMORY_HASH_MAP_CROSS_SCRIPT_OK", $"{verify.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
verify.Source="""
    local m=game:GetService("MemoryStoreService"):GetHashMap("items")
    assert(m:GetAsync("cross")==nil)
    local pages=m:ListItemsAsync(1)
    assert(pages.IsFinished and #pages:GetCurrentPage()==0)
    print("LOCAL_MEMORY_HASH_MAP_RESET_OK")
    """;
logs.Clear();
runtime.RunAll();
if (!logs.SequenceEqual(["LOCAL_MEMORY_HASH_MAP_RESET_OK"])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_MEMORY_HASH_MAP_OK");
Console.WriteLine("LOCAL_MEMORY_HASH_MAP_CROSS_SCRIPT_OK");
Console.WriteLine("LOCAL_MEMORY_HASH_MAP_RESET_OK");
