using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private DynValue BulkMoveTo(SceneNode worldRoot, CallbackArguments args)
    {
        var index = GetInstanceMethodArgumentIndex(worldRoot, args);
        if (!instances.TryGetValue(worldRoot.Id,out var rootInstance) || !IsLiveInstance(worldRoot,rootInstance))
            throw new ScriptRuntimeException("BulkMoveTo requires a live WorldRoot.");
        if (args.Count-index is < 2 or > 3) throw new ScriptRuntimeException("BulkMoveTo expects a dense part list and CFrame list.");
        if (args[index].Type != DataType.Table || args[index + 1].Type != DataType.Table)
            throw new ScriptRuntimeException("BulkMoveTo expects dense array tables.");
        var partsTable = args[index].Table;
        var framesTable = args[index + 1].Table;
        var count = partsTable.Pairs.Count();
        static bool Dense(Table table, int length) => table.Pairs.All(pair => pair.Key.Type==DataType.Number
            && double.IsFinite(pair.Key.Number) && pair.Key.Number>=1 && pair.Key.Number<=length
            && pair.Key.Number==Math.Truncate(pair.Key.Number));
        if (count != framesTable.Pairs.Count() || count > 100000 || !Dense(partsTable,count) || !Dense(framesTable,count))
            throw new ScriptRuntimeException("BulkMoveTo requires equally sized dense arrays.");
        var mode = "FireAllEvents";
        if (index + 2 < args.Count && !args[index + 2].IsNil())
            mode = args[index + 2].Type==DataType.String ? args[index + 2].String : string.Empty;
        if (mode is not ("FireAllEvents" or "FireCFrameChanged"))
            throw new ScriptRuntimeException("BulkMoveTo requires a valid BulkMoveMode.");

        var worldParts = GetWorldRootParts(worldRoot).ToHashSet(ReferenceEqualityComparer.Instance);
        var updates = new List<(SceneNode Part, Table Instance, float[] Frame)>((int)count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 1; i <= count; i++)
        {
            var part = ReadLiveInstance(partsTable.Get(i));
            if (part is null || !SceneNodeTypes.IsBasePart(part) || !worldParts.Contains(part) || !seen.Add(part.Id))
                throw new ScriptRuntimeException("BulkMoveTo partList contains a non-live, duplicate, or out-of-world part.");
            var frameValue = framesTable.Get(i);
            if (!IsTypedValue(frameValue, "CFrame") || !cframeComponents.TryGetValue(frameValue.Table, out var raw)
                || !CFrameOrthonormalization.TryNormalize(raw, out var frame)
                || frame.Take(3).Any(v => !float.IsFinite(v) || Math.Abs(v) > 1000000))
                throw new ScriptRuntimeException("BulkMoveTo cframeList contains an invalid CFrame.");
            if (!instances.TryGetValue(part.Id, out var instance) || !IsLiveInstance(part, instance))
                throw new ScriptRuntimeException("BulkMoveTo partList contains a non-live part.");
            updates.Add((part, instance, frame));
        }

        // Validate everything first, then perform one write phase before any event phase.
        foreach (var update in updates)
        {
            update.Part.Position = update.Frame[..3];
            update.Part.Rotation = PivotToMath.Degrees(update.Frame);
            PublishPosition(update.Part, update.Instance, VectorValue(update.Part.Position));
            update.Instance.Set("Rotation", VectorValue(update.Part.Rotation));
            scriptDrivenTransformChanges.Add(update.Part.Id);
        }
        foreach (var update in updates)
        {
            if (!IsLiveInstance(update.Part,update.Instance)) continue;
            if (mode == "FireAllEvents")
            {
                NotifyPropertyChanged(update.Part, "Position", GetPropertyValue(update.Part, "Position"));
                if(IsLiveInstance(update.Part,update.Instance)) NotifyPropertyChanged(update.Part, "Rotation", GetPropertyValue(update.Part, "Rotation"));
            }
            if(IsLiveInstance(update.Part,update.Instance)) NotifyPropertyChanged(update.Part, "CFrame", GetBasePartCFrame(update.Part));
        }
        return DynValue.Nil;
    }
}
