using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript
{
    Source="""
        assert(typeof(game)=="DataModel" and game.ClassName=="DataModel")
        assert(game:IsA("DataModel") and game:IsA("ServiceProvider") and game:IsA("Instance") and game:IsA("Object") and not game:IsA("Workspace"))
        assert(not pcall(function() game.ClassName="Folder" end))
        local roots=game:GetChildren()
        assert(#roots>10)
        local known={}
        for _,child in ipairs(roots) do
            assert(known[child]==nil, "duplicate root alias")
            known[child]=true
            assert(game:FindFirstChild(child.Name)==child, child.Name)
            assert(game:FindFirstChildOfClass(child.ClassName)==child, child.ClassName)
            assert(game:IsAncestorOf(child))
        end
        assert(known[workspace] and known[game.StarterGui] and known[game.Stats] and known[game.MemoryStoreService])
        assert(game.Gui==game.StarterGui and game:FindFirstChild("Gui")==nil)
        assert(game:FindFirstChild("workspace")==nil and game:FindFirstChildOfClass("Part")==nil)
        assert(game:FindFirstChildWhichIsA("WorldRoot")==workspace)
        local shadow=Instance.new("Folder",workspace)
        shadow.Name="Stats"
        assert(game:FindFirstChild("Stats",true)==game.Stats, "root search precedence")
        shadow:Destroy()
        assert(game:FindFirstChildWhichIsA("BasePart")==nil)
        assert(game:FindFirstChildWhichIsA("BasePart",true):IsA("BasePart"))
        roots[1]=nil
        assert(#game:GetChildren()>10)
        game.FakeRoot={Name="FakeRoot",ClassName="Folder"}
        assert(game:FindFirstChild("FakeRoot")==nil and not game:IsAncestorOf(game.FakeRoot))
        game.FakeRoot=nil
        local detached=Instance.new("Folder")
        detached.Name="DetachedRootProbe"
        local child=Instance.new("StringValue",detached)
        child.Name="NestedProbe"
        assert(not game:IsAncestorOf(detached) and not game:IsAncestorOf(child))
        assert(game:FindFirstChild("NestedProbe",true)==nil)
        detached:SetProperty("Parent",game.ReplicatedStorage)
        assert(game:IsAncestorOf(detached) and game:IsAncestorOf(child))
        assert(game:FindFirstChild("NestedProbe")==nil and game:FindFirstChild("NestedProbe",true)==child)
        assert(game:FindFirstChildWhichIsA("StringValue",true)==child)
        local all=game:GetDescendants()
        local found=0
        for _,candidate in ipairs(all) do if candidate==child then found=found+1 end end
        assert(found==1)
        child.Name="PendingName"
        assert(game:FindFirstChild("PendingName",true)==child and game:FindFirstChild("NestedProbe",true)==nil)
        detached:SetProperty("Parent",nil)
        assert(game:FindFirstChild("PendingName",true)==nil and not game:IsAncestorOf(child))
        for _,candidate in ipairs(game:GetDescendants()) do assert(candidate~=child) end
        detached:SetProperty("Parent",workspace)
        detached:Destroy()
        assert(not game:IsAncestorOf(child) and game:FindFirstChild("PendingName",true)==nil)
        assert(game:FindFirstChild("Missing",1)==nil and game:FindFirstChildWhichIsA("Part",1)==nil)
        print("DATA_MODEL_HIERARCHY_OK")
        """
};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.SequenceEqual(["DATA_MODEL_HIERARCHY_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("DATA_MODEL_HIERARCHY_OK");
