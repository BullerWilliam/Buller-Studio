using BullerStudio.Models;
using BullerStudio.Services;
using System.Globalization;
var scene=new GameProject();
scene.Workspace.Gravity=0;
var moving=new SceneNode {Type="Part",Name="Mover",Position=[0,5,0],Velocity=[5,0,0],Anchored=false,CanCollide=false};
scene.Workspace.Children.Add(moving);
scene.Workspace.Children.Add(new SceneNode {Type="Folder",Name="GetRealPhysicsFPS"});
var server=new GameScript {Source="""
    assert(type(workspace.GetRealPhysicsFPS)=="function","GetRealPhysicsFPS missing")
    assert(workspace:FindFirstChild("GetRealPhysicsFPS").ClassName=="Folder","child name")
    assert(workspace:GetRealPhysicsFPS()==workspace.GetRealPhysicsFPS(),"dot receiver")
    assert(not pcall(function() workspace:GetRealPhysicsFPS(1) end),"arity")
    assert(not pcall(function() workspace.GetRealPhysicsFPS({Id=workspace.Id}) end),"forged receiver")
    pcall(function() workspace:SetProperty("GetRealPhysicsFPS",1) end)
    assert(type(workspace.GetRealPhysicsFPS)=="function","method shadow")
    print("PHYSICS_FPS:"..string.format("%.6f",workspace:GetRealPhysicsFPS()))
    """};
scene.Scripts.Add(server);
var clientNode=new SceneNode {Type="Script",Name="FrameClient",RunContext="Client"};
scene.Workspace.Children.Add(clientNode);
var client=new GameScript {Id=clientNode.Id,Name=clientNode.Name,Source="""
    assert(game:GetService("RunService"):IsClient())
    local connection
    connection=game:GetService("RunService").Heartbeat:Connect(function()
        print("CLIENT_PHYSICS_FPS:"..string.format("%.6f",workspace:GetRealPhysicsFPS()))
        connection:Disconnect()
    end)
    """};
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(server.Id);
if(!logs.Contains("PHYSICS_FPS:0.000000")) throw new Exception(string.Join(Environment.NewLine,logs));
var physics=new PhysicsSimulationService(scene,node=>{
    runtime.SynchronizeExternalProperty(node,"Position");
    runtime.SynchronizeExternalProperty(node,"Velocity");
});
void Check(double expected)
{
    logs.Clear();
    runtime.Run(server.Id);
    var actual=logs.FirstOrDefault(x=>x.StartsWith("PHYSICS_FPS:"));
    if(actual is null || Math.Abs(double.Parse(actual["PHYSICS_FPS:".Length..],CultureInfo.InvariantCulture)-expected)>.00001)
        throw new Exception($"Expected physics frames {expected}: "+string.Join(" | ",logs));
}
void Step(float simulated,double wall)
{
    runtime.UpdateBeforePhysics(simulated);
    physics.Step(simulated);
    runtime.ObserveLocalPhysicsFrame(physics,wall);
    runtime.UpdateAfterPhysicsWithContacts(simulated);
}
Step(.05f,.05);
if(physics.CompletedFrameCount!=1 || Math.Abs(moving.Position[0]-.25f)>.001f)
    throw new Exception($"Physics frame and real movement diverged: {physics.CompletedFrameCount}, {moving.Position[0]}, {moving.Velocity[0]}");
Check(20);
Step(.10f,.10);
Check(2/.15);
runtime.ObserveLocalPhysicsFrame(physics,1);
Check(2/.15);
physics.Step(float.NaN);
if(physics.CompletedFrameCount!=2) throw new Exception("Invalid physics step incremented frame counter.");
runtime.ObserveLocalPhysicsFrame(physics,.5);
Check(2/.15);
Step(.25f,1);
Check(3/1.15);
var other=new PhysicsSimulationService(new GameProject(),_=>{});
other.Step(.05f);
runtime.ObserveLocalPhysicsFrame(other,.01);
Check(3/1.15);
physics.Step(.05f);
physics.Step(.05f);
runtime.ObserveLocalPhysicsFrame(physics,.05);
Check(20);
runtime.SetSimulationPaused(true);
Check(0);
runtime.SetSimulationPaused(false);
runtime.ObserveLocalPhysicsFrame(physics,.05);
Check(0);
Step(.025f,.025);
Check(40);
for(var i=0;i<16;i++) Step(.05f,.05);
Check(20);
Step(.05f,double.NaN);
Check(0);
Step(.02f,.02);
Check(50);
scene.Scripts.Add(client);
runtime.RunAll();
Check(0);
Step(.02f,.02);
if(!logs.Contains("CLIENT_PHYSICS_FPS:50.000000"))
    throw new Exception("Client Heartbeat did not observe completed frame: "+string.Join(" | ",logs));
Console.WriteLine("LOCAL_PHYSICS_FPS_OK");
