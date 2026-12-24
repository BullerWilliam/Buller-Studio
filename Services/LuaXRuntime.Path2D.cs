using System.Runtime.CompilerServices;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly ConditionalWeakTable<Table, Path2DPointData> path2DPoints = new();

    private void InstallPath2DPoint()
    {
        var type = new Table(script);
        type.Set("new", DynValue.NewCallback((_, args) =>
        {
            if (args.Count is not (0 or 1 or 3)) throw new ScriptRuntimeException("Expected zero, one, or three UDim2 arguments.");
            var point = new Path2DPointData();
            if (args.Count > 0) point.Position = ReadPath2DUdim(args[0]);
            if (args.Count == 3)
            {
                point.LeftTangent = ReadPath2DUdim(args[1]);
                point.RightTangent = ReadPath2DUdim(args[2]);
            }
            return MakePath2DPoint(point);
        }));
        script.Globals.Set("Path2DControlPoint", DynValue.NewTable(type));
    }

    private float[] ReadPath2DUdim(DynValue value)
    {
        if (!TryReadTypedUDim2Components(value, out var components) || components.Any(v => !float.IsFinite(v)))
            throw new ScriptRuntimeException("Expected a finite UDim2.");
        return components;
    }

    private DynValue Path2DUdim(float[] v) => CreateUDim2(v[0], v[1], v[2], v[3]);

    private DynValue MakePath2DPoint(Path2DPointData input)
    {
        var point = input.Copy();
        var table = new Table(script);
        path2DPoints.Add(table, point);
        runtimeTypeTags.Add(table, new LuaXTypeTag("Path2DControlPoint"));
        var meta = new Table(script);
        meta.Set("__index", DynValue.NewCallback((_, args) => args.Count == 2 && args[1].Type == DataType.String ? args[1].String switch
        {
            "Position" => Path2DUdim(point.Position),
            "LeftTangent" => Path2DUdim(point.LeftTangent),
            "RightTangent" => Path2DUdim(point.RightTangent),
            _ => DynValue.Nil
        } : DynValue.Nil));
        meta.Set("__newindex", DynValue.NewCallback((_, _) => throw new ScriptRuntimeException("Path2DControlPoint values are immutable.")));
        table.MetaTable = meta;
        return DynValue.NewTable(table);
    }

    private Path2DPointData ReadPath2DPoint(DynValue value)
    {
        if (value.Type != DataType.Table || !path2DPoints.TryGetValue(value.Table, out var point)) throw new ScriptRuntimeException("Expected Path2DControlPoint.");
        return point.Copy();
    }

    private static string? Path2DProperty(SceneNode node, string name) =>
        node.Type == "Path2D" ? Path2DData.Properties.FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue GetPath2DProperty(SceneNode node, string name)
    {
        var data = node.Path2D ?? new Path2DData();
        return name switch
        {
            "Closed" => DynValue.NewBoolean(data.Closed),
            "Visible" => DynValue.NewBoolean(data.Visible),
            "Thickness" => DynValue.NewNumber(data.Thickness),
            "ZIndex" => DynValue.NewNumber(data.ZIndex),
            "Color3" => CreateColor(data.Color[0], data.Color[1], data.Color[2]),
            _ => DynValue.Nil
        };
    }

    private DynValue SetPath2DProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.Path2D ?? new Path2DData();
        switch (name)
        {
            case "Closed" when value.Type == DataType.Boolean:
                if (data.Closed == value.Boolean) return DynValue.Nil;
                data.Closed = value.Boolean; break;
            case "Visible" when value.Type == DataType.Boolean:
                if (data.Visible == value.Boolean) return DynValue.Nil;
                data.Visible = value.Boolean; break;
            case "Thickness" when value.Type == DataType.Number && double.IsFinite(value.Number):
                var thickness = (float)Math.Clamp(value.Number, 0, 100);
                if (data.Thickness == thickness) return DynValue.Nil;
                data.Thickness = thickness; break;
            case "ZIndex" when value.Type == DataType.Number && double.IsFinite(value.Number) && value.Number >= int.MinValue && value.Number <= int.MaxValue && Math.Truncate(value.Number) == value.Number:
                if (data.ZIndex == (int)value.Number) return DynValue.Nil;
                data.ZIndex = (int)value.Number; break;
            case "Color3" when TryReadContrastColor(value, out var color):
                if (data.Color.SequenceEqual(color)) return DynValue.Nil;
                data.Color = color; break;
            default: throw new ScriptRuntimeException("Invalid Path2D property value.");
        }
        node.Path2D = data;
        NotifyPropertyChanged(node, name, GetPath2DProperty(node, name));
        return DynValue.Nil;
    }

    private void InstallPath2D(SceneNode node, Table instance)
    {
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var i = args.Count > 0 && args[0].Type == DataType.Table && ReferenceEquals(args[0].Table, signal) ? 1 : 0;
            return args.Count == i + 1 && args[i].Type == DataType.Function && IsLiveInstance(node, instance)
                ? ConnectScriptCallback(propertyChangedSignalCallbacks, $"{node.Id}::property::ControlPointChanged", args[i], "ControlPointChanged")
                : DynValue.Nil;
        }));
        instance.Set("ControlPointChanged", DynValue.NewTable(signal));
        foreach (var method in Path2DData.Methods.Where(name => name != "ControlPointChanged"))
            instance.Set(method, DynValue.NewCallback((_, args) =>
            {
                if (!IsLiveInstance(node, instance)) return DynValue.Nil;
                var offset = GetInstanceMethodArgumentIndex(node, args);
                var count = args.Count - offset;
                var data = node.Path2D ?? new Path2DData();
                int PointIndex(int upperBound)
                {
                    if (count < 1 || args[offset].Type != DataType.Number || args[offset].Number < 1 || args[offset].Number > upperBound || Math.Truncate(args[offset].Number) != args[offset].Number)
                        throw new ScriptRuntimeException("Path2D control point index out of bounds.");
                    return (int)args[offset].Number - 1;
                }
                switch (method)
                {
                    case "GetMaxControlPoints" when count == 0: return DynValue.NewNumber(Path2DData.MaxPoints);
                    case "GetControlPoint" when count == 1: return MakePath2DPoint(data.Points[PointIndex(data.Points.Count)]);
                    case "GetControlPoints" when count == 0:
                        var result = new Table(script);
                        for (var i = 0; i < data.Points.Count; i++) result.Set(i + 1, MakePath2DPoint(data.Points[i]));
                        return DynValue.NewTable(result);
                    case "GetPositionOnCurve" when count == 1:
                        if (args[offset].Type != DataType.Number || !double.IsFinite(args[offset].Number) || args[offset].Number < 0 || args[offset].Number > 1 || data.Points.Count < 2)
                            throw new ScriptRuntimeException("Path2D requires two points and a finite parameter from 0 to 1.");
                        return Path2DUdim(data.Sample(args[offset].Number));
                    case "GetLength" when count==0:
                    case "GetBoundingRect" when count==0:
                    case "GetPositionOnCurveArcLength" when count==1:
                    case "GetTangentOnCurve" when count==1:
                    case "GetTangentOnCurveArcLength" when count==1:
                        return QueryLocalPath2DGeometry(node,method,count==1?args[offset]:DynValue.Nil);
                    case "InsertControlPoint" when count == 2:
                        if (data.Points.Count >= Path2DData.MaxPoints) throw new ScriptRuntimeException("Path2D control point limit.");
                        data.Points.Insert(PointIndex(data.Points.Count + 1), ReadPath2DPoint(args[offset + 1])); break;
                    case "RemoveControlPoint" when count == 1:
                        data.Points.RemoveAt(PointIndex(data.Points.Count)); break;
                    case "UpdateControlPoint" when count == 2:
                        data.Points[PointIndex(data.Points.Count)] = ReadPath2DPoint(args[offset + 1]); break;
                    case "SetControlPoints" when count == 1 && args[offset].Type == DataType.Table:
                        var points = args[offset].Table;
                        if (points.Length > Path2DData.MaxPoints || points.Pairs.Any(pair => pair.Key.Type != DataType.Number || pair.Key.Number < 1 || pair.Key.Number > points.Length || Math.Truncate(pair.Key.Number) != pair.Key.Number))
                            throw new ScriptRuntimeException("Expected a bounded dense array of control points.");
                        var next = new List<Path2DPointData>();
                        for (var i = 1; i <= points.Length; i++) next.Add(ReadPath2DPoint(points.Get(i)));
                        data.Points = next; break;
                    default: throw new ScriptRuntimeException("Invalid Path2D arguments.");
                }
                node.Path2D = data;
                FirePropertyChangedSignal(node, "ControlPointChanged");
                return DynValue.Nil;
            }));
    }
}
