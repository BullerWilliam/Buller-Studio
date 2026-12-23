using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record DataModelChild(Table Instance, SceneNode? Node, string Name, string ClassName);
    private HashSet<Table>? dataModelRootInstances;

    private void InstallDataModelHierarchy(Table game)
    {
        var roots = new List<DataModelChild>();
        var seen = new HashSet<Table>(ReferenceEqualityComparer.Instance);
        dataModelRootInstances = seen;
        foreach (var pair in game.Pairs)
        {
            if (pair.Value.Type != DataType.Table || seen.Contains(pair.Value.Table)) continue;
            var instance = pair.Value.Table;
            var name = instance.Get("Name");
            var type = instance.Get("ClassName");
            if (name.Type != DataType.String || type.Type != DataType.String) continue;
            seen.Add(instance);
            roots.Add(new DataModelChild(instance, ReadLiveInstance(pair.Value), name.String, type.String));
        }

        IEnumerable<DataModelChild> Candidates(bool recursive)
        {
            foreach (var root in roots) yield return root;
            if (!recursive) yield break;
            foreach (var root in roots)
            {
                if (root.Node is null) continue;
                foreach (var node in GameProjectStore.Flatten(root.Node.Children))
                    if (instances.TryGetValue(node.Id, out var instance))
                        yield return new DataModelChild(instance, node, ReadPendingAnimationString(node, "Name", node.Name), node.Type);
            }
        }

        DynValue ListChildren(CallbackArguments args, bool recursive)
        {
            if (args.Count != SearchArgumentIndex(game, args)) return DynValue.Nil;
            var result = new Table(script);
            int i = 1;
            foreach (var candidate in Candidates(recursive)) result.Set(i++, DynValue.NewTable(candidate.Instance));
            return DynValue.NewTable(result);
        }

        DynValue FindChild(CallbackArguments args, int searchMode)
        {
            var i = SearchArgumentIndex(game, args);
            var count = args.Count - i;
            if (count < 1 || count > (searchMode == 1 ? 1 : 2) || args[i].Type != DataType.String
                || count == 2 && args[i + 1].Type != DataType.Boolean) return DynValue.Nil;
            var query = args[i].String;
            var recursive = count == 2 && args[i + 1].Boolean;
            var match = Candidates(recursive).FirstOrDefault(candidate => searchMode switch
            {
                0 => candidate.Name == query,
                1 => candidate.ClassName == query,
                _ => query is "Object" or "Instance" || (candidate.Node is { } node
                    ? IsA(node, query) : candidate.ClassName == query)
            });
            return match is null ? DynValue.Nil : DynValue.NewTable(match.Instance);
        }

        game.Set("GetChildren", DynValue.NewCallback((_, args) => ListChildren(args, false)));
        game.Set("GetDescendants", DynValue.NewCallback((_, args) => ListChildren(args, true)));
        game.Set("FindFirstChild", DynValue.NewCallback((_, args) => FindChild(args, 0)));
        game.Set("FindFirstChildOfClass", DynValue.NewCallback((_, args) => FindChild(args, 1)));
        game.Set("FindFirstChildWhichIsA", DynValue.NewCallback((_, args) => FindChild(args, 2)));
        game.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = SearchArgumentIndex(game, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.String
                && args[i].String is "Object" or "Instance" or "ServiceProvider" or "DataModel");
        }));
        game.Set("IsAncestorOf", DynValue.NewCallback((_, args) =>
        {
            var i = SearchArgumentIndex(game, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.Table
                && (seen.Contains(args[i].Table) || ReadLiveInstance(args[i]) is { } node && IsAttached(node)));
        }));
        var meta = new Table(script);
        meta.Set("__index", DynValue.NewCallback((_, args) =>
            args.Count == 2 && args[1].Type == DataType.String && args[1].String == "ClassName"
                ? DynValue.NewString("DataModel") : DynValue.Nil));
        meta.Set("__newindex", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 3 || args[1].Type != DataType.String) return DynValue.Nil;
            if (args[1].String == "ClassName") throw new ScriptRuntimeException("DataModel.ClassName is read-only.");
            game.Set(args[1].String, args[2]);
            return DynValue.Nil;
        }));
        meta.ReadOnly = true;
        game.MetaTable = meta;
    }
}
