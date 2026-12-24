using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var client = new SceneNode { Type = "Script", Name = "ClientWindow", RunContext = "Client" };
var server = new SceneNode { Type = "Script", Name = "ServerWindow" };
var state = new SceneNode { Type = "ModuleScript", Name = "FocusState" };
scene.Workspace.Children.Add(client);
scene.ServerScriptService.Children.Add(server);
scene.ReplicatedStorage.Children.Add(state);
scene.Scripts.Add(new GameScript { Id = state.Id, Name = state.Name, Source = "return {}" });
scene.Scripts.Add(new GameScript { Id = client.Id, Name = client.Name, Source = """
local input=game:GetService("UserInputService")
local state=require(game.ReplicatedStorage.FocusState)
assert(typeof(input.WindowFocused)=="RBXScriptSignal" and typeof(input.WindowFocusReleased)=="RBXScriptSignal","window focus signals missing")
local stale
state.focus=input.WindowFocused:Connect(function(...)
    assert(select("#",...)==0)
    print("WINDOW_FOCUSED")
    stale:Disconnect()
end)
stale=input.WindowFocused:Connect(function() print("STALE_FOCUS") end)
state.release=input.WindowFocusReleased:Connect(function(...)
    assert(select("#",...)==0)
    assert(#input:GetKeysPressed()==0 and not input:IsKeyDown(Enum.KeyCode.A))
    assert(#input:GetMouseButtonsPressed()==0 and not input:IsMouseButtonPressed(Enum.UserInputType.MouseButton1))
    assert(not input:IsGamepadButtonDown(Enum.UserInputType.Gamepad1,Enum.KeyCode.ButtonA))
    print("WINDOW_RELEASED")
end)
assert(typeof(state.focus)=="RBXScriptConnection" and state.focus.Connected and state.release.Connected)
input.InputEnded:Connect(function(object)
    if object.UserInputType==Enum.UserInputType.Keyboard then print("KEY_UP")
    elseif object.UserInputType==Enum.UserInputType.Gamepad1 then print("PAD_UP")
    elseif object.UserInputType==Enum.UserInputType.MouseButton1 then print("MOUSE_UP") end
end)
print("CLIENT_READY")
""" });
scene.Scripts.Add(new GameScript { Id = server.Id, Name = server.Name, Source = """
local input=game:GetService("UserInputService")
input.WindowFocused:Connect(function() print("SERVER_WRONG") end)
input.WindowFocusReleased:Connect(function() print("SERVER_WRONG") end)
print("SERVER_READY")
""" });
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(client.Id);
runtime.Run(server.Id);
var host = typeof(LuaXRuntime).GetMethod("SetWindowFocused", [typeof(bool)]);
void Focus(bool focused)
{
    if (host is not null) host.Invoke(runtime,[focused]);
    else if (!focused) runtime.ReleaseAllPressedKeys();
    runtime.Update(.05f);
}
void CheckCount(string marker, int expected)
{
    if (logs.Count(s=>s==marker)!=expected) throw new Exception($"Expected {expected} {marker}: " + string.Join(" | ",logs));
}
Focus(false);
Focus(true);
Focus(true);
CheckCount("WINDOW_FOCUSED",1);
CheckCount("WINDOW_RELEASED",0);
runtime.SetGamepadAvailable(true);
runtime.FireUserInput("A",true,false);
runtime.FireUserInput("ButtonA",true,false,inputType:"Gamepad1");
runtime.FireUserInput("Unknown",true,false,inputType:"MouseButton1");
runtime.Update(.05f);
Focus(false);
Focus(false);
CheckCount("WINDOW_RELEASED",1);
CheckCount("KEY_UP",1);
CheckCount("PAD_UP",1);
CheckCount("MOUSE_UP",1);
Focus(true);
runtime.FireUserInput("A",true,false);
runtime.ReleaseAllPressedKeys();
runtime.Update(.05f);
CheckCount("WINDOW_FOCUSED",2);
CheckCount("WINDOW_RELEASED",1);
CheckCount("KEY_UP",2);
Focus(false);
Focus(false);
CheckCount("WINDOW_RELEASED",2);
Focus(true);
CheckCount("WINDOW_FOCUSED",3);
var disabler = new GameScript { Source = "workspace.ClientWindow:SetProperty('Enabled',false); local s=require(game.ReplicatedStorage.FocusState); assert(not s.focus.Connected and not s.release.Connected);print('OWNER_CLEARED')" };
scene.Scripts.Add(disabler);
runtime.Run(disabler.Id);
Focus(false);
Focus(true);
CheckCount("WINDOW_RELEASED",2);
CheckCount("WINDOW_FOCUSED",3);
CheckCount("OWNER_CLEARED",1);
if (logs.Any(s=>s.Contains("STALE_FOCUS")||s.Contains("SERVER_WRONG")||s.Contains("callback:")||s.Contains("assertion failed")||s.Contains("missing")))
    throw new Exception(string.Join(Environment.NewLine,logs));
scene.Scripts.Remove(disabler);
var enabler = new GameScript { Source = "workspace.ClientWindow:SetProperty('Enabled',true)" };
scene.Scripts.Add(enabler);
runtime.Run(enabler.Id);
scene.Scripts.Remove(enabler);
logs.Clear();
runtime.RunAll();
CheckCount("CLIENT_READY",1);
CheckCount("SERVER_READY",1);
logs.Clear();
Focus(true);
CheckCount("WINDOW_FOCUSED",0);
Focus(false);
Focus(true);
CheckCount("WINDOW_RELEASED",1);
CheckCount("WINDOW_FOCUSED",1);
if (logs.Any(s=>s.Contains("STALE_FOCUS")||s.Contains("SERVER_WRONG")||s.Contains("callback:")||s.Contains("assertion failed")))
    throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("USER_INPUT_WINDOW_FOCUS_OK");
