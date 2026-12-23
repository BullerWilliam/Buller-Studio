using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local holder = Instance.new("IntValue", workspace)
        local changed = holder.Changed
        local property = holder:GetPropertyChangedSignal("Value")
        local laterChanged, laterProperty
        local firstChanged = changed:Connect(function(value)
            assert(value == 7 or value == 8)
            laterChanged:Disconnect()
            print("CHANGED", value)
        end)
        laterChanged = changed:Connect(function() print("STALE_CHANGED") end)
        local firstProperty = property:Connect(function(...)
            assert(select("#", ...) == 0)
            laterProperty:Disconnect()
            print("PROPERTY")
        end)
        laterProperty = property:Connect(function() print("STALE_PROPERTY") end)
        holder:SetProperty("Value", 7)
        assert(not laterChanged.Connected and not laterProperty.Connected)
        assert(typeof(changed) == "RBXScriptSignal" and typeof(property) == "RBXScriptSignal")
        holder:SetProperty("Value", 7)
        holder.Value = 8
        task.wait(.1)
        holder:Destroy()
        assert(not firstChanged.Connected and not firstProperty.Connected)
        assert(changed:Connect(function() end) == nil)
        assert(property:Connect(function() end) == nil)
        assert(holder:GetPropertyChangedSignal("Value") == nil)
        print("PROPERTY_CLEANUP")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
runtime.Update(.1f);
if (!logs.SequenceEqual(["PROPERTY", "CHANGED\t7", "PROPERTY", "CHANGED\t8", "PROPERTY_CLEANUP", $"{lua.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("Property and Changed connection snapshots and destruction cleanup passed.");
