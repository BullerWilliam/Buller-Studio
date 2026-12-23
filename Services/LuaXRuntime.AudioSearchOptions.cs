using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallAudioSearchEnums(Table enums)
    {
        foreach (var (name, values) in new[] { ("AudioSubType", AudioSearchOptionsData.AudioSubTypes), ("AudioSortType", AudioSearchOptionsData.SortTypes) })
        {
            var table = new Table(script);
            foreach (var value in values) table.Set(value, DynValue.NewString(value));
            enums.Set(name, DynValue.NewTable(table));
        }
    }

    private static string? AudioSearchProperty(SceneNode node, string name) =>
        node.Type == "AudioSearchParams" ? AudioSearchOptionsData.CanonicalProperty(name) : null;

    private static DynValue GetAudioSearchProperty(SceneNode node, string name)
    {
        var data = node.AudioSearchOptions ?? new AudioSearchOptionsData();
        if (data.GetText(name) is { } text) return DynValue.NewString(text);
        if (data.GetNumber(name) is { } number) return DynValue.NewNumber(number);
        return DynValue.Nil;
    }

    private DynValue SetAudioSearchProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var before = GetAudioSearchProperty(node, name);
        if (before.Type != value.Type) throw new ScriptRuntimeException("AudioSearchParams property has the wrong type.");
        var data = node.AudioSearchOptions ?? new AudioSearchOptionsData();
        var valid = value.Type == DataType.String ? data.TrySetText(name, value.String) : data.TrySetNumber(name, value.Number);
        if (!valid) throw new ScriptRuntimeException("AudioSearchParams property value is invalid.");
        node.AudioSearchOptions = data;
        var after = GetAudioSearchProperty(node, name);
        if (before.Type == DataType.String ? before.String != after.String : before.Number != after.Number)
            NotifyPropertyChanged(node, name, after);
        return DynValue.Nil;
    }
}
