using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? StyleReferenceProperty(SceneNode node, string name) =>
        !StyleReferenceData.IsReference(node) ? null
        : name.Equals("StyleSheet", StringComparison.OrdinalIgnoreCase) ? "StyleSheet"
        : node.Type == "StyleDerive" && name.Equals("Priority", StringComparison.OrdinalIgnoreCase) ? "Priority" : null;

    private DynValue GetStyleReferenceProperty(SceneNode node, string name)
    {
        var data = node.StyleReference ?? new StyleReferenceData();
        return name == "Priority" ? DynValue.NewNumber(data.Priority) : GetObjectValueReference(data.SheetId);
    }

    private DynValue SetStyleReferenceProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.StyleReference ?? new StyleReferenceData();
        if (name == "Priority")
        {
            if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number < int.MinValue || value.Number > int.MaxValue || Math.Truncate(value.Number) != value.Number)
                throw new ScriptRuntimeException("Invalid StyleDerive priority.");
            if (data.Priority == (int)value.Number) return DynValue.Nil;
            data.Priority = (int)value.Number;
        }
        else
        {
            var target = value.IsNil() ? null : ReadLiveInstance(value);
            if (!value.IsNil() && (target is not { Type: "StyleSheet" } || !IsAttached(target))) throw new ScriptRuntimeException("Expected a live attached StyleSheet.");
            if (target is not null && node.Type == "StyleDerive" && FindParentNode(node) is { Type: "StyleSheet" } parent
                && (StyleReferenceData.WouldCycle(parent, target, FindNode, node.Id) || StyleReferenceData.DuplicateTarget(parent, node, target.Id)))
                throw new ScriptRuntimeException("StyleSheet derivation introduces a cycle or duplicate.");
            var id = target?.Id ?? string.Empty;
            if (data.SheetId == id) return DynValue.Nil;
            data.SheetId = id;
        }
        node.StyleReference = data;
        NotifyPropertyChanged(node, name, GetStyleReferenceProperty(node, name));
        return DynValue.Nil;
    }

    private void InstallStyleSheetDerives(SceneNode node, Table instance)
    {
        instance.Set("GetDerives", DynValue.NewCallback((_, _) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var result = new Table(script); var index = 1;
            foreach (var child in node.Children.Where(child => child.Type == "StyleDerive").OrderBy(child => child.StyleReference?.Priority ?? 0))
            {
                if (child.StyleReference is not { SheetId.Length: > 0 } reference || FindNode(reference.SheetId) is not { Type: "StyleSheet" } sheet || !IsAttached(sheet) || !instances.TryGetValue(sheet.Id, out var sheetTable)) continue;
                result.Set(index++, DynValue.NewTable(sheetTable));
            }
            return DynValue.NewTable(result);
        }));
        instance.Set("SetDerives", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(node, instance) || !IsAttached(node)) throw new ScriptRuntimeException("SetDerives requires an attached StyleSheet.");
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + 1 || args[index].Type != DataType.Table) throw new ScriptRuntimeException("Expected an array of StyleSheets.");
            var table = args[index].Table;
            if (table.Length > 1000 || table.Pairs.Any(pair => pair.Key.Type != DataType.Number || pair.Key.Number < 1 || pair.Key.Number > table.Length || Math.Truncate(pair.Key.Number) != pair.Key.Number))
                throw new ScriptRuntimeException("Expected a dense StyleSheet array.");
            var targets = new List<SceneNode>(); var ids = new HashSet<string>();
            for (var i = 1; i <= table.Length; i++)
            {
                if (ReadLiveInstance(table.Get(i)) is not { Type: "StyleSheet" } target || !IsAttached(target)
                    || !ids.Add(target.Id) || StyleReferenceData.WouldCycle(node,target,FindNode))
                    throw new ScriptRuntimeException("Invalid, duplicate or cyclic StyleSheet derivation.");
                targets.Add(target);
            }
            foreach (var child in node.Children.Where(child => child.Type == "StyleDerive").ToArray()) DestroyInstance(child);
            for (var i = 0; i < targets.Count; i++)
            {
                var child = new SceneNode { Type = "StyleDerive", Name = "StyleDerive", StyleReference = new StyleReferenceData { SheetId = targets[i].Id, Priority = i } };
                createdNodes[child.Id] = child;
                instances[child.Id] = CreateInstance(child);
                if (!TrySetParent(child, DynValue.NewTable(instance)))
                {
                    DestroyInstance(child);
                    throw new ScriptRuntimeException("Could not attach StyleDerive.");
                }
            }
            return DynValue.Nil;
        }));
    }
}
