using System.Globalization;
using System.Text.RegularExpressions;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly string localSystemLocaleId = CaptureLocalSystemLocale();

    private static string CaptureLocalSystemLocale() =>
        TryLocalizationLocale(DynValue.NewString(CultureInfo.CurrentUICulture.Name), out var locale) ? locale : "en-us";

    private static bool IsLocalServiceLocaleProperty(SceneNode node,string name) =>
        node.Type=="LocalizationService" && name.ToLowerInvariant() is "robloxlocaleid" or "systemlocaleid";

    private DynValue GetLocalServiceLocaleProperty(string name) =>
        DynValue.NewString(name.Equals("SystemLocaleId",StringComparison.OrdinalIgnoreCase) ? localSystemLocaleId : "en-us");

    private bool IsKnownLocalePlayer(SceneNode node) =>
        node.Type=="Player" && ReferenceEquals(GetLocalPlayerNode(),node) && instances.ContainsKey(node.Id);

    private void InstallLocalLocalizationService(SceneNode node, Table instance)
    {
        instance.Set("GetTranslatorForLocaleAsync", DynValue.NewCallback((_, args) => CreateLocalTranslatorFromArguments(node, instance, args)));
        instance.Set("GetTranslatorForPlayerAsync", DynValue.NewCallback((_,args)=>
        {
            var index=SearchArgumentIndex(instance,args);
            if(!IsLiveInstance(node,instance) || args.Count!=index+1 || ReadLiveInstance(args[index]) is not { } player ||
                !IsKnownLocalePlayer(player))
                throw new ScriptRuntimeException("GetTranslatorForPlayerAsync requires the connected local player with a known local locale.");
            return CreateLocalTranslator(node,instance,localSystemLocaleId);
        }));
        instance.Set("GetTableEntries", DynValue.NewCallback((_, args) =>
        {
            var index = SearchArgumentIndex(instance, args);
            if (!IsLiveInstance(node, instance) || args.Count > index + 1)
                throw new ScriptRuntimeException("GetTableEntries expects an optional live Instance context.");
            if (args.Count == index + 1 && !args[index].IsNil() && !IsLocalLocalizationContext(args[index]))
                throw new ScriptRuntimeException("GetTableEntries expects an optional live Instance context.");
            var result = new Table(script);
            var position = 1;
            foreach (var table in LocalServiceLocalizationTables(node))
                result.Set(position++, DynValue.NewTable(CreateLocalizationEntriesSnapshot(table)));
            return DynValue.NewTable(result);
        }));
    }

    private bool IsLocalLocalizationContext(DynValue value) => ReadLiveInstance(value) is not null
        || value.Type == DataType.Table && (ReferenceEquals(value.Table, dataModelTable) || dataModelRootInstances?.Contains(value.Table) == true);

    private IEnumerable<SceneNode> LocalServiceLocalizationTables(SceneNode node) =>
        node.Children.Where(child => child.Type == "LocalizationTable" && instances.TryGetValue(child.Id, out var current) && IsLiveInstance(child, current));

    private Table CreateLocalizationEntriesSnapshot(SceneNode node)
    {
        var result = new Table(script);
        var position = 1;
        foreach (var entry in node.LocalizationEntries ?? [])
        {
            var value = new Table(script);
            value.Set("Key", DynValue.NewString(entry.Key));
            value.Set("Source", DynValue.NewString(entry.Source));
            value.Set("Context", DynValue.NewString(entry.Context));
            value.Set("Example", DynValue.NewString(entry.Example));
            var translations = new Table(script);
            foreach (var (locale, text) in entry.Values)
                translations.Set(locale, DynValue.NewString(text));
            value.Set("Values", DynValue.NewTable(translations));
            result.Set(position++, DynValue.NewTable(value));
        }
        return result;
    }

    private DynValue CreateLocalTranslatorFromArguments(SceneNode node, Table instance, CallbackArguments args)
    {
        var index = SearchArgumentIndex(instance, args);
        if (!IsLiveInstance(node, instance) || args.Count != index + 1 || !TryLocalizationLocale(args[index], out var locale))
            throw new ScriptRuntimeException("Expected a live localization source and valid locale ID.");
        return CreateLocalTranslator(node,instance,locale);
    }

    private DynValue CreateLocalTranslator(SceneNode node,Table instance,string locale)
    {
        var translator = new Table(script);
        runtimeTypeTags.Add(translator, new LuaXTypeTag("Translator"));
        translator.Set("Name", DynValue.NewString("Translator"));
        translator.Set("ClassName", DynValue.NewString("Translator"));
        translator.Set("LocaleId", DynValue.NewString(locale));
        translator.Set("IsA", DynValue.NewCallback((_, a) =>
        {
            var i = SearchArgumentIndex(translator, a);
            return DynValue.NewBoolean(a.Count == i + 1 && a[i].Type == DataType.String && a[i].String is "Translator" or "Instance");
        }));
        IEnumerable<LocalizationEntryData> Entries()
        {
            if (!IsLiveInstance(node, instance)) throw new ScriptRuntimeException("Localization source is no longer live.");
            return node.Type == "LocalizationTable"
                ? node.LocalizationEntries ?? []
                : LocalServiceLocalizationTables(node).SelectMany(child => child.LocalizationEntries ?? []);
        }
        string Text(LocalizationEntryData entry) => entry.Values.TryGetValue(locale, out var text) ? text : entry.Source;
        translator.Set("FormatByKey", DynValue.NewCallback((_, a) =>
        {
            var i = SearchArgumentIndex(translator, a);
            if (a.Count < i + 1 || a.Count > i + 2 || a[i].Type != DataType.String || string.IsNullOrEmpty(a[i].String)
                || (a.Count == i + 2 && a[i + 1].Type != DataType.Table))
                throw new ScriptRuntimeException("FormatByKey expects a key and optional argument table.");
            var entry = Entries().FirstOrDefault(candidate => candidate.Key == a[i].String)
                ?? throw new ScriptRuntimeException("Localization key was not found.");
            var format = a.Count == i + 2 ? a[i + 1].Table : null;
            return DynValue.NewString(Regex.Replace(Text(entry), @"\{([A-Za-z0-9_]+)\}", match =>
            {
                var key = match.Groups[1].Value;
                var value = format?.Get(key) ?? DynValue.Nil;
                if (value.IsNil() && format is not null && int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var position))
                    value = format.Get(position);
                return value.Type switch
                {
                    DataType.String => value.String,
                    DataType.Boolean => value.Boolean ? "true" : "false",
                    DataType.Number when double.IsFinite(value.Number) => value.Number.ToString(CultureInfo.InvariantCulture),
                    _ => throw new ScriptRuntimeException("Missing or unsupported localization argument: " + key)
                };
            }));
        }));
        translator.Set("Translate", DynValue.NewCallback((_, a) =>
        {
            var i = SearchArgumentIndex(translator, a);
            if (a.Count != i + 2 || ReadLiveInstance(a[i]) is not { } context || a[i + 1].Type != DataType.String)
                throw new ScriptRuntimeException("Translate expects an instance context and source text.");
            var source = a[i + 1].String;
            var contextName = InstanceAncestry.FullName(context, FindParentNode, item => ReadPendingAnimationString(item, "Name", item.Name));
            var candidates = Entries().Where(entry => entry.Source == source).ToArray();
            var entry = candidates.FirstOrDefault(candidate => candidate.Context == contextName)
                ?? candidates.FirstOrDefault(candidate => candidate.Context.Length == 0);
            return DynValue.NewString(entry is null ? source : Text(entry));
        }));
        translator.ReadOnly = true;
        return DynValue.NewTable(translator);
    }
}
