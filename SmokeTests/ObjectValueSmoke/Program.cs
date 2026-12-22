using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local holder = Instance.new("ObjectValue", workspace)
        local target = Instance.new("Folder", workspace)
        local count, property, last = 0, 0, nil
        holder.Changed:Connect(function(...)
            assert(select("#", ...) == 1, "Changed must send exactly one argument, including nil")
            local value = ...
            count = count + 1
            last = value
        end)
        holder:GetPropertyChangedSignal("Value"):Connect(function(...)
            assert(select("#", ...) == 0)
            property = property + 1
        end)
        holder:SetProperty("Value", target)
        assert(count == 1 and property == 1 and last == target and holder.Value == target, "explicit set dispatch")
        holder:SetProperty("Value", target)
        holder.Value = target
        assert(count == 1 and property == 1, "equivalent write dispatched")
        local child = Instance.new("StringValue", holder)
        child:SetProperty("Name", "Value")
        assert(child.Parent == holder and holder:FindFirstChild("Value") == child and holder.Value == target, "child shadowed reference")
        holder.Value = workspace
        assert(count == 2 and property == 2 and last == workspace and holder.Value == workspace, "direct write dispatched")
        holder.Value = Vector3.new(2, 3, 4)
        assert(count == 2 and holder.Value == workspace, "invalid type changed reference")
        holder.Value = target
        target:Destroy()
        assert(count == 4 and property == 4 and last == nil and holder.Value == nil, "destroy cleared more or less than once")
        holder.Value = nil
        assert(count == 4 and property == 4 and holder:FindFirstChild("Value") == child)
        print("OBJECT_VALUE_EXACTLY_ONCE_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["OBJECT_VALUE_EXACTLY_ONCE_OK", $"{lua.Name} finished."]))
    throw new Exception("ObjectValue smoke failed:" + Environment.NewLine + string.Join(Environment.NewLine, logs));
