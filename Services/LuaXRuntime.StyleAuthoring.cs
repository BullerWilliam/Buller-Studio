using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] StyleBaseMethods = ["GetStyleRules", "InsertStyleRule", "SetStyleRules", "StyleRulesChanged"];
    private static readonly string[] StyleRuleMethods = ["GetProperty", "SetProperty", "GetProperties", "SetProperties"];
    private static string? StyleRuleProperty(SceneNode node, string name) =>
        node.Type == "StyleRule" ? new[] { "Selector", "Priority" }.FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue GetStyleRuleProperty(SceneNode node, string name)
    {
        var data = node.StyleRule ?? new StyleRuleData();
        return name == "Priority" ? DynValue.NewNumber(data.Priority) : DynValue.NewString(data.Selector);
    }

    private DynValue SetStyleRuleProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.StyleRule ?? new StyleRuleData();
        if (name == "Selector" && value.Type == DataType.String)
        {
            if (data.Selector == value.String) return DynValue.Nil;
            data.Selector = value.String;
        }
        else if (name == "Priority" && value.Type == DataType.Number && double.IsFinite(value.Number) && value.Number >= int.MinValue && value.Number <= int.MaxValue && Math.Truncate(value.Number) == value.Number)
        {
            if (data.Priority == (int)value.Number) return DynValue.Nil;
            data.Priority = (int)value.Number;
        }
        else throw new ScriptRuntimeException("Invalid style rule property.");
        node.StyleRule = data;
        NotifyPropertyChanged(node, name, GetStyleRuleProperty(node, name));
        return DynValue.Nil;
    }

    private DynValue StyleDeclarationValue(SceneAttributeValue value) => value.Type == "Color3" && value.Components is { Length: 3 } color
        ? CreateColor(color[0], color[1], color[2]) : AttributeValueToLua(value);

    private bool ReadStyleDeclaration(string name, DynValue value, out SceneAttributeValue? data)
    {
        data = null;
        if (!StyleRuleData.PropertyTypes.TryGetValue(name, out var type)) return false;
        if (value.IsNil()) return true;
        if (value.Type == DataType.String && value.String.StartsWith('$') && value.String.Length > 1)
        { data = new SceneAttributeValue { Type = "String", StringValue = value.String }; return true; }
        if (type == "Color3" && TryReadContrastColor(value, out var color))
        { data = new SceneAttributeValue { Type = "Color3", Components = color }; return true; }
        if (!TryReadAttributeValue(value, out var attribute) || attribute.Type != type) return false;
        data = attribute; return true;
    }

    private void InstallStyleAuthoring(SceneNode node, Table instance)
    {
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var i = args.Count > 0 && args[0].Type == DataType.Table && ReferenceEquals(args[0].Table, signal) ? 1 : 0;
            return args.Count == i + 1 && args[i].Type == DataType.Function && IsLiveInstance(node, instance)
                ? ConnectScriptCallback(propertyChangedSignalCallbacks, $"{node.Id}::property::StyleRulesChanged", args[i], "StyleRulesChanged") : DynValue.Nil;
        }));
        instance.Set("StyleRulesChanged", DynValue.NewTable(signal));
        var parentValue = DynValue.NewTable(instance);
        bool CanInsert(SceneNode rule) => rule.Type == "StyleRule" && (IsAttached(node) ? GameProjectStore.CanParentNode(project, rule, node) : GameProjectStore.CanParentDetachedNode(rule, node));
        SceneNode ReadStyleRule(DynValue value)
        {
            if (ReadLiveInstance(value) is not { Type: "StyleRule" } rule || !CanInsert(rule)) throw new ScriptRuntimeException("Expected a live StyleRule compatible with this parent.");
            return rule;
        }
        instance.Set("GetStyleRules", DynValue.NewCallback((_, _) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var result = new Table(script); var index = 1;
            foreach (var child in node.Children.Where(child => child.Type == "StyleRule").OrderBy(child => child.StyleRule?.Priority ?? 0))
                if (instances.TryGetValue(child.Id, out var childInstance)) result.Set(index++, DynValue.NewTable(childInstance));
            return DynValue.NewTable(result);
        }));
        instance.Set("InsertStyleRule", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var index = GetInstanceMethodArgumentIndex(node, args);
            var count = args.Count - index;
            if (count is < 1 or > 2) throw new ScriptRuntimeException("InsertStyleRule expects a rule and optional priority.");
            var child = ReadStyleRule(args[index]);
            int priority;
            if (count == 2 && !args[index + 1].IsNil())
            {
                var value = args[index + 1];
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number < int.MinValue || value.Number > int.MaxValue || Math.Truncate(value.Number) != value.Number)
                    throw new ScriptRuntimeException("Invalid StyleRule priority.");
                priority = (int)value.Number;
            }
            else
            {
                var highest = node.Children.Where(rule => rule.Type == "StyleRule" && rule.Id != child.Id).Select(rule => rule.StyleRule?.Priority ?? 0).DefaultIfEmpty(-1).Max();
                if (highest == int.MaxValue) throw new ScriptRuntimeException("StyleRule priority overflow.");
                priority = highest + 1;
            }
            if (!TrySetParent(child, parentValue)) throw new ScriptRuntimeException("Could not insert StyleRule.");
            SetStyleRuleProperty(child, "Priority", DynValue.NewNumber(priority));
            FirePropertyChangedSignal(node, "StyleRulesChanged");
            return DynValue.Nil;
        }));
        instance.Set("SetStyleRules", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + 1 || args[index].Type != DataType.Table) throw new ScriptRuntimeException("Expected an array of StyleRules.");
            var table = args[index].Table;
            if (table.Length > 10000 || table.Pairs.Any(pair => pair.Key.Type != DataType.Number || pair.Key.Number < 1 || pair.Key.Number > table.Length || Math.Truncate(pair.Key.Number) != pair.Key.Number))
                throw new ScriptRuntimeException("Expected a dense StyleRule array.");
            var rules = new List<SceneNode>(); var ids = new HashSet<string>();
            for (var i = 1; i <= table.Length; i++)
            {
                var child = ReadStyleRule(table.Get(i));
                if (!ids.Add(child.Id)) throw new ScriptRuntimeException("Duplicate StyleRule.");
                rules.Add(child);
            }
            foreach (var child in node.Children.Where(child => child.Type == "StyleRule" && !ids.Contains(child.Id)).ToArray())
                TrySetParent(child, DynValue.Nil);
            for (var i = 0; i < rules.Count; i++)
            {
                if (!TrySetParent(rules[i], parentValue)) throw new ScriptRuntimeException("Could not insert StyleRule.");
                SetStyleRuleProperty(rules[i], "Priority", DynValue.NewNumber(i));
            }
            FirePropertyChangedSignal(node, "StyleRulesChanged");
            return DynValue.Nil;
        }));
        if (node.Type != "StyleRule") return;
        instance.Set("GetProperty", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (!IsLiveInstance(node, instance) || args.Count != index + 1 || args[index].Type != DataType.String) return DynValue.Nil;
            return node.StyleRule?.Declarations.TryGetValue(args[index].String, out var value) == true ? StyleDeclarationValue(value) : DynValue.Nil;
        }));
        instance.Set("GetProperties", DynValue.NewCallback((_, _) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var result = new Table(script);
            if (node.StyleRule is { } data)
                foreach (var (key, value) in data.Declarations) result.Set(key, StyleDeclarationValue(value));
            return DynValue.NewTable(result);
        }));
        instance.Set("SetProperty", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (!IsLiveInstance(node, instance) || args.Count != index + 2 || args[index].Type != DataType.String) return DynValue.Nil;
            var key = args[index].String;
            if (!ReadStyleDeclaration(key, args[index + 1], out var value)) return DynValue.Nil;
            var data = node.StyleRule ??= new StyleRuleData();
            if (value is null) data.Declarations.Remove(key); else data.Declarations[key] = value;
            return DynValue.Nil;
        }));
        instance.Set("SetProperties", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (!IsLiveInstance(node, instance) || args.Count != index + 1 || args[index].Type != DataType.Table) throw new ScriptRuntimeException("Expected a property dictionary.");
            var changes = new Dictionary<string, SceneAttributeValue?>();
            foreach (var pair in args[index].Table.Pairs)
            {
                if (pair.Key.Type != DataType.String || changes.Count >= 10000) throw new ScriptRuntimeException("Expected property-name keys.");
                if (ReadStyleDeclaration(pair.Key.String, pair.Value, out var value)) changes[pair.Key.String] = value;
            }
            var data = node.StyleRule ??= new StyleRuleData();
            foreach (var (key, value) in changes)
                if (value is null) data.Declarations.Remove(key); else data.Declarations[key] = value;
            return DynValue.Nil;
        }));
    }
}
