using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var client=new SceneNode { Type="Script", Name="Capabilities", RunContext="Client" };
scene.Workspace.Children.Add(client);
var module=new SceneNode { Type="ModuleScript", Name="CapModule" };
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript { Id=module.Id, Name=module.Name, Source="return function() return game:GetService('UserInputService'):GetSupportedGamepadKeyCodes(Enum.UserInputType.Gamepad1) end" });
var lua=new GameScript { Id=client.Id, Name=client.Name, Source="""
local u=game:GetService("UserInputService")
local pad=Enum.UserInputType.Gamepad1
assert(type(u.GamepadSupports)=="function","GamepadSupports missing")
assert(type(u.GetSupportedGamepadKeyCodes)=="function","GetSupportedGamepadKeyCodes missing")
assert(#u:GetSupportedGamepadKeyCodes(pad)==0 and not u:GamepadSupports(pad,Enum.KeyCode.ButtonA))
assert(not pcall(function() u:GamepadSupports(Enum.UserInputType.Keyboard,Enum.KeyCode.ButtonA) end))
assert(not pcall(function() u:GamepadSupports(pad,"invented") end))
assert(not pcall(function() u:GetSupportedGamepadKeyCodes(pad,1) end))
local function snapshot()
    local keys={}
    for _,k in ipairs(u:GetSupportedGamepadKeyCodes(pad)) do assert(not keys[k]);keys[k]=true end
    return keys
end
local connected=0
u.GamepadConnected:Connect(function(actual)
    assert(actual==pad and u:GetGamepadConnected(pad))
    connected=connected+1
    if connected==1 then assert(u:GamepadSupports(pad,Enum.KeyCode.ButtonA) and not u:GamepadSupports(pad,Enum.KeyCode.ButtonB)) end
    print("CAP_CONNECTED")
end)
u.GamepadDisconnected:Connect(function(actual)
    assert(actual==pad and #u:GetSupportedGamepadKeyCodes(pad)==0 and not u:GamepadSupports(pad,Enum.KeyCode.ButtonA))
    print("CAP_DISCONNECTED")
end)
print("CAP_READY")
task.wait(.1)
local k=snapshot()
assert(#require(game.ReplicatedStorage.CapModule)()==4)
assert(#u:GetSupportedGamepadKeyCodes(pad)==4 and k.ButtonA and k.DPadLeft and k.ButtonL2 and k.Thumbstick2)
assert(not k.ButtonB and not k.Thumbstick1 and not k.ButtonR2)
assert(u:GamepadSupports(pad,Enum.KeyCode.ButtonL2) and u:GamepadSupports(pad,Enum.KeyCode.Thumbstick2))
assert(not u:GamepadSupports(pad,Enum.KeyCode.A) and #u:GetSupportedGamepadKeyCodes(Enum.UserInputType.Gamepad2)==0)
assert(not u:GamepadSupports(Enum.UserInputType.Gamepad2,Enum.KeyCode.ButtonA))
local mutable=u:GetSupportedGamepadKeyCodes(pad)
mutable[1]="Fake"
assert(snapshot().ButtonA and not snapshot().Fake)
assert(not u:IsGamepadButtonDown(pad,Enum.KeyCode.ButtonA))
print("CAP_PARTIAL_OK")
task.wait(.1)
local k=snapshot()
assert(#u:GetSupportedGamepadKeyCodes(pad)==2 and k.ButtonB and k.Thumbstick1 and not k.ButtonA and not k.Thumbstick2)
assert(connected==1)
print("CAP_REPLACEMENT_OK")
task.wait(.1)
assert(#u:GetSupportedGamepadKeyCodes(pad)==2 and not u:GamepadSupports(pad,Enum.KeyCode.ButtonA))
print("CAP_FOCUS_RETAINED_OK")
task.wait(.1)
assert(#u:GetSupportedGamepadKeyCodes(pad)==0 and not u:GamepadSupports(pad,Enum.KeyCode.ButtonB))
print("CAP_DISCONNECTED_OK")
task.wait(.1)
assert(u:GetGamepadConnected(pad) and #u:GetSupportedGamepadKeyCodes(pad)==0 and not u:GamepadSupports(pad,Enum.KeyCode.ButtonA))
print("CAP_UNKNOWN_OK")
""" };
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.SetWindowFocused(true);
runtime.Run(lua.Id);
var full=LocalGamepadCapabilities.Decode(0xffff,255,255,-1,-1,-1,-1);
if(full.Count!=18 || full.Distinct().Count()!=18||full.Contains("Unknown"))throw new Exception("Unexpected full mask mapping");
if(LocalGamepadCapabilities.Decode(0x0400,0,0,0,0,0,0).Count!=0)throw new Exception("Reserved digital bit was mapped");
var partial=LocalGamepadCapabilities.Decode(0x1004,128,0,0,0,0,-1);
if(!partial.ToHashSet().SetEquals(["ButtonA","DPadLeft","ButtonL2","Thumbstick2"]))throw new Exception("Actual capability word decode failed");
void Tick(string marker)
{
    for(int i=0;i<8&&!logs.Contains(marker);i++)runtime.Update(.025f);
    if(!logs.Contains(marker))throw new Exception(string.Join(" | ",logs));
}
Tick("CAP_READY");
runtime.SetLocalGamepadCapabilities(true,partial);
Tick("CAP_PARTIAL_OK");
runtime.SetLocalGamepadCapabilities(true,LocalGamepadCapabilities.Decode(0x2000,0,0,1,0,0,0));
Tick("CAP_REPLACEMENT_OK");
runtime.SetWindowFocused(false);
Tick("CAP_FOCUS_RETAINED_OK");
runtime.SetLocalGamepadCapabilities(false,full);
Tick("CAP_DISCONNECTED_OK");
runtime.SetGamepadAvailable(true);
Tick("CAP_UNKNOWN_OK");
if(logs.Count(v=>v=="CAP_CONNECTED")!=2||logs.Count(v=>v=="CAP_DISCONNECTED")!=1)throw new Exception(string.Join(" | ",logs));
var server=new GameScript { Source="""
local u=game:GetService("UserInputService")
assert(not pcall(function() u:GetSupportedGamepadKeyCodes(Enum.UserInputType.Gamepad1) end))
assert(not pcall(function() u:GamepadSupports(Enum.UserInputType.Gamepad1,Enum.KeyCode.ButtonA) end))
assert(not pcall(function() require(game.ReplicatedStorage.CapModule)() end))
print("CAP_SERVER_REJECTED")
""" };
scene.Scripts.Add(server);runtime.Run(server.Id);
Tick("CAP_SERVER_REJECTED");
runtime.SetLocalGamepadCapabilities(true,full);
lua.Source="""
local u=game:GetService("UserInputService")
assert(#u:GetSupportedGamepadKeyCodes(Enum.UserInputType.Gamepad1)==18)
print("CAP_RUNALL_RETAINS_DEVICE_OK")
""";
runtime.RunAll();
Tick("CAP_RUNALL_RETAINS_DEVICE_OK");
Console.WriteLine("LOCAL_GAMEPAD_CAPABILITIES_OK");
