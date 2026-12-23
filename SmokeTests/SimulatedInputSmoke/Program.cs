using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var script = new GameScript { Source = """
    local input = game:GetService("UserInputService")
    local actions = game:GetService("ContextActionService")
    input.InputBegan:Connect(function(value, processed)
        assert(typeof(value)=="InputObject" and value.UserInputState=="Begin")
        assert(input:IsKeyDown(value.KeyCode))
        print("BEGAN",value.KeyCode,processed)
    end)
    input.InputEnded:Connect(function(value, processed)
        assert(value.UserInputState=="End" and not input:IsKeyDown(value.KeyCode))
        print("ENDED",value.KeyCode,processed)
    end)
    input.InputChanged:Connect(function(value, processed)
        assert(value.UserInputType=="MouseMovement" and value.UserInputState=="Change")
        assert(value.Position.X==15 and value.Position.Y==25 and value.Delta.X==15 and value.Delta.Y==25)
        local pos=input:GetMouseLocation()
        assert(pos.X==15 and pos.Y==25 and processed==false)
        print("MOUSE_OK")
    end)
    actions:BindActionAtPriority("lower",function() print("LOWER_RAN"); return Enum.ContextActionResult.Pass end,false,100,Enum.KeyCode.A)
    actions:BindActionAtPriority("higher",function(name,state,value)
        assert(name=="higher" and value.KeyCode=="A")
        print("SINK",state)
        return Enum.ContextActionResult.Sink
    end,false,200,Enum.KeyCode.A)
    assert(actions:GetBoundActionInfo("higher").PriorityLevel==200)
    print("INPUT_READY")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(script.Id);
if (!logs.Contains("INPUT_READY")) throw new Exception(string.Join(" | ", logs));
if (!runtime.FireUserInput("A", true, false)) throw new Exception("Priority input was not sunk.");
runtime.Update(.05f);
if (runtime.FireUserInput("A", true, false, isRepeat: true)) throw new Exception("Repeat input was consumed.");
runtime.Update(.05f);
if (!runtime.FireUserInput("A", false, false)) throw new Exception("Priority release was not sunk.");
runtime.Update(.05f);
if (runtime.FireUserInput("A", true, true)) throw new Exception("Processed input reached binding.");
runtime.Update(.05f);
runtime.ReleaseAllPressedKeys();
runtime.Update(.05f);
runtime.FireMouseMovement(15,25);
runtime.Update(.05f);
runtime.FireMouseMovement(15,25);
runtime.Update(.05f);
foreach (var entry in new[] {"BEGAN\tA\tfalse", "BEGAN\tA\ttrue", "MOUSE_OK", "SINK\tBegin"})
    if (logs.Count(line => line == entry) != 1) throw new Exception(string.Join(" | ",logs));
if (logs.Count(line=>line=="ENDED\tA\tfalse") != 2 || logs.Count(line=>line=="SINK\tEnd") != 2 || logs.Contains("LOWER_RAN") || logs.Any(line=>line.Contains("assertion failed",StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(" | ",logs));
Console.WriteLine("Simulated input and action dispatch passed (no hardware input).");
