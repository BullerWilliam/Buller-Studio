using BullerStudio.Models;
using BullerStudio.Services;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
var scene=new GameProject();
scene.Workspace.Gravity=0;
var mover=new SceneNode{Type="Part",Name="Mover",Position=[0,5,0],Velocity=[3,0,0],Anchored=false,CanCollide=false};
scene.Workspace.Children.Add(mover);
var observer=new GameScript{Source="""
local stats=game:GetService("Stats")
assert(type(stats.PhysicsStepTime)=="number","PhysicsStepTime missing")
assert(stats.PhysicsStepTime>=0 and stats.PhysicsStepTime<math.huge)
assert(math.abs(stats.PhysicsStepTimeMs-stats.PhysicsStepTime*1000)<1e-8)
assert(not pcall(function() stats.PhysicsStepTime=500 end))
print("COST:"..string.format("%.12f",stats.PhysicsStepTime))
"""};
scene.Scripts.Add(observer);
var clientNode=new SceneNode{Type="Script",Name="CostClient",RunContext="Client"};
scene.Workspace.Children.Add(clientNode);
var client=new GameScript{Id=clientNode.Id,Name=clientNode.Name,Source="""
local c
c=game:GetService("RunService").Heartbeat:Connect(function()
    print("CLIENT_COST:"..string.format("%.12f",game:GetService("Stats").PhysicsStepTime))
    c:Disconnect()
end)
"""};
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
var delay=0;
var physics=new PhysicsSimulationService(scene,n=>{
    if(n==mover&&delay>0)Thread.Sleep(delay);
    runtime.SynchronizeExternalProperty(n,"Position");
    runtime.SynchronizeExternalProperty(n,"Velocity");
});
var timingProperty=typeof(PhysicsSimulationService).GetProperty("LastCompletedStepCostSeconds");
double Actual()=>timingProperty is not null?(double)timingProperty.GetValue(physics)!:throw new Exception("Completed physics cost is unavailable.");
void Check(double expected)
{
    logs.Clear();
    runtime.Run(observer.Id);
    var result=logs.FirstOrDefault(x=>x.StartsWith("COST:"));
    if(result is null||Math.Abs(double.Parse(result["COST:".Length..],CultureInfo.InvariantCulture)-expected)>1e-10)
        throw new Exception($"Expected {expected}: "+string.Join(" | ",logs));
}
void Step(float simulation,double wall)
{
    runtime.UpdateBeforePhysics(simulation);
    var started=Stopwatch.GetTimestamp();
    physics.Step(simulation);
    var upper=Stopwatch.GetElapsedTime(started).TotalSeconds;
    if(Actual()<=0||Actual()>upper)throw new Exception("Physics cost is outside the actual outer stopwatch interval.");
    runtime.ObserveLocalPhysicsFrame(physics,wall);
    runtime.UpdateAfterPhysicsWithContacts(simulation);
}
Check(0);
delay=25;
Step(.01f,.5);
var measured=Actual();
if(measured<.02||Math.Abs(mover.Position[0]-.03f)>.001f)
    throw new Exception("Measured work did not include actual delayed movement callback, or simulated movement changed.");
Check(measured);
runtime.ObserveLocalPhysicsFrame(physics,2);
Check(measured);
physics.Step(float.NaN);
runtime.ObserveLocalPhysicsFrame(physics,.2);
Check(measured);
var foreign=new PhysicsSimulationService(new GameProject(),_=>{});
foreign.Step(.01f);
runtime.ObserveLocalPhysicsFrame(foreign,5);
Check(measured);
delay=0;
Step(.05f,double.NaN);
Check(Actual());
runtime.SetSimulationPaused(true);
Check(0);
runtime.SetSimulationPaused(false);
runtime.ObserveLocalPhysicsFrame(physics,.05);
Check(0);
Step(.025f,.025);
Check(Actual());
scene.Scripts.Add(client);
runtime.RunAll();
Check(0);
Step(.02f,.02);
var clientLine=logs.FirstOrDefault(s=>s.StartsWith("CLIENT_COST:"));
if(clientLine is null||Math.Abs(double.Parse(clientLine["CLIENT_COST:".Length..],CultureInfo.InvariantCulture)-Actual())>1e-10)
    throw new Exception("Client Heartbeat did not get completed local cost.");
Check(Actual());
Console.WriteLine("LOCAL_PHYSICS_COST_OK");
