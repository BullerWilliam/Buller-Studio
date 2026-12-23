using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript
{
    Source="""
        local stats=game:GetService("Stats")
        assert(stats==game:FindService("Stats") and stats==game.Stats, "lookup")
        assert(typeof(stats)=="Stats" and stats:IsA("Stats") and stats:IsA("Instance"), "identity")
        assert(stats.MemoryTrackingEnabled==false, "memory category tracking")
        assert(stats:GetTotalMemoryUsageMb()>0 and stats:GetTotalMemoryUsageMb()<math.huge, "working set")
        assert(not pcall(function() stats.InstanceCount=-1 end), "read only")
        assert(not pcall(function() stats.PrimitivesCount=0 end), "primitive read only")
        assert(not pcall(function() stats:GetTotalMemoryUsageMb("bad") end), "invalid arity")
        local count=stats.InstanceCount
        local parts=stats.PrimitivesCount
        local moving=stats.MovingPrimitivesCount
        assert(count>0 and parts>=0 and moving>=0 and moving<=parts, "initial counters")
        local p=Instance.new("Part")
        assert(stats.InstanceCount==count+1 and stats.PrimitivesCount==parts, "detached")
        p:SetProperty("Parent",workspace)
        assert(stats.InstanceCount==count+1 and stats.PrimitivesCount==parts+1, "attached")
        p:SetProperty("Anchored",false)
        p:SetProperty("Velocity",Vector3.new(10,0,0))
        assert(stats.MovingPrimitivesCount==moving+1, "moving")
        p:SetProperty("Anchored",true)
        assert(stats.MovingPrimitivesCount==moving, "anchored")
        p:SetProperty("Anchored",false)
        p:SetProperty("Velocity",Vector3.zero)
        assert(stats.MovingPrimitivesCount==moving, "stopped")
        p:SetProperty("AssemblyAngularVelocity",Vector3.new(0,4,0))
        assert(stats.MovingPrimitivesCount==moving+1, "rotating")
        p:SetProperty("Parent",game.ReplicatedStorage)
        assert(stats.InstanceCount==count+1 and stats.PrimitivesCount==parts and stats.MovingPrimitivesCount==moving, "storage")
        p:Destroy()
        assert(stats.InstanceCount==count and stats.PrimitivesCount==parts, "destroyed")
        local model=Instance.new("Model",workspace)
        local child=Instance.new("Part",model)
        assert(stats.InstanceCount==count+2 and stats.PrimitivesCount==parts+1, "subtree")
        model:Destroy()
        assert(stats.InstanceCount==count and stats.PrimitivesCount==parts, "destroy subtree")
        assert(stats.DataReceiveKbps==nil and stats.RenderGPUFrameTime==nil, "unsupported telemetry")
        assert(Instance.new("Stats")==nil, "non-creatable")
        local direct=Instance.new("Part")
        direct.Parent=workspace
        task.wait(0.1)
        assert(stats.InstanceCount==count+1 and stats.PrimitivesCount==parts+1, "raw parent synchronized")
        direct:Destroy()
        assert(stats.InstanceCount==count and stats.PrimitivesCount==parts, "raw parent cleanup")
        print("LOCAL_STATS_OK")
        """
};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
for (var i=0;i<10;i++) runtime.Update(0.05f);
if (!logs.SequenceEqual(["LOCAL_STATS_OK", $"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_STATS_OK");
