using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalizationEntryEdits(SceneNode node, Table instance)
    {
        int Arguments(CallbackArguments args, int count, string method)
        {
            var index = SearchArgumentIndex(instance, args);
            if (args.Count != index + count || Enumerable.Range(index, count).Any(i => args[i].Type != DataType.String))
                throw new ScriptRuntimeException($"{method} expects {count} string arguments.");
            return index;
        }

        LocalizationEntryData? Find(string key, string source, string context)
        {
            var entries = node.LocalizationEntries ?? [];
            if (key.Length > 0) return entries.FirstOrDefault(entry => entry.Key == key);
            if (source.Length == 0) return null;
            var matches = entries.Where(entry => entry.Source == source && entry.Context == context).Take(2).ToArray();
            if (matches.Length > 1) throw new ScriptRuntimeException("Ambiguous localization entry source/context; use a unique key.");
            return matches.FirstOrDefault();
        }

        instance.Set("RemoveEntry", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var index = Arguments(args, 3, "RemoveEntry");
            var entry = Find(args[index].String, args[index + 1].String, args[index + 2].String);
            if (entry is not null) node.LocalizationEntries?.Remove(entry);
            return DynValue.Nil;
        }));
        instance.Set("RemoveEntryValue", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var index = Arguments(args, 4, "RemoveEntryValue");
            if (!TryLocalizationLocale(args[index + 3], out var locale))
                throw new ScriptRuntimeException("RemoveEntryValue expects a valid locale ID.");
            var entry = Find(args[index].String, args[index + 1].String, args[index + 2].String);
            entry?.Values.Remove(locale);
            return DynValue.Nil;
        }));
        instance.Set("SetEntryExample", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var index = Arguments(args, 4, "SetEntryExample");
            var key = args[index].String;
            var source = args[index + 1].String;
            var context = args[index + 2].String;
            var example = args[index + 3].String;
            var entry = Find(key, source, context);
            if (entry is not null)
            {
                entry.Example = example;
                return DynValue.Nil;
            }
            if (key.Length == 0 && source.Length == 0)
                throw new ScriptRuntimeException("Localization entries need a key or nonempty source.");
            if ((node.LocalizationEntries?.Count ?? 0) >= 10000)
                throw new ScriptRuntimeException("Localization entry limit reached.");
            (node.LocalizationEntries ??= []).Add(new LocalizationEntryData { Key = key, Source = source, Context = context, Example = example });
            return DynValue.Nil;
        }));
    }
}
