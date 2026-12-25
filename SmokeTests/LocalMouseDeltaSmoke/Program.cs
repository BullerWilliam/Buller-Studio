using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var client = new GameScript
{
    Name = "MouseDeltaClient",
    Source = """
        local input=game:GetService("UserInputService")
        local run=game:GetService("RunService")
        local calls=0
        local frame=0
        local preX,preY=0,0
        input.InputChanged:Connect(function(value)
            if value.UserInputType~="MouseMovement" then return end
            calls=calls+1
            local d=input:GetMouseDelta()
            local expected={{0,0},{0,0},{4,6},{4,6},{0,0},{2,4}}
            if calls<=#expected then assert(d.X==expected[calls][1] and d.Y==expected[calls][2]) end
            local repeatValue=input:GetMouseDelta()
            assert(repeatValue.X==d.X and repeatValue.Y==d.Y)
            assert(math.isfinite(d.X) and math.isfinite(d.Y) and math.isfinite(value.Delta.X) and math.isfinite(value.Delta.Y),"nonfinite input delta")
            print("MOUSE_DELTA",calls,d.X,d.Y)
            if calls==1 then
                input.MouseBehavior=Enum.MouseBehavior.LockCenter
                input.MouseDeltaSensitivity=0
            elseif calls==2 then
                input.MouseBehavior=Enum.MouseBehavior.LockCurrentPosition
                input.MouseDeltaSensitivity=2
            end
        end)
        run.PreRender:Connect(function()
            frame=frame+1
            local d=input:GetMouseDelta()
            preX,preY=d.X,d.Y
            print("MOUSE_PRE",frame,preX,preY)
        end)
        run.RenderStepped:Connect(function()
            local d=input:GetMouseDelta()
            assert(d.X==preX and d.Y==preY)
            print("MOUSE_RENDER",frame,d.X,d.Y)
        end)
        assert(input.MouseBehavior==Enum.MouseBehavior.Default)
        assert(input.MouseDeltaSensitivity==1)
        assert(Enum.MouseBehavior.LockCenter=="LockCenter" and Enum.MouseBehavior.LockCurrentPosition=="LockCurrentPosition")
        assert(not pcall(function() Enum.MouseBehavior.Default="invalid" end))
        assert(not pcall(function() input.MouseBehavior="invalid" end))
        assert(not pcall(function() input.MouseDeltaSensitivity=11 end))
        print("MOUSE_DELTA_READY")
        """
};
scene.Scripts.Add(client);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(client.Id);
if (!logs.Contains("MOUSE_DELTA_READY")) throw new Exception(string.Join(" | ", logs));
runtime.FireMouseMovement(10, 20);
runtime.Update(.05f);
runtime.FireMouseMovement(13, 16);
runtime.Update(.05f);
runtime.FireMouseMovement(14, 17);
runtime.FireMouseMovement(15, 19);
runtime.Update(.05f);
runtime.FireMouseMovement(16, 21);
runtime.SetWindowFocused(false);
runtime.Update(.05f);
runtime.SetWindowFocused(true);
runtime.FireMouseMovement(17, 23);
runtime.Update(.05f);
runtime.Update(.05f);
runtime.FireMouseMovement(float.MaxValue, float.MaxValue);
runtime.Update(.05f);
runtime.FireMouseMovement(-float.MaxValue, -float.MaxValue);
runtime.Update(.05f);
foreach (var expected in new[]
{
    "MOUSE_DELTA\t1\t0\t0", "MOUSE_DELTA\t2\t0\t0",
    "MOUSE_DELTA\t3\t4\t6", "MOUSE_DELTA\t4\t4\t6",
    "MOUSE_DELTA\t5\t0\t0", "MOUSE_DELTA\t6\t2\t4"
})
    if (logs.Count(line => line == expected) != 1) throw new Exception(string.Join(" | ", logs));
if (logs.Count(line => line.StartsWith("MOUSE_DELTA\t", StringComparison.Ordinal)) != 8
    || logs.Count(line => line.StartsWith("MOUSE_PRE\t", StringComparison.Ordinal)) != 8
    || logs.Count(line => line.StartsWith("MOUSE_RENDER\t", StringComparison.Ordinal)) != 8)
    throw new Exception("Mouse event or frame assertions failed: " + string.Join(" | ", logs));
if (logs.Any(line => line.Contains("Infinity", StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(" | ", logs));
if (!logs.Any(line => line.StartsWith("MOUSE_PRE\t6\t0\t0", StringComparison.Ordinal)))
    throw new Exception("Mouse delta did not clear on a frame without movement: " + string.Join(" | ", logs));
Console.WriteLine("LOCAL_MOUSE_DELTA_OK");
