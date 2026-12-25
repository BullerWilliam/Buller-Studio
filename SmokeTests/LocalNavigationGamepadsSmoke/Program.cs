using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var script = new GameScript
{
    Name = "NavigationGamepads",
    Source = """
        local input=game:GetService("UserInputService")
        local function list()
            local values=input:GetNavigationGamepads()
            assert(type(values)=="table")
            return values
        end
        assert(#list()==0)
        assert(not pcall(function() input:GetNavigationGamepads(true) end))
        assert(not input:IsNavigationGamepad(Enum.UserInputType.Gamepad1))
        assert(not input:IsNavigationGamepad(Enum.UserInputType.Keyboard))
        assert(not pcall(function() input:SetNavigationGamepad(Enum.UserInputType.Gamepad2,true) end))
        assert(not pcall(function() input:SetNavigationGamepad(Enum.UserInputType.Gamepad1,"true") end))
        local connections=0
        input.GamepadConnected:Connect(function(kind)
            assert(kind=="Gamepad1")
            connections=connections+1
            local values=list()
            assert(#values==1 and values[1]=="Gamepad1")
            assert(input:IsNavigationGamepad(Enum.UserInputType.Gamepad1))
            if connections==1 then
                input:SetNavigationGamepad(Enum.UserInputType.Gamepad1,false)
                assert(not input:IsNavigationGamepad(Enum.UserInputType.Gamepad1) and #list()==0)
                input:SetNavigationGamepad(Enum.UserInputType.Gamepad1,true)
                assert(input:IsNavigationGamepad(Enum.UserInputType.Gamepad1) and #list()==1)
                print("NAV_GAMEPAD_TOGGLE_OK")
            else
                print("NAV_GAMEPAD_RECONNECTED_OK")
            end
        end)
        input.GamepadDisconnected:Connect(function(kind)
            assert(kind=="Gamepad1")
            assert(#list()==0)
            print("NAV_GAMEPAD_DISCONNECTED_OK")
        end)
        print("NAV_GAMEPAD_READY")
        """
};
scene.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(script.Id);
if (!logs.Contains("NAV_GAMEPAD_READY")) throw new Exception(string.Join(" | ", logs));
runtime.SetGamepadAvailable(true);
runtime.Update(.05f);
runtime.SetGamepadAvailable(false);
runtime.Update(.05f);
runtime.SetGamepadAvailable(true);
runtime.Update(.05f);
foreach (var expected in new[] { "NAV_GAMEPAD_TOGGLE_OK", "NAV_GAMEPAD_DISCONNECTED_OK", "NAV_GAMEPAD_RECONNECTED_OK" })
    if (logs.Count(line => line == expected) != 1) throw new Exception(string.Join(" | ", logs));
Console.WriteLine("LOCAL_NAVIGATION_GAMEPADS_OK");
