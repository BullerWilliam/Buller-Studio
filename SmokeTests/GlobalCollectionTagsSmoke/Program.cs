using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
scene.Workspace.Children.Add(new SceneNode {Type="Part",Name="SeedPart",Tags=["Seed"]});
var lua=new GameScript
{
    Source="""
        local c=game:GetService("CollectionService")
        assert(typeof(c.TagAdded)=="RBXScriptSignal" and typeof(c.TagRemoved)=="RBXScriptSignal")
        local events={}
        local after=Instance.new("Part",workspace)
        c.TagAdded:Connect(function(tag,extra)
            assert(type(tag)=="string" and extra==nil)
            if tag=="ResetOnly" then error("STALE_RESET_TAG_CALLBACK") end
            table.insert(events,"+"..tag)
            if tag=="Chain" then after:AddTag("ChildTag") end
        end)
        c.TagRemoved:Connect(function(tag,extra)
            assert(type(tag)=="string" and extra==nil)
            table.insert(events,"-"..tag)
        end)
        local disconnected=c.TagAdded:Connect(function() error("STALE_TAG_CALLBACK") end)
        local a=Instance.new("Part",workspace)
        a:AddTag("Enemy")
        disconnected:Disconnect()
        local b=Instance.new("Part",workspace)
        b:AddTag("Enemy")
        b:AddTag("Enemy")
        assert(#c:GetTagged("Enemy")==2)
        a:RemoveTag("Enemy")
        assert(#c:GetTagged("Enemy")==1)
        b:RemoveTag("Enemy")
        b:RemoveTag("Enemy")
        assert(#c:GetTagged("Enemy")==0)
        local m=Instance.new("Model")
        local x=Instance.new("Part",m)
        local y=Instance.new("Part",m)
        x:AddTag("Group")
        y:AddTag("Group")
        y:AddTag("Solo")
        assert(#c:GetTagged("Group")==0)
        m:SetProperty("Parent",workspace)
        assert(#c:GetTagged("Group")==2 and #c:GetTagged("Solo")==1)
        m:SetProperty("Parent",game.ReplicatedStorage)
        assert(#c:GetTagged("Group")==2)
        m:SetProperty("Parent",nil)
        assert(#c:GetTagged("Group")==0)
        m:SetProperty("Parent",workspace)
        m:Destroy()
        assert(#c:GetTagged("Group")==0 and #c:GetTagged("Solo")==0)
        workspace.SeedPart:RemoveTag("Seed")
        a:AddTag("Chain")
        assert(#events==0, "events must be deferred")
        task.wait(0.1)
        assert(table.concat(events,",")=="+Enemy,-Enemy,+Group,+Solo,-Group,-Solo,+Group,+Solo,-Group,-Solo,-Seed,+Chain,+ChildTag",table.concat(events,","))
        assert(#c:GetAllTags()==2 and #c:GetTagged("ChildTag")==1)
        a:Destroy()
        after:Destroy()
        task.wait(0.1)
        assert(events[#events-1]=="-Chain" and events[#events]=="-ChildTag")
        assert(#c:GetAllTags()==0)
        print("GLOBAL_COLLECTION_TAGS_OK")
        """
};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
for(var i=0;i<20;i++) runtime.Update(.05f);
if (!logs.SequenceEqual(["GLOBAL_COLLECTION_TAGS_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
    local c=game:GetService("CollectionService")
    c.TagAdded:Connect(function(tag)
        assert(tag=="ResetOnly")
        print("GLOBAL_COLLECTION_TAGS_RESET_OK")
    end)
    local p=Instance.new("Part",workspace)
    p:AddTag("ResetOnly")
    """;
logs.Clear();
runtime.RunAll();
for(var i=0;i<5;i++) runtime.Update(.05f);
if (!logs.SequenceEqual(["GLOBAL_COLLECTION_TAGS_RESET_OK"])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("GLOBAL_COLLECTION_TAGS_OK");
Console.WriteLine("GLOBAL_COLLECTION_TAGS_RESET_OK");
