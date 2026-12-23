using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript
{
    Source="""
        local u=game:GetService("UserInputService")
        assert(u:GetLastInputType()==Enum.UserInputType.None, "initial input")
        assert(#u:GetConnectedGamepads()==0 and not u:GetGamepadConnected(Enum.UserInputType.Gamepad1), "initial gamepad")
        assert(#u:GetMouseButtonsPressed()==0 and not u:IsMouseButtonPressed(Enum.UserInputType.MouseButton1), "initial mouse")
        assert(not pcall(function() u:IsMouseButtonPressed(Enum.UserInputType.Keyboard) end), "invalid mouse type")
        assert(not pcall(function() u:GetGamepadConnected(Enum.UserInputType.Keyboard) end), "invalid gamepad type")
        assert(not pcall(function() u:GetLastInputType(1) end), "invalid query arity")
        u.LastInputTypeChanged:Connect(function(kind,extra)
            assert(extra==nil and u:GetLastInputType()==kind, "last input payload")
            print("TYPE",kind)
        end)
        u.GamepadConnected:Connect(function(kind,extra)
            assert(kind==Enum.UserInputType.Gamepad1 and extra==nil, "connected payload")
            assert(u.GamepadEnabled and u:GetGamepadConnected(kind) and #u:GetConnectedGamepads()==1 and u:GetConnectedGamepads()[1]==kind, "connected state")
            assert(not u:GetGamepadConnected(Enum.UserInputType.Gamepad2), "second device")
            print("CONNECTED")
        end)
        u.GamepadDisconnected:Connect(function(kind,extra)
            assert(kind==Enum.UserInputType.Gamepad1 and extra==nil, "disconnected payload")
            assert(not u.GamepadEnabled and not u:GetGamepadConnected(kind) and #u:GetConnectedGamepads()==0, "disconnected state")
            assert(not u:IsGamepadButtonDown(kind,Enum.KeyCode.ButtonA), "disconnected button")
            print("DISCONNECTED")
        end)
        u.InputBegan:Connect(function(input)
            local kind=input.UserInputType
            if kind==Enum.UserInputType.Keyboard then
                assert(u:IsKeyDown(input.KeyCode) and #u:GetKeysPressed()==1, "key state")
            elseif kind==Enum.UserInputType.MouseButton1 then
                assert(u:IsMouseButtonPressed(kind) and #u:GetMouseButtonsPressed()==1, "first mouse")
                local first=u:GetMouseButtonsPressed()[1]
                assert(first.UserInputType==kind and first.UserInputState=="Begin" and first.Position.X==4, "mouse snapshot")
                first.UserInputType="tampered"
                assert(u:GetMouseButtonsPressed()[1].UserInputType==kind, "snapshot copied")
            elseif kind==Enum.UserInputType.MouseButton2 then
                assert(u:IsMouseButtonPressed(kind) and #u:GetMouseButtonsPressed()==2, "second mouse")
            elseif kind==Enum.UserInputType.Gamepad1 then
                assert(u:IsGamepadButtonDown(kind,input.KeyCode), "gamepad button")
                assert(not u:IsKeyDown(input.KeyCode) and #u:GetKeysPressed()==1, "input separation")
                print("GAMEPAD_BUTTON")
            end
        end)
        u.InputEnded:Connect(function(input)
            local kind=input.UserInputType
            if kind==Enum.UserInputType.Keyboard then
                assert(not u:IsKeyDown(input.KeyCode), "released keyboard")
                print("KEY_UP")
            elseif kind==Enum.UserInputType.Gamepad1 then
                assert(not u:IsGamepadButtonDown(kind,input.KeyCode), "released gamepad")
                print("PAD_UP")
            elseif kind==Enum.UserInputType.MouseButton1 or kind==Enum.UserInputType.MouseButton2 then
                assert(not u:IsMouseButtonPressed(kind), "released mouse")
                print("MOUSE_UP",kind)
            end
        end)
        print("INPUT_DEVICE_READY")
        """
};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
void Tick()=>runtime.Update(.05f);
runtime.FireUserInput("A",true,false); Tick();
runtime.FireUserInput("Unknown",true,true,inputType:"MouseButton1",mouseX:4,mouseY:5); Tick();
runtime.FireUserInput("Unknown",true,true,inputType:"MouseButton1",mouseX:4,mouseY:5); Tick();
runtime.FireUserInput("Unknown",true,false,inputType:"MouseButton2",mouseX:6,mouseY:8); Tick();
runtime.FireMouseMovement(20,30); Tick();
runtime.SetGamepadAvailable(true); Tick();
runtime.SetGamepadAvailable(true); Tick();
runtime.FireUserInput("ButtonA",true,false,inputType:"Gamepad1"); Tick();
runtime.SetGamepadAvailable(false); Tick();
runtime.FireUserInput("ButtonA",false,false,inputType:"Gamepad1"); Tick();
runtime.SetGamepadAvailable(false); Tick();
runtime.ReleaseAllPressedKeys(); Tick();
runtime.ReleaseAllPressedKeys(); Tick();
foreach(var expected in new[]{"INPUT_DEVICE_READY","TYPE\tKeyboard","TYPE\tMouseButton1","TYPE\tMouseButton2","TYPE\tMouseMovement","TYPE\tGamepad1","CONNECTED","GAMEPAD_BUTTON","DISCONNECTED","PAD_UP","KEY_UP","MOUSE_UP\tMouseButton1","MOUSE_UP\tMouseButton2"})
    if(logs.Count(line=>line==expected)!=1) throw new Exception(string.Join(Environment.NewLine,logs));
if(logs.Any(line=>line.Contains("callback:") || line.Contains("assertion failed") || line.Contains("Script:"))) throw new Exception(string.Join(Environment.NewLine,logs));
logs.Clear();
runtime.RunAll();
if (!logs.SequenceEqual(["INPUT_DEVICE_READY"])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("INPUT_DEVICE_STATE_OK");
Console.WriteLine("INPUT_DEVICE_RESET_OK");
