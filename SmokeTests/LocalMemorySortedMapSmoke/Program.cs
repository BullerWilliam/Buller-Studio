using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local service=game:GetService("MemoryStoreService")
    local map=service:GetSortedMap("items")
    local other=service:GetSortedMap("other")
    local same=service:GetSortedMap("items")
    assert(typeof(map)=="MemoryStoreSortedMap" and map:IsA("Instance"))
    assert(map:GetSizeAsync()==0)
    local data={n={1,2}}
    assert(not map:SetAsync("b",data,10,5))
    data.n[1]=100
    assert(not map:SetAsync("a",false,10,5))
    assert(not map:SetAsync("zero","zero",10,0))
    assert(not map:SetAsync("string","string",10,"alpha"))
    assert(not map:SetAsync("none","none",10))
    assert(not map:SetAsync("nilKey","no sort key",10))
    assert(map:GetSizeAsync()==6 and other:GetSizeAsync()==0)
    local raw,sortKey=same:GetAsync("b")
    assert(raw.n[1]==1 and sortKey==5)
    raw.n[1]=10
    assert(map:GetAsync("b").n[1]==1)
    local all=map:GetRangeAsync(Enum.SortDirection.Ascending,200)
    assert(#all==6 and all[1].key=="zero" and all[2].key=="a" and all[3].key=="b" and all[4].key=="string" and all[5].key=="nilKey" and all[6].key=="none")
    local reversed=map:GetRangeAsync(Enum.SortDirection.Descending,2)
    assert(#reversed==2 and reversed[1].key=="none" and reversed[2].key=="nilKey")
    local bounded=map:GetRangeAsync(Enum.SortDirection.Ascending,10,{key="a",sortKey=5},{sortKey="alpha"})
    assert(#bounded==1 and bounded[1].key=="b")
    bounded[1].value.n[1]=100
    assert(map:GetAsync("b").n[1]==1)
    local down=map:GetRangeAsync(Enum.SortDirection.Descending,10,nil,{key="b",sortKey=5})
    assert(#down==2 and down[1].key=="a" and down[2].key=="zero")
    local numericRange=map:GetRangeAsync(Enum.SortDirection.Ascending,10,{sortKey=0},{sortKey="alpha"})
    assert(#numericRange==2 and numericRange[1].key=="a" and numericRange[2].key=="b")
    local nextPage=map:GetRangeAsync(Enum.SortDirection.Ascending,5,{key="nilKey"})
    assert(#nextPage==1 and nextPage[1].key=="none")
    local new,key=map:UpdateAsync("b",function(old,score) old.n[1]=2; return old,score+1 end,10)
    assert(new.n[1]==2 and key==6)
    assert(map:UpdateAsync("b",function() return nil end,10)==nil and map:GetAsync("b").n[1]==2)
    local added,addedScore=map:UpdateAsync("fresh",function(old,score) assert(old==nil and score==nil); return 5,4 end,10)
    assert(added==5 and addedScore==4)
    local retries=0
    local v,k=map:UpdateAsync("fresh",function(old,score)
        retries=retries+1
        if retries==1 then same:SetAsync("fresh",9,10,7) end
        return old+1,score+1
    end,10)
    assert(v==10 and k==8 and retries==2)
    local cleared,clearedKey=map:UpdateAsync("fresh",function(old) return old end,10)
    assert(cleared==10 and clearedKey==nil)
    local current,currentKey=map:GetAsync("fresh")
    assert(current==10 and currentKey==nil)
    assert(map:SetAsync("a",true,10))
    local value,oldSort=map:GetAsync("a")
    assert(value==true and oldSort==nil)
    map:RemoveAsync("a")
    assert(map:GetAsync("a")==nil)
    map:SetAsync("expires",99,.2,100)
    task.wait(.5)
    assert(map:GetAsync("expires")==nil)
    assert(map:GetSizeAsync()==6)
    assert(not pcall(function() map:SetAsync("bad",1,10,{}) end))
    assert(not pcall(function() map:SetAsync("bad",1,-1) end))
    assert(not pcall(function() map:GetRangeAsync(Enum.SortDirection.Ascending,201) end))
    assert(not pcall(function() map:GetRangeAsync(Enum.SortDirection.Ascending,10,{}) end))
    assert(not pcall(function() map:GetRangeAsync(Enum.SortDirection.Ascending,10,{invalid=true}) end))
    map:SetAsync("cross",true,10,"cross")
    print("LOCAL_SORTED_MAP_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
for(var i=0;i<20;i++) runtime.Update(.05f);
if(!logs.SequenceEqual(["LOCAL_SORTED_MAP_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
var verify=new GameScript{Source="""
    local map=game:GetService("MemoryStoreService"):GetSortedMap("items")
    local value,key=map:GetAsync("cross")
    assert(value==true and key=="cross")
    print("LOCAL_SORTED_MAP_CROSS_SCRIPT_OK")
    """};
logs.Clear();
scene.Scripts.Clear();
scene.Scripts.Add(verify);
runtime.Run(verify.Id);
if(!logs.SequenceEqual(["LOCAL_SORTED_MAP_CROSS_SCRIPT_OK",$"{verify.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
verify.Source="""
    local map=game:GetService("MemoryStoreService"):GetSortedMap("items")
    assert(map:GetSizeAsync()==0 and #map:GetRangeAsync(Enum.SortDirection.Ascending,10)==0)
    print("LOCAL_SORTED_MAP_RESET_OK")
    """;
logs.Clear();
runtime.RunAll();
if(!logs.SequenceEqual(["LOCAL_SORTED_MAP_RESET_OK"])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_SORTED_MAP_OK");
Console.WriteLine("LOCAL_SORTED_MAP_CROSS_SCRIPT_OK");
Console.WriteLine("LOCAL_SORTED_MAP_RESET_OK");
