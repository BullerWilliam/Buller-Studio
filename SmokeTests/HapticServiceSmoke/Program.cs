using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var node=new SceneNode {Type="Script",Name="HapticClient",RunContext="Client"};
scene.Workspace.Children.Add(node);
var lua=new GameScript {Id=node.Id,Name=node.Name,Source="""
    local h=game:GetService("HapticService")
    assert(h==game.HapticService and h==game:FindService("HapticService"))
    assert(not h:IsVibrationSupported(Enum.UserInputType.Gamepad1))
    print("HAPTIC_NO_DEVICE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.SequenceEqual(["HAPTIC_NO_DEVICE_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("HAPTIC_NO_DEVICE_OK");

var packets=new List<(uint Index,ushort Left,ushort Right)>();
var accept=true;
var haptics=new LocalGamepadHaptics((index,left,right)=>
{
    packets.Add((index,left,right));
    return accept;
});
haptics.SelectDevice(2,true,true);
logs.Clear();
runtime=new LuaXRuntime(scene, output: logs.Add, hapticOutput:haptics);
void Run(string source,string sentinel)
{
    logs.Clear();
    lua.Source=source;
    runtime.Run(lua.Id);
    if (!logs.SequenceEqual([sentinel,$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
}
Run("""
    local h=game:GetService("HapticService")
    local g=Enum.UserInputType.Gamepad1
    local large=Enum.VibrationMotor.Large
    local small=Enum.VibrationMotor.Small
    assert(h:IsVibrationSupported(g) and h:IsMotorSupported(g,large) and h:IsMotorSupported(g,small))
    assert(h:IsA("HapticService") and h:IsA("Instance"))
    assert(not h:IsVibrationSupported(Enum.UserInputType.Gamepad2) and not h:IsMotorSupported(g,Enum.VibrationMotor.LeftTrigger))
    assert(h:GetMotor(g,large)==nil and h:GetMotor(g,small)==nil)
    h:SetMotor(g,large,.5,999)
    assert(h:GetMotor(g,large)==.5 and h:GetMotor(g,small)==nil)
    h:SetMotor(g,small,.25)
    assert(h:GetMotor(g,small)==.25)
    h:SetMotor(g,large,2)
    assert(h:GetMotor(g,large)==1)
    h:SetMotor(g,Enum.VibrationMotor.LeftTrigger,1)
    assert(h:GetMotor(g,Enum.VibrationMotor.LeftTrigger)==nil)
    assert(not pcall(function() h:SetMotor(g,large,0/0) end))
    assert(not pcall(function() h:IsMotorSupported(g,"fake") end))
    print("HAPTIC_MOTORS_OK")
    ""","HAPTIC_MOTORS_OK");
if (!packets.SequenceEqual([(2u,(ushort)32768,(ushort)0),(2u,(ushort)32768,(ushort)16384),(2u,ushort.MaxValue,(ushort)16384)]))
    throw new Exception("Incorrect rumble packets: "+string.Join(";",packets));
accept=false;
Run("""
    local h=game.HapticService
    h:SetMotor(Enum.UserInputType.Gamepad1,Enum.VibrationMotor.Small,0)
    assert(h:GetMotor(Enum.UserInputType.Gamepad1,Enum.VibrationMotor.Small)==.25)
    print("HAPTIC_FAILED_WRITE_OK")
    ""","HAPTIC_FAILED_WRITE_OK");
accept=true;
runtime.SetSimulationPaused(true);
if (packets[^1]!=(2u,(ushort)0,(ushort)0) || haptics.GetMotor("Large") is not null) throw new Exception("Pause did not clear motor output");
runtime.SetSimulationPaused(false);
haptics.SelectDevice(1,true,false);
Run("""
    local h=game.HapticService
    local g=Enum.UserInputType.Gamepad1
    assert(h:IsMotorSupported(g,Enum.VibrationMotor.Large) and not h:IsMotorSupported(g,Enum.VibrationMotor.Small))
    assert(h:GetMotor(g,Enum.VibrationMotor.Large)==nil)
    h:SetMotor(g,Enum.VibrationMotor.Large,.75)
    h:SetMotor(g,Enum.VibrationMotor.Small,1)
    print("HAPTIC_HOTSWAP_OK")
    ""","HAPTIC_HOTSWAP_OK");
if (packets[^1]!=(1u,(ushort)49151,(ushort)0)) throw new Exception("Wrong selected device or unsupported motor changed output");
haptics.SelectDevice(null,false,false);
if (packets[^1]!=(1u,(ushort)0,(ushort)0) || haptics.SupportsMotor("Large")) throw new Exception("Disconnect did not clear output");
haptics.SelectDevice(0,true,false);
if (!haptics.TrySetMotor("Large",.3)) throw new Exception("Could not stage reset state");
lua.Source="""
    local h=game.HapticService
    assert(h:GetMotor(Enum.UserInputType.Gamepad1,Enum.VibrationMotor.Large)==nil)
    print("HAPTIC_RUNTIME_RESET_OK")
    """;
logs.Clear();
runtime.RunAll();
if (!logs.SequenceEqual(["HAPTIC_RUNTIME_RESET_OK"]) || packets[^1]!=(0u,(ushort)0,(ushort)0))
    throw new Exception("Runtime reset did not stop output: "+string.Join(";",logs));
var serverScene=new GameProject();
var serverNode=new SceneNode {Type="Script",Name="HapticServer",RunContext="Server"};
serverScene.Workspace.Children.Add(serverNode);
var serverScript=new GameScript {Id=serverNode.Id,Name=serverNode.Name,Source="""
    local h=game.HapticService
    assert(not pcall(function() h:IsVibrationSupported(Enum.UserInputType.Gamepad1) end))
    assert(not pcall(function() h:SetMotor(Enum.UserInputType.Gamepad1,Enum.VibrationMotor.Large,1) end))
    print("HAPTIC_SERVER_GUARD_OK")
    """};
serverScene.Scripts.Add(serverScript);
logs.Clear();
new LuaXRuntime(serverScene, output:logs.Add, hapticOutput:haptics).Run(serverScript.Id);
if (!logs.SequenceEqual(["HAPTIC_SERVER_GUARD_OK",$"{serverScript.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("HAPTIC_MOTORS_OK");
Console.WriteLine("HAPTIC_FAILED_WRITE_OK");
Console.WriteLine("HAPTIC_HOTSWAP_OK");
Console.WriteLine("HAPTIC_RUNTIME_RESET_OK");
Console.WriteLine("HAPTIC_SERVER_GUARD_OK");
