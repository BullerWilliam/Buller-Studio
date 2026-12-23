using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var script = new GameScript { Source = """
    local function verify(name, ancestors, unrelated)
        local value = assert(Instance.new(name))
        assert(value.ClassName == name and value:IsA(name))
        for _, ancestor in ipairs(ancestors) do
            assert(value:IsA(ancestor), name .. " failed IsA(" .. ancestor .. ")")
        end
        for _, other in ipairs(unrelated) do
            assert(not value:IsA(other), name .. " falsely matched IsA(" .. other .. ")")
        end
        value:Destroy()
    end
    verify("ImageLabel", {"GuiLabel", "GuiObject", "GuiBase2d", "GuiBase", "Instance", "Object"}, {"GuiButton", "TextLabel"})
    verify("TextLabel", {"GuiLabel", "GuiObject", "GuiBase2d", "GuiBase", "Instance", "Object"}, {"GuiButton", "ImageLabel"})
    verify("LocalScript", {"Script", "BaseScript", "LuaSourceContainer", "Instance", "Object"}, {"ModuleScript"})
    verify("MeshPart", {"TriangleMeshPart", "BasePart", "PVInstance", "Instance", "Object"}, {"PartOperation", "Part", "FormFactorPart"})
    verify("UnionOperation", {"PartOperation", "TriangleMeshPart", "BasePart", "PVInstance", "Instance", "Object"}, {"MeshPart", "Part"})
    verify("Motor6D", {"Motor", "JointInstance", "Instance", "Object"}, {"Weld", "Constraint"})
    verify("Part", {"FormFactorPart", "BasePart", "PVInstance", "Instance", "Object"}, {"Seat", "SpawnLocation", "WedgePart"})
    verify("Seat", {"Part", "FormFactorPart", "BasePart", "PVInstance", "Instance", "Object"}, {"VehicleSeat", "SpawnLocation"})
    verify("SpawnLocation", {"Part", "FormFactorPart", "BasePart", "PVInstance", "Instance", "Object"}, {"Seat", "VehicleSeat"})
    verify("WedgePart", {"FormFactorPart", "BasePart", "PVInstance", "Instance", "Object"}, {"Part", "CornerWedgePart"})
    verify("Tool", {"BackpackItem", "Model", "PVInstance", "Instance", "Object"}, {"Accessory", "BasePart"})
    verify("TextButton", {"GuiButton", "GuiObject", "Instance", "Object"}, {"GuiLabel"})
    verify("ModuleScript", {"LuaSourceContainer", "Instance", "Object"}, {"BaseScript", "Script"})
    verify("VehicleSeat", {"BasePart", "PVInstance", "Instance", "Object"}, {"Part", "FormFactorPart", "Seat"})
    verify("CornerWedgePart", {"BasePart", "PVInstance", "Instance", "Object"}, {"Part", "FormFactorPart", "WedgePart"})
    verify("TrussPart", {"BasePart", "PVInstance", "Instance", "Object"}, {"Part", "FormFactorPart"})
    verify("Weld", {"JointInstance", "Instance", "Object"}, {"Motor", "Motor6D"})
    local folder = Instance.new("Folder", workspace)
    local seat = Instance.new("Seat", folder)
    assert(seat.Parent==folder and folder:FindFirstChildWhichIsA("Part")==seat)
    assert(folder:FindFirstChildOfClass("Part")==nil)
    assert(game:FindFirstChildWhichIsA("FormFactorPart",true)==seat)
    local tool = Instance.new("Tool", folder)
    assert(tool.Parent==folder and folder:FindFirstChildWhichIsA("BackpackItem")==tool)
    assert(folder:FindFirstChildWhichIsA("Model")==tool and folder:FindFirstChildOfClass("Model")==nil)
    folder:Destroy()
    print("EXACT_SUBCLASS_INHERITANCE_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
if (!logs.SequenceEqual(["EXACT_SUBCLASS_INHERITANCE_OK", $"{script.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("EXACT_SUBCLASS_INHERITANCE_OK");
