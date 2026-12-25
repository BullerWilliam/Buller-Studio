using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var player = new SceneNode { Type = "Player", Name = "LocalPlayer" };
var playerGui = new SceneNode { Type = "PlayerGui", Name = "PlayerGui" };
var screen = new SceneNode { Type = "ScreenGui", Name = "Screen" };
var panel = new SceneNode { Type = "Frame", Name = "Panel" };
var button = new SceneNode { Type = "TextButton", Name = "Button" };
panel.Children.Add(button); screen.Children.Add(panel); playerGui.Children.Add(screen); player.Children.Add(playerGui); scene.Players.Children.Add(player);
var script = new GameScript
{
    Name = "NavigationGuiGate",
    Source = """
        local u=game:GetService("UserInputService")
        local g=game:GetService("GuiService")
        local run=game:GetService("RunService")
        local b=game.Players.LocalPlayer.PlayerGui.Screen.Panel.Button
        local activated=0;local phase=0
        b.Activated:Connect(function() activated=activated+1;print("GUI_ACTIVATED",activated) end)
        g.SelectedObject=b
        run.Heartbeat:Connect(function()
            phase=phase+1
            if phase==2 then u:SetNavigationGamepad(Enum.UserInputType.Gamepad1,false);print("GUI_NAV_DISABLED")
            elseif phase==3 then u:SetNavigationGamepad(Enum.UserInputType.Gamepad1,true);print("GUI_NAV_ENABLED")
            elseif phase==5 then u:SetNavigationGamepad(Enum.UserInputType.Gamepad1,false);print("GUI_NAV_CANCEL") end
        end)
        print("GUI_NAV_READY")
        """
};
scene.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
var candidateType = typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalGuiSelectionCandidate")!;
var candidates = Array.CreateInstance(candidateType, 1);
candidates.SetValue(Activator.CreateInstance(candidateType, button, 10d, 10d, 20d, 20d), 0);
var host = typeof(LuaXRuntime).GetMethod("SetLocalGuiSelectionHost")!;
var bodyType = host.GetParameters()[0].ParameterType.GetGenericArguments()[0];
var body = System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.Constant(candidates), bodyType);
host.Invoke(runtime, [System.Linq.Expressions.Expression.Lambda(host.GetParameters()[0].ParameterType, body).Compile()]);
runtime.SetGamepadAvailable(true);
runtime.SetWindowFocused(true);
runtime.Run(script.Id);
runtime.Update(.05f); // establish selection host
runtime.Update(.05f); // phase 2 disables gamepad navigation
if (!logs.Contains("GUI_NAV_DISABLED")) throw new Exception(string.Join(" | ", logs));
if (runtime.HandleLocalGuiNavigation("DPadRight")) throw new Exception("Disabled DPad navigation was handled.");
if (!runtime.HandleLocalGuiNavigation("Right")) throw new Exception("Keyboard navigation was blocked.");
if (runtime.HandleLocalSelectedActivation("ButtonA", "Gamepad1", true, false, false, false, 1)) throw new Exception("Disabled activation was handled.");
runtime.Update(.05f); // phase 2 enables navigation
if (!logs.Contains("GUI_NAV_ENABLED")) throw new Exception(string.Join(" | ", logs));
if (!runtime.HandleLocalGuiNavigation("DPadRight")) throw new Exception("Enabled DPad navigation was not handled.");
if (!runtime.HandleLocalSelectedActivation("ButtonA", "Gamepad1", true, false, false, false, 2)) throw new Exception("Enabled activation press was not handled.");
if (!runtime.HandleLocalSelectedActivation("ButtonA", "Gamepad1", false, false, false, false, 2.1)) throw new Exception("Enabled activation release was not handled.");
runtime.Update(.05f);
if (!logs.Contains("GUI_ACTIVATED\t1")) throw new Exception(string.Join(" | ", logs));
if (!runtime.HandleLocalSelectedActivation("ButtonA", "Gamepad1", true, false, false, false, 3)) throw new Exception("Pressed activation was not captured.");
runtime.Update(.05f); // phase 3 disables and cancels the held press
if (!logs.Contains("GUI_NAV_CANCEL")) throw new Exception(string.Join(" | ", logs));
if (runtime.HandleLocalSelectedActivation("ButtonA", "Gamepad1", false, false, false, false, 3.1)) throw new Exception("Canceled activation released as a click.");
if (logs.Count(line => line == "GUI_ACTIVATED\t1") != 1) throw new Exception(string.Join(" | ", logs));
runtime.SetGamepadAvailable(false);
if (runtime.HandleLocalGuiNavigation("DPadRight")) throw new Exception("Disconnected gamepad navigated.");
if (runtime.HandleLocalSelectedActivation("ButtonA", "Gamepad1", true, false, false, false, 4)) throw new Exception("Disconnected gamepad activated.");
if (!runtime.HandleLocalGuiNavigation("Right")) throw new Exception("Keyboard navigation was blocked after gamepad disconnect.");
runtime.SetGamepadAvailable(true);
var reenable = new GameScript { Source = "game:GetService('UserInputService'):SetNavigationGamepad(Enum.UserInputType.Gamepad1, true)" };
scene.Scripts.Add(reenable);
runtime.Run(reenable.Id);
if (!runtime.HandleLocalGuiNavigation("DPadRight")) throw new Exception("Reconnected and re-enabled gamepad navigation was not restored.");
if (!runtime.HandleLocalSelectedActivation("ButtonA", "Gamepad1", true, false, false, false, 5)
    || !runtime.HandleLocalSelectedActivation("ButtonA", "Gamepad1", false, false, false, false, 5.1)) throw new Exception("Reconnected activation press/release was not handled.");
runtime.Update(.05f);
if (logs.Count(line => line == "GUI_ACTIVATED\t2") != 1) throw new Exception(string.Join(" | ", logs));
if (!runtime.HandleLocalSelectedActivation("ButtonA", "Gamepad1", true, false, false, false, 6)
    || !runtime.HandleLocalSelectedActivation("Return", "Keyboard", true, false, false, false, 6.01)) throw new Exception("Could not hold keyboard and gamepad activation together.");
var disableGamepad = new GameScript { Source = "game:GetService('UserInputService'):SetNavigationGamepad(Enum.UserInputType.Gamepad1, false)" };
scene.Scripts.Add(disableGamepad);
runtime.Run(disableGamepad.Id);
if (runtime.HandleLocalSelectedActivation("ButtonA", "Gamepad1", false, false, false, false, 6.1)) throw new Exception("Disabled gamepad release produced an activation.");
if (!runtime.HandleLocalSelectedActivation("Return", "Keyboard", false, false, false, false, 6.11)) throw new Exception("Gamepad disable canceled held keyboard Return.");
runtime.Update(.05f);
if (logs.Count(line => line == "GUI_ACTIVATED\t3") != 1) throw new Exception(string.Join(" | ", logs));
Console.WriteLine("LOCAL_NAVIGATION_GUI_GATE_OK");
