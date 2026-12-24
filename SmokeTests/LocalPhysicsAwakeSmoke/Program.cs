using BullerStudio.Models;
using BullerStudio.Services;
using System.Globalization;
var scene=new GameProject();
scene.Workspace.Gravity=0;scene.Workspace.FallenPartsDestroyHeight=-100;
SceneNode Part(string name,float x,bool anchored,float y=5)
{
    var part=new SceneNode{Type="Part",Name=name,Position=[x,y,0],Anchored=anchored,CanCollide=false};
    scene.Workspace.Children.Add(part);
    return part;
}
var still=Part("Still",0,false);
var moving=Part("Moving",10,false);moving.Velocity=[5,0,0];
var anchored=Part("Anchored",20,true);
var locked=Part("LockedToAnchor",30,false);
var dynamicA=Part("DynamicA",40,false);var dynamicB=Part("DynamicB",42,false);
var fallen=Part("Fallen",50,false,-110);
anchored.Children.Add(new SceneNode{Type="WeldConstraint",Part0=anchored.Id,Part1=locked.Id});
dynamicA.Children.Add(new SceneNode{Type="WeldConstraint",Part0=dynamicA.Id,Part1=dynamicB.Id});
scene.Workspace.Children.Add(new SceneNode{Type="Folder",Name="GetNumAwakeParts"});
var server=new GameScript {Source="""
    assert(type(workspace.GetNumAwakeParts)=="function","GetNumAwakeParts missing")
    assert(workspace:FindFirstChild("GetNumAwakeParts").ClassName=="Folder")
    assert(workspace:GetNumAwakeParts()==workspace.GetNumAwakeParts())
    assert(not pcall(function() workspace:GetNumAwakeParts(1) end))
    assert(not pcall(function() workspace.GetNumAwakeParts({Id=workspace.Id}) end))
    print("PHYSICS_AWAKE:"..workspace:GetNumAwakeParts())
    """};
scene.Scripts.Add(server);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(server.Id);
if(!logs.Contains("PHYSICS_AWAKE:0"))throw new Exception(string.Join(Environment.NewLine,logs));
var physics=new PhysicsSimulationService(scene,node=>{
    runtime.SynchronizeExternalProperty(node,"Position");
    runtime.SynchronizeExternalProperty(node,"Velocity");
},destroyFallenPart:runtime.DestroyFromPhysics);
void Check(int count)
{
    logs.Clear();
    runtime.Run(server.Id);
    if(!logs.Contains("PHYSICS_AWAKE:"+count.ToString(CultureInfo.InvariantCulture)))
        throw new Exception($"Expected {count} completed active parts: "+string.Join(" | ",logs));
}
void Step(double wall=.05)
{
    runtime.UpdateBeforePhysics(.05f);
    physics.Step(.05f);
    runtime.ObserveLocalPhysicsFrame(physics,wall);
    runtime.UpdateAfterPhysicsWithContacts(.05f);
}
Step();
Check(4);
if(physics.LastCompletedActivePartCount!=4 || moving.Position[0]<=10 || still.Position[0]!=0 ||
    GameProjectStore.Flatten(scene.Workspace.Children).Any(node=>node.Id==fallen.Id))
    throw new Exception("Completed part integration or fallen cleanup failed.");
var other=new PhysicsSimulationService(new GameProject(),_=>{});
other.Step(.05f);
runtime.ObserveLocalPhysicsFrame(other,.05);
Check(4);
physics.Step(float.NaN);
runtime.ObserveLocalPhysicsFrame(physics,.05);
Check(4);
anchored.Anchored=false;
runtime.SynchronizeExternalProperty(anchored,"Anchored");
Step();
Check(6);
dynamicA.Anchored=true;
runtime.SynchronizeExternalProperty(dynamicA,"Anchored");
Step();
Check(4);
if(!runtime.SetParent(locked,scene.ReplicatedStorage))throw new Exception("Host storage transfer failed.");
Step(double.NaN);
Check(3);
runtime.SetSimulationPaused(true);
Check(0);
runtime.SetSimulationPaused(false);
runtime.ObserveLocalPhysicsFrame(physics,.05);
Check(0);
Step();
Check(3);
runtime.RunAll();
Check(0);
var clientNode=new SceneNode{Type="Script",Name="AwakeClient",RunContext="Client"};
scene.Workspace.Children.Add(clientNode);
var client=new GameScript{Id=clientNode.Id,Name=clientNode.Name,Source="""
    assert(game:GetService("RunService"):IsClient())
    local connection
    connection=game:GetService("RunService").Heartbeat:Connect(function()
        print("CLIENT_AWAKE:"..workspace:GetNumAwakeParts())
        connection:Disconnect()
    end)
    """};
scene.Scripts.Add(client);
runtime.Run(client.Id);
Step();
if(!logs.Contains("CLIENT_AWAKE:3"))throw new Exception("Client Heartbeat did not get completed count: "+string.Join(" | ",logs));
Console.WriteLine("LOCAL_PHYSICS_AWAKE_OK");
