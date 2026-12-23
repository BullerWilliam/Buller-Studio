using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var tool=new SceneNode { Type="Tool", Name="Tool", Enabled=true };
scene.Workspace.Children.Add(tool);
var script=new GameScript { Source="""
    local tool=workspace.Tool
    local function connected(signal,cb)
        assert(typeof(signal)=="RBXScriptSignal","signal type")
        local c=signal:Connect(cb)
        assert(typeof(c)=="RBXScriptConnection" and c.Connected,"connection type")
        return c
    end
    local second
    local first
    first=connected(tool.Equipped,function()
        second:Disconnect()
        first:Disconnect()
        print("EQUIP")
    end)
    second=connected(tool.Equipped,function() print("STALE_EQUIP") end)
    local activate=connected(tool.Activated,function() print("ACTIVATE") end)
    local deactivate=connected(tool.Deactivated,function() print("DEACTIVATE") end)
    local unequip=connected(tool.Unequipped,function() print("UNEQUIP") end)
    local staleSignal=tool.Deactivated
    print("READY")
    task.wait(.1)
    assert(not first.Connected and not second.Connected)
    activate:Disconnect()
    activate:Disconnect()
    assert(not activate.Connected)
    tool:Destroy()
    assert(not deactivate.Connected and not unequip.Connected)
    assert(staleSignal:Connect(function() print("STALE_DESTROYED") end)==nil)
    print("DESTROY_OK")
    """};
scene.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(script.Id);
if (!logs.SequenceEqual(["READY"])) throw new Exception(string.Join(" | ",logs));
runtime.InvokeToolActivated(tool.Id);
runtime.InvokeToolEquipped(tool.Id,true);
runtime.InvokeToolActivated(tool.Id);
runtime.InvokeToolActivated(tool.Id);
runtime.DeactivateTool(tool.Id);
runtime.DeactivateTool(tool.Id);
runtime.InvokeToolEquipped(tool.Id,false);
runtime.Update(.1f);
runtime.InvokeToolEquipped(tool.Id,true);
runtime.InvokeToolActivated(tool.Id);
runtime.DeactivateTool(tool.Id);
runtime.InvokeToolEquipped(tool.Id,false);
var expected=new[]{"READY","EQUIP","ACTIVATE","DEACTIVATE","UNEQUIP","DESTROY_OK",$"{script.Name} finished."};
if (!logs.SequenceEqual(expected)) throw new Exception(string.Join(" | ",logs));
Console.WriteLine("Tool signal connection lifecycle and destruction passed.");
