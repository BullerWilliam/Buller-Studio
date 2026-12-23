using System.Numerics;
using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalPathWaypoint(Vector3 Position, string Action, string Label);
    private readonly ConditionalWeakTable<Table, LocalPathWaypoint> localPathWaypoints = new();
    private Table pathWaypointMetatable = null!;

    private static bool ValidPathWaypointAction(string action) => action is "Walk" or "Jump" or "Custom";

    private DynValue PathWaypointValue(Vector3 position, string action, string label)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z) || !ValidPathWaypointAction(action))
            throw new ScriptRuntimeException("PathWaypoint requires a finite Vector3 position and valid PathWaypointAction.");
        var handle = new Table(script);
        localPathWaypoints.Add(handle, new LocalPathWaypoint(position, action, label));
        runtimeTypeTags.Add(handle, new LuaXTypeTag("PathWaypoint"));
        handle.MetaTable = pathWaypointMetatable;
        handle.ReadOnly = true;
        return DynValue.NewTable(handle);
    }

    private bool TryGetPathWaypoint(DynValue value, out LocalPathWaypoint data)
    {
        if (value.Type == DataType.Table && localPathWaypoints.TryGetValue(value.Table, out var stored))
        {
            data = stored;
            return true;
        }

        data = null!;
        return false;
    }

    private void InstallRobloxPathWaypoint()
    {
        pathWaypointMetatable = new Table(script);
        pathWaypointMetatable.Set("__index", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 2 || !TryGetPathWaypoint(args[0], out var data) || args[1].Type != DataType.String)
                return DynValue.Nil;
            return args[1].String switch
            {
                "Position" => VectorValue(VectorArray(data.Position)),
                "Action" => DynValue.NewString(data.Action),
                "Label" => DynValue.NewString(data.Label),
                _ => DynValue.Nil
            };
        }));
        pathWaypointMetatable.Set("__eq", DynValue.NewCallback((_, args) =>
            DynValue.NewBoolean(args.Count == 2 && TryGetPathWaypoint(args[0], out var left)
                && TryGetPathWaypoint(args[1], out var right) && left == right)));
        pathWaypointMetatable.Set("__metatable", DynValue.False);
        pathWaypointMetatable.ReadOnly = true;

        var library = new Table(script);
        library.Set("new", DynValue.NewCallback((_, args) =>
        {
            if (args.Count > 3) throw new ScriptRuntimeException("PathWaypoint.new expects position, action, and label.");
            var position = Vector3.Zero;
            if (args.Count > 0 && !args[0].IsNil() && !TryReadVector3(args[0], out position))
                throw new ScriptRuntimeException("PathWaypoint.new expects a finite Vector3 position.");
            string action = "Walk";
            if (args.Count > 1 && !args[1].IsNil())
            {
                if (args[1].Type != DataType.String || !ValidPathWaypointAction(args[1].String))
                    throw new ScriptRuntimeException("PathWaypoint.new expects a PathWaypointAction.");
                action = args[1].String;
            }
            string label = "";
            if (args.Count > 2 && !args[2].IsNil())
            {
                if (args[2].Type != DataType.String) throw new ScriptRuntimeException("PathWaypoint.new expects a string label.");
                label = args[2].String;
            }
            return PathWaypointValue(position, action, label);
        }));
        library.ReadOnly = true;
        script.Globals.Set("PathWaypoint", DynValue.NewTable(library));
    }
}
