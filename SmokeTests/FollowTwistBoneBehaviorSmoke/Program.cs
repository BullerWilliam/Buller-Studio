using BullerStudio.Models; using BullerStudio.Services; using System.IO;
var p=new GameProject(); var s=new GameScript{Source="""
local mesh=Instance.new("MeshPart",workspace); mesh.Name="Mesh"; local start=Instance.new("Bone",mesh); start.Name="Start"; local finish=Instance.new("Bone",start); finish.Name="Finish"
local b=Instance.new("FollowTwistBoneBehavior",start); b.Name="WorkingBehavior"; assert(b:IsA("FollowTwistBoneBehavior") and b:IsA("Instance"),"class"); assert(b.Axis==Enum.Axis.X and b.AxisMode==Enum.FollowTwistBoneAxisMode.Local and b.CounterRotate==false and b.Driver==nil and b.StartBone==nil and b.EndBone==nil and b.Weight==.5,"defaults")
local hits={}
for _,name in ipairs({"Axis","AxisMode","CounterRotate","Driver","StartBone","EndBone","Weight"}) do
    hits[name]=0
    b:GetPropertyChangedSignal(name):Connect(function() hits[name]=hits[name]+1 end)
end
local function checkHits(n) for name,v in pairs(hits) do assert(v==n,name.." signal count") end end
assert(Instance.new("FollowTwistBoneBehavior",workspace).Parent==nil,"invalid local parent")
assert(not pcall(function() Enum.FollowTwistBoneAxisMode.Local="bad"end))
 b.Axis=Enum.Axis.Z; b.AxisMode=Enum.FollowTwistBoneAxisMode.StartToEndBone; b.CounterRotate=true; b.Driver=finish; b.StartBone=start; b.EndBone=finish; b.Weight=.8; b.Weight=.8
assert(b.Axis==Enum.Axis.Z and b.AxisMode==Enum.FollowTwistBoneAxisMode.StartToEndBone and b.CounterRotate and b.Driver==finish and b.StartBone==start and b.EndBone==finish and math.abs(b.Weight-.8)<.00001,"typed writes"); task.wait(.01); checkHits(1)
b.Axis=Enum.Axis.Z; b.AxisMode=Enum.FollowTwistBoneAxisMode.StartToEndBone; b.CounterRotate=true; b.Driver=finish; b.StartBone=start; b.EndBone=finish; b.Weight=.8; task.wait(.01); checkHits(1)
b.Axis=Enum.Axis.Y; b.AxisMode=Enum.FollowTwistBoneAxisMode.Follower; b.CounterRotate=false; b.Driver=mesh; b.StartBone=finish; b.EndBone=start; b.Weight=.25
b.Axis=b.Axis; b.AxisMode=b.AxisMode; b.CounterRotate=b.CounterRotate; b.Driver=b.Driver; b.StartBone=b.StartBone; b.EndBone=b.EndBone; b.Weight=b.Weight
assert(b.Axis==Enum.Axis.Y and b.AxisMode==Enum.FollowTwistBoneAxisMode.Follower and not b.CounterRotate and b.Driver==mesh and b.StartBone==finish and b.EndBone==start and b.Weight==.25)
checkHits(2)
b.Axis=Enum.Axis.Z; b.AxisMode=Enum.FollowTwistBoneAxisMode.StartToEndBone; b.CounterRotate=true; b.Driver=finish; b.StartBone=start; b.EndBone=finish; b.Weight=.8
checkHits(3)
assert(not pcall(function() b.Axis="Bad" end)); assert(not pcall(function() b.AxisMode="Bad" end)); assert(not pcall(function() b.Weight=2 end)); assert(not pcall(function() b.Driver=7 end))
local c=b:Clone(); assert(c.Axis==Enum.Axis.Z and c.AxisMode==Enum.FollowTwistBoneAxisMode.StartToEndBone and c.Driver==finish and c.StartBone==start and c.EndBone==finish and math.abs(c.Weight-.8)<.00001,"clone refs")
local meshClone=mesh:Clone(); local cloneStart=meshClone:FindFirstChild("Start"); local cloneFinish=cloneStart:FindFirstChild("Finish"); local cloneB=cloneStart:FindFirstChild("WorkingBehavior")
assert(cloneB.Driver==cloneFinish and cloneB.StartBone==cloneStart and cloneB.EndBone==cloneFinish,"subtree clone remap")
finish:Destroy(); task.wait(.01); assert(b.Driver==nil and b.EndBone==nil and b.StartBone==start,"destroyed target cleanup")
assert(hits.Driver==4 and hits.EndBone==4 and hits.StartBone==3,"destroyed target signals")
local persist=Instance.new("FollowTwistBoneBehavior",start); persist.Name="PersistBehavior"; persist.Driver=start; persist.StartBone=start; persist.EndBone=mesh; persist.Weight=.7; assert(persist.Driver==start and persist.StartBone==start and persist.EndBone==mesh,"nonempty persistence")
print("FOLLOW_TWIST_BONE_OK")
"""}; p.Scripts.Add(s); GameProjectStore.EnsureProject(p); var logs=new List<string>(); var rt=new LuaXRuntime(p,output:logs.Add); rt.Run(s.Id); for(var i=0;i<5;i++)rt.Update(.05f); if(!logs.Contains("FOLLOW_TWIST_BONE_OK"))throw new Exception(string.Join(" | ",logs)); var n=GameProjectStore.Flatten(p).Single(n=>n.Type=="FollowTwistBoneBehavior" && n.Name=="PersistBehavior"); if(n.FollowTwistBoneBehavior is not { DriverId.Length: >0, StartBoneId.Length: >0, EndBoneId.Length: >0 })throw new Exception("nonempty sync"); var stale=new SceneNode{Type="FollowTwistBoneBehavior",FollowTwistBoneBehavior=new FollowTwistBoneBehaviorData{DriverId="missing",StartBoneId="missing2",EndBoneId="missing3"}}; p.Workspace.Children.Add(stale); GameProjectStore.EnsureProject(p); if(stale.FollowTwistBoneBehavior!.DriverId.Length!=0 || stale.FollowTwistBoneBehavior.StartBoneId.Length!=0 || stale.FollowTwistBoneBehavior.EndBoneId.Length!=0)throw new Exception("stale cleanup"); var path=Path.Combine(Path.GetTempPath(),"twist-"+Guid.NewGuid().ToString("N")); p.ProjectPath=path; try{await GameProjectStore.SaveAsync(p); var q=await GameProjectStore.LoadAsync(path); var saved=GameProjectStore.Flatten(q).Single(n=>n.Type=="FollowTwistBoneBehavior" && n.Name=="PersistBehavior"); if(saved.FollowTwistBoneBehavior is not { DriverId.Length: >0, StartBoneId.Length: >0, EndBoneId.Length: >0 })throw new Exception("reload refs"); var rs=new GameScript{Source="local m=workspace:FindFirstChild(\"Mesh\"); local st=m and m:FindFirstChild(\"Start\"); local b=st and st:FindFirstChild(\"PersistBehavior\"); assert(b and b.Driver==st and b.StartBone==st and b.EndBone==m and math.abs(b.Weight-.7)<.00001,\"fresh reload\"); print(\"FOLLOW_TWIST_RELOAD_OK\")"}; q.Scripts.Add(rs); var freshLogs=new List<string>(); var fresh=new LuaXRuntime(q,output:freshLogs.Add); fresh.Run(rs.Id); for(var i=0;i<5;i++)fresh.Update(.05f); if(!freshLogs.Contains("FOLLOW_TWIST_RELOAD_OK"))throw new Exception("fresh runtime: "+string.Join(" | ",freshLogs));}finally{if(Directory.Exists(path))Directory.Delete(path,true);} Console.WriteLine("FollowTwist smoke passed.");
