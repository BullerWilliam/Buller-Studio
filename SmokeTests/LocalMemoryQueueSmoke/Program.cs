using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local s=game:GetService("MemoryStoreService")
        assert(s==game:FindService("MemoryStoreService") and s==game.MemoryStoreService)
        assert(typeof(s)=="MemoryStoreService" and s:IsA("Instance"))
        local q=s:GetQueue("items",0.5)
        local same=s:GetQueue("items")
        local other=s:GetQueue("other")
        assert(typeof(q)=="MemoryStoreQueue" and q:IsA("MemoryStoreQueue"))
        assert(q:GetSizeAsync()==0 and other:GetSizeAsync()==0)
        local input={label="first",nested={1,2}}
        q:AddAsync(input,10,1)
        input.nested[1]=99
        q:AddAsync("second",10,1)
        q:AddAsync("priority",10,4)
        q:AddAsync("expires",0.25,-1)
        assert(same:GetSizeAsync()==4 and other:GetSizeAsync()==0)
        local empty,id=q:ReadAsync(5,true,0)
        assert(#empty==0 and id==nil and q:GetSizeAsync(true)==4)
        local found,receipt=q:ReadAsync(3,true,0)
        assert(#found==3 and found[1]=="priority" and found[2].label=="first" and found[2].nested[1]==1 and found[3]=="second")
        assert(type(receipt)=="string" and same:GetSizeAsync()==4 and same:GetSizeAsync(true)==1)
        found[2].nested[1]=88
        other:RemoveAsync(receipt)
        assert(q:GetSizeAsync()==4)
        local cyclic={}; cyclic.self=cyclic
        assert(not pcall(function() q:AddAsync(cyclic,10) end))
        assert(not pcall(function() q:AddAsync(function() end,10) end))
        assert(not pcall(function() q:AddAsync("bad",-1) end))
        assert(not pcall(function() q:ReadAsync(101,false,0) end))
        assert(not pcall(function() q:ReadAsync(2,true,1) end))
        task.wait(0.75)
        assert(q:GetSizeAsync()==3 and q:GetSizeAsync(true)==3)
        q:RemoveAsync(receipt)
        assert(q:GetSizeAsync()==3)
        local again,newReceipt=q:ReadAsync(3,true,0)
        assert(newReceipt~=receipt and again[2].nested[1]==1)
        q:RemoveAsync(receipt)
        assert(q:GetSizeAsync()==3)
        same:RemoveAsync(newReceipt)
        assert(q:GetSizeAsync()==0)
        q:RemoveAsync(newReceipt)
        assert(q:GetSizeAsync()==0)
        q:AddAsync(false,10)
        local partial,partialReceipt=q:ReadAsync(2,false,0)
        assert(#partial==1 and partial[1]==false and type(partialReceipt)=="string")
        q:RemoveAsync(partialReceipt)
        q:AddAsync("cross-script",10)
        print("LOCAL_MEMORY_QUEUE_OK")
        """
};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output:logs.Add);
runtime.Run(lua.Id);
for (var i=0;i<20;i++) runtime.Update(0.05f);
if (!logs.SequenceEqual(["LOCAL_MEMORY_QUEUE_OK", $"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
var verify = new GameScript
{
    Source = """
        local q=game:GetService("MemoryStoreService"):GetQueue("items")
        local found,id=q:ReadAsync(1)
        assert(found[1]=="cross-script" and type(id)=="string")
        q:RemoveAsync(id)
        q:AddAsync("reset-me",10)
        print("LOCAL_MEMORY_QUEUE_CROSS_SCRIPT_OK")
        """
};
logs.Clear();
scene.Scripts.Clear();
scene.Scripts.Add(verify);
runtime.Run(verify.Id);
if (!logs.SequenceEqual(["LOCAL_MEMORY_QUEUE_CROSS_SCRIPT_OK", $"{verify.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
verify.Source="""
    local q=game:GetService("MemoryStoreService"):GetQueue("items")
    assert(q:GetSizeAsync()==0)
    print("LOCAL_MEMORY_QUEUE_RESET_OK")
    """;
logs.Clear();
runtime.RunAll();
if (!logs.SequenceEqual(["LOCAL_MEMORY_QUEUE_RESET_OK"])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_MEMORY_QUEUE_OK");
Console.WriteLine("LOCAL_MEMORY_QUEUE_CROSS_SCRIPT_OK");
Console.WriteLine("LOCAL_MEMORY_QUEUE_RESET_OK");
