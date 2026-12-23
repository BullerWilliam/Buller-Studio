using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var button=new SceneNode { Type="TextButton",Name="Button" };
var box=new SceneNode { Type="TextBox",Name="Box" };
var detector=new SceneNode { Type="UIDragDetector",Name="Drag" };
button.Children.Add(detector);
scene.Gui.Children.Single().Children.AddRange([button,box]);
var script=new GameScript { Source="""
    local screen=game.Gui.ScreenGui
    local button,box=screen.Button,screen.Box
    local function connected(signal,callback)
        assert(typeof(signal)=="RBXScriptSignal","signal type")
        local c=signal:Connect(callback)
        assert(typeof(c)=="RBXScriptConnection" and c.Connected,"connection type")
        return c
    end
    local second
    local first
    first=connected(button.Activated,function()
        first:Disconnect()
        second:Disconnect()
        assert(not first.Connected and not second.Connected)
        print("CLICK_OK")
    end)
    second=connected(button.MouseButton1Click,function() print("STALE_CLICK") end)
    local down=connected(button.MouseButton1Down,function() print("DOWN_OK") end)
    local up=connected(button.MouseButton1Up,function() print("UP_OK") end)
    local enter=connected(button.MouseEnter,function() print("ENTER_OK") end)
    local leave=connected(button.MouseLeave,function() print("LEAVE_OK") end)
    local focus=connected(box.Focused,function() print("FOCUS_OK") end)
    local lost=connected(box.FocusLost,function(enterPressed)
        assert(enterPressed==true)
        print("LOST_OK")
    end)
    local change=connected(box.TextChanged,function(text)
        assert(text=="hello")
        print("CHANGE_OK")
    end)
    local drag=connected(button.Drag.DragStart,function(position)
        assert(typeof(position)=="Vector2" and position.X==11 and position.Y==22)
        print("DRAG_OK")
    end)
    print("READY")
    task.wait(.1)
    assert(not first.Connected and not second.Connected)
    down:Disconnect(); down:Disconnect()
    assert(not down.Connected and up.Connected)
    box:Destroy()
    assert(not focus.Connected and not lost.Connected and not change.Connected)
    button:Destroy()
    assert(not up.Connected and not enter.Connected and not leave.Connected and not drag.Connected)
    print("DESTROY_OK")
    """};
scene.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(script.Id);
if (!logs.SequenceEqual(["READY"])) throw new Exception(string.Join(" | ",logs));
runtime.InvokeGuiActivated(button.Id);
runtime.InvokeGuiActivated(button.Id);
runtime.InvokeGuiMouseButton(button.Id,"MouseButton1Down");
runtime.InvokeGuiMouseButton(button.Id,"MouseButton1Up");
runtime.InvokeGuiHover(button.Id,true);
runtime.InvokeGuiHover(button.Id,false);
runtime.InvokeGuiTextFocus(box.Id,"Focused");
runtime.UpdateGuiTextInput(box.Id,"hello");
runtime.InvokeGuiTextFocus(box.Id,"FocusLost",true);
runtime.InvokeUIDragDetectorSignal(detector.Id,"DragStart",11,22);
runtime.InvokeUIDragDetectorSignal(detector.Id,"DragContinue",11,22);
runtime.Update(.1f);
runtime.InvokeGuiActivated(button.Id);
runtime.InvokeGuiMouseButton(button.Id,"MouseButton1Down");
runtime.InvokeGuiTextFocus(box.Id,"Focused");
runtime.InvokeUIDragDetectorSignal(detector.Id,"DragStart",11,22);
var expected=new[]{"READY","CLICK_OK","DOWN_OK","UP_OK","ENTER_OK","LEAVE_OK","FOCUS_OK","CHANGE_OK","LOST_OK","DRAG_OK","DESTROY_OK",$"{script.Name} finished."};
if (!logs.SequenceEqual(expected)) throw new Exception(string.Join(" | ",logs));
Console.WriteLine("Simulated GUI signal connections, payloads and destruction passed.");
