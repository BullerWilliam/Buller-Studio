using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallWireframeMethods(SceneNode node, Table instance)
    {
        foreach (var method in LocalHandleAdornmentData.WireframeMethods)
            instance.Set(method, DynValue.NewCallback((_, args) =>
            {
                if (!IsLiveInstance(node, instance)) return DynValue.Nil;
                int index = GetInstanceMethodArgumentIndex(node, args);
                var data = node.LocalHandleAdornment ?? new LocalHandleAdornmentData();
                if (method == "Clear")
                {
                    if (args.Count != index) throw new ScriptRuntimeException("Clear expects no arguments.");
                    data.WireframeLines.Clear();
                    node.LocalHandleAdornment = data;
                    return DynValue.Nil;
                }
                List<float[]> points = [];
                bool closed = false;
                if (method == "AddLine")
                {
                    if (args.Count != index + 2 || !TryReadVector3(args[index], out var from) || !TryReadVector3(args[index + 1], out var to))
                        throw new ScriptRuntimeException("Expected two finite Vector3 values.");
                    points.Add(VectorArray(from)); points.Add(VectorArray(to));
                }
                else
                {
                    if (args.Count < index + 1 || args.Count > index + (method == "AddPath" ? 2 : 1)
                        || args[index].Type != DataType.Table || runtimeTypeTags.TryGetValue(args[index].Table,out var typeTag))
                        throw new ScriptRuntimeException("Expected a dense Vector3 array.");
                    if (args.Count == index + 2)
                    {
                        if (args[index + 1].Type != DataType.Boolean) throw new ScriptRuntimeException("Expected boolean loop.");
                        closed = args[index + 1].Boolean;
                    }
                    var list = args[index].Table;
                    int count = list.Length;
                    if (count > LocalHandleAdornmentData.MaximumWireframeLines * 2 || list.Pairs.Take(count + 1).Count() != count
                        || list.Pairs.Any(pair => pair.Key.Type != DataType.Number || pair.Key.Number < 1 || pair.Key.Number > count || Math.Truncate(pair.Key.Number) != pair.Key.Number))
                        throw new ScriptRuntimeException("Invalid or oversized point array.");
                    for (int i=1;i<=count;i++)
                    {
                        if (!TryReadVector3(list.Get(i), out var point)) throw new ScriptRuntimeException("Expected finite Vector3 points.");
                        points.Add(VectorArray(point));
                    }
                }
                bool path = method == "AddPath";
                if (!path && points.Count % 2 != 0) throw new ScriptRuntimeException("Expected pairs of points.");
                if (path && points.Count < 2) throw new ScriptRuntimeException("Expected at least two path points.");
                int added = path ? points.Count - 1 + (closed ? 1 : 0) : points.Count / 2;
                if (data.WireframeLines.Count + added > LocalHandleAdornmentData.MaximumWireframeLines)
                    throw new ScriptRuntimeException("Local wireframe line limit exceeded.");
                void Append(float[] a,float[] b) => data.WireframeLines.Add(new([.. a], [.. b], [.. data.Color], data.Transparency, data.Thickness));
                for (int i=0;i<points.Count-1;i+=path ? 1 : 2) Append(points[i],points[i+1]);
                if (path && closed) Append(points[^1],points[0]);
                node.LocalHandleAdornment = data;
                return DynValue.Nil;
            }));
    }
}
