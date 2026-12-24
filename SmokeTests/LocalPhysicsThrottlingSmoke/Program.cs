using BullerStudio.Models;
using BullerStudio.Services;
using System.Globalization;
var scene=new GameProject();
scene.Workspace.Gravity=0;
var mover=new SceneNode{Type="Part",Name="Mover",Position=[0,5,0],Velocity=[4,0,0],Anchored=false,CanCollide=false};
scene.Workspace.Children.Add(mover);
scene.Workspace.Children.Add(new SceneNode{Type="Folder",Name="GetPhysicsThrottling"});
var observer=new GameScript{Source="""
assert(type(workspace.GetPhysicsThrottling)=="function","GetPhysicsThrottling missing")
assert(workspace:FindFirstChild("GetPhysicsThrottling").ClassName=="Folder")
assert(workspace:GetPhysicsThrottling()==workspace.GetPhysicsThrottling())
assert(not pcall(function() workspace:GetPhysicsThrottling(1) end))
assert(not pcall(function() workspace.GetPhysicsThrottling({Id=workspace.Id}) end))
local value=workspace:GetPhysicsThrottling()
assert(value==math.floor(value) and value>=0 and value<=100)
print("THROTTLING:"..tostring(value))
"""};
scene.Scripts.Add(observer);
var clientNode=new SceneNode{Type="Script",Name="FrameClient",RunContext="Client"};
scene.Workspace.Children.Add(clientNode);
var client=new GameScript{Id=clientNode.Id,Name=clientNode.Name,Source="""
local c
c=game:GetService("RunService").Heartbeat:Connect(function()
    print("CLIENT_THROTTLING:"..tostring(workspace:GetPhysicsThrottling()))
    c:Disconnect()
end)
"""};
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
var physics=new PhysicsSimulationService(scene,n=>{
    runtime.SynchronizeExternalProperty(n,"Position");
    runtime.SynchronizeExternalProperty(n,"Velocity");
});
void Check(int expected)
{
    logs.Clear();
    runtime.Run(observer.Id);
    var result=logs.FirstOrDefault(x=>x.StartsWith("THROTTLING:"));
    if(result is null||int.Parse(result["THROTTLING:".Length..],CultureInfo.InvariantCulture)!=expected)
        throw new Exception($"Expected {expected}: "+string.Join(" | ",logs));
}
void Step(float simulation,double wall)
{
    runtime.UpdateBeforePhysics(Math.Clamp(simulation,0,.25f));
    physics.Step(simulation);
    runtime.ObserveLocalPhysicsFrame(physics,wall);
    runtime.UpdateAfterPhysicsWithContacts(Math.Clamp(simulation,0,.25f));
}
Check(0);
Step(.05f,.05);
Check(100);
if(Math.Abs(mover.Position[0]-.2f)>.001f)throw new Exception("Normal solver movement differs.");
Step(.25f,.5);
Check(50);
if(Math.Abs(mover.Position[0]-1.2f)>.001f)throw new Exception("Stalled solver movement differs.");
runtime.ObserveLocalPhysicsFrame(physics,99);
Check(50);
physics.Step(float.NaN);
runtime.ObserveLocalPhysicsFrame(physics,1);
Check(50);
Step(.5f,.5);
Check(50);
if(Math.Abs(mover.Position[0]-2.2f)>.001f)throw new Exception("Internal solver cap not observed.");
var other=new PhysicsSimulationService(new GameProject(),_=>{});
other.Step(.01f);
runtime.ObserveLocalPhysicsFrame(other,.1);
Check(50);
Step(.1f,.3);
Check(33);
Step(.001f,.0005);
Check(100);
Step(.02f,double.NaN);
Check(0);
Step(.02f,.02);
Check(100);
runtime.SetSimulationPaused(true);
Check(0);
runtime.SetSimulationPaused(false);
runtime.ObserveLocalPhysicsFrame(physics,.02);
Check(0);
Step(.02f,.04);
Check(50);
scene.Scripts.Add(client);
runtime.RunAll();
Check(0);
Step(.25f,1);
if(!logs.Contains("CLIENT_THROTTLING:25"))throw new Exception("Client Heartbeat missing completed sample: "+string.Join(" | ",logs));
Check(25);
Console.WriteLine("LOCAL_PHYSICS_THROTTLING_OK");
