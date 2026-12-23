using System.Globalization;
using System.Text.RegularExpressions;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalLocalizationService(SceneNode node, Table instance)
    {
        instance.Set("GetTranslatorForLocaleAsync", DynValue.NewCallback((_, args) => CreateLocalTranslatorFromArguments(node, instance, args)));
    }

    private DynValue CreateLocalTranslatorFromArguments(SceneNode node, Table instance, CallbackArguments args)
    {
        var index = SearchArgumentIndex(instance, args);
        if (!IsLiveInstance(node, instance) || args.Count != index + 1 || !TryLocalizationLocale(args[index], out var locale))
            throw new ScriptRuntimeException("Expected a live localization source and valid locale ID.");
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
                : node.Children.Where(child => child.Type == "LocalizationTable" && instances.TryGetValue(child.Id, out var current) && IsLiveInstance(child, current))
                    .SelectMany(child => child.LocalizationEntries ?? []);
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
