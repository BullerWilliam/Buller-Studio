using BullerStudio.Models;
using BullerStudio.Services;
using System.IO;
var project = new GameProject();
var script = new GameScript { Source = """
local folder=Instance.new("Folder",workspace)
local from=Instance.new("AnimationNodeDefinition",folder); from.Name="Idle"
local to=Instance.new("AnimationNodeDefinition",folder); to.Name="Run"
local t=Instance.new("StateMachineTransitionDefinition",folder)
assert(t.Parent==folder and t:IsA("StateMachineTransitionDefinition") and t:IsA("Instance"),"parent/class")
assert(t.From==nil and t.To==nil and t.Priority==0 and t.TransitionId=="","defaults")
local fs,ts,ps,is=0,0,0,0
t:GetPropertyChangedSignal("From"):Connect(function() fs=fs+1 end)
t:GetPropertyChangedSignal("To"):Connect(function() ts=ts+1 end)
t:GetPropertyChangedSignal("Priority"):Connect(function() ps=ps+1 end)
t:GetPropertyChangedSignal("TransitionId"):Connect(function() is=is+1 end)
t.From=from; t.To=to; t.Priority=7; t.TransitionId="idle_to_run"
assert(t:GetProperty("From")==from and t:GetProperty("To")==to and t:GetProperty("Priority")==7 and t:GetProperty("TransitionId")=="idle_to_run","typed reads")
assert(fs==1 and ts==1 and ps==1 and is==1,"signals")
task.wait(.01)
assert(t.From==from and t.To==to and t.Priority==7 and t.TransitionId=="idle_to_run","reads after wait")
assert(fs==1 and ts==1 and ps==1 and is==1,"signals changed after wait")
local other=Instance.new("AnimationNodeDefinition",folder); other.Name="Intermediate"
t.From=other; t.From=other; t.To=from; t.To=from
assert(t.From==other and t.To==from and fs==2 and ts==2,"post-frame references/equal write")
t.From=from; t.To=to
assert(fs==3 and ts==3,"restored references")
t.Priority=9; t.Priority=9; t.TransitionId="idle_to_run_v2"; t.TransitionId="idle_to_run_v2"
assert(t.Priority==9 and t.TransitionId=="idle_to_run_v2","second write")
task.wait(.01)
assert(ps==2 and is==2,"second write signals")
assert(not pcall(function() t.Priority=1.5 end),"fractional priority accepted")
assert(not pcall(function() t.From=7 end),"non-instance reference accepted")
assert(not pcall(function() t.TransitionId=4 end),"non-string transition id accepted")
local c=t:Clone(); assert(c.From==from and c.To==to and c.Priority==9 and c.TransitionId=="idle_to_run_v2","clone")
local folderClone=folder:Clone(); local clonedT=folderClone:FindFirstChild("StateMachineTransitionDefinition")
assert(clonedT and clonedT.From==folderClone:FindFirstChild("Idle") and clonedT.To==folderClone:FindFirstChild("Run"),"clone reference remap")
from:Destroy(); assert(t.From==nil,"destroyed From reference remained live")
t.To=nil; assert(t.To==nil,"nil reference write")
task.wait(.01); assert(t.From==nil and t.To==nil and t.Priority==9 and t.TransitionId=="idle_to_run_v2" and fs==4 and ts==4,"destroyed reference signals or reads")
local pf=Instance.new("Folder",workspace); pf.Name="PersistStateMachine"
local pf0=Instance.new("AnimationNodeDefinition",pf); pf0.Name="PersistFrom"
local pt0=Instance.new("AnimationNodeDefinition",pf); pt0.Name="PersistTo"
local pt=Instance.new("StateMachineTransitionDefinition",pf); pt.Name="PersistTransition"; pt.From=pf0; pt.To=pt0; pt.Priority=11; pt.TransitionId="persisted"
assert(pt.From==pf0 and pt.To==pt0 and pt.Priority==11 and pt.TransitionId=="persisted","nonempty persistence setup")
print("STATE_MACHINE_TRANSITION_AUTHORING_OK")
""" };
project.Scripts.Add(script); GameProjectStore.EnsureProject(project);
var logs=new List<string>(); var runtime=new LuaXRuntime(project,output:logs.Add); runtime.Run(script.Id); for(var i=0;i<5;i++) runtime.Update(.05f);
if(!logs.Contains("STATE_MACHINE_TRANSITION_AUTHORING_OK"))throw new Exception(string.Join(" | ",logs));
var authored=GameProjectStore.Flatten(project).Single(n=>n.Type=="StateMachineTransitionDefinition" && n.Name=="StateMachineTransitionDefinition");
if(authored.StateMachineFromId is not null || authored.StateMachineToId is not null || authored.StateMachinePriority!=9 || authored.StateMachineTransitionId!="idle_to_run_v2")throw new Exception("model sync failed");
var persisted=GameProjectStore.Flatten(project).Single(n=>n.Type=="StateMachineTransitionDefinition" && n.Name=="PersistTransition");
if(persisted.StateMachineFromId is null || persisted.StateMachineToId is null)throw new Exception("nonempty references not authored");
var stale=new SceneNode { Type="StateMachineTransitionDefinition", StateMachineFromId="missing-from", StateMachineToId="missing-to" }; project.Workspace.Children.Add(stale); GameProjectStore.EnsureProject(project); if(stale.StateMachineFromId is not null || stale.StateMachineToId is not null)throw new Exception("stale IDs not normalized");
var path=Path.Combine(Path.GetTempPath(),"buller-state-transition-"+Guid.NewGuid().ToString("N")); project.ProjectPath=path;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(path); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Type=="StateMachineTransitionDefinition" && n.Name=="PersistTransition"); if(saved.StateMachineFromId is null || saved.StateMachineToId is null || saved.StateMachinePriority!=11 || saved.StateMachineTransitionId!="persisted") throw new Exception("disk persistence failed"); var reloadScript=new GameScript { Source="local pf=workspace:FindFirstChild(\"PersistStateMachine\"); local pt=pf and pf:FindFirstChild(\"PersistTransition\"); assert(pt and pt.From==pf:FindFirstChild(\"PersistFrom\") and pt.To==pf:FindFirstChild(\"PersistTo\") and pt.Priority==11 and pt.TransitionId==\"persisted\",\"fresh runtime reference reload\"); print(\"STATE_MACHINE_TRANSITION_RELOAD_OK\")" }; loaded.Scripts.Add(reloadScript); var freshLogs=new List<string>(); var freshRuntime=new LuaXRuntime(loaded,output:freshLogs.Add); freshRuntime.Run(reloadScript.Id); for(var i=0;i<5;i++) freshRuntime.Update(.05f); if(!freshLogs.Contains("STATE_MACHINE_TRANSITION_RELOAD_OK")) throw new Exception("fresh runtime reload failed: "+string.Join(" | ",freshLogs)); }
finally { if(Directory.Exists(path))Directory.Delete(path,true); }
Console.WriteLine("StateMachineTransition authoring smoke passed.");
