using System.Runtime.CompilerServices;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record UriContent(string Uri);
    private readonly ConditionalWeakTable<Table, UriContent> uriContents = new();
    private Table? uriContentMetatable;

    private void InstallContentSourceType(Table enums)
    {
        var table = new Table(script);
        foreach (var name in new[] { "None", "Uri", "Object", "Opaque" }) table.Set(name, DynValue.NewString(name));
        enums.Set("ContentSourceType", DynValue.NewTable(table));
    }

    private void InstallUriContent()
    {
        var constructors = new Table(script);
        constructors.Set("none", MakeUriContent(string.Empty));
        constructors.Set("fromAssetId", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 1 || args[0].Type != DataType.Number || !CharacterMeshData.IsAssetId(args[0].Number))
                throw new ScriptRuntimeException("Expected an exact nonnegative asset ID.");
            return MakeUriContent(CharacterMeshData.AssetUri((long)args[0].Number));
        }));
        constructors.Set("fromUri", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 1 || args[0].Type != DataType.String || !CharacterMeshData.IsUri(args[0].String))
                throw new ScriptRuntimeException("Expected a valid asset URI.");
            return MakeUriContent(args[0].String);
        }));
        script.Globals.Set("Content", DynValue.NewTable(constructors));
    }

    private DynValue MakeUriContent(string uri)
    {
        if (uriContentMetatable is null)
        {
            uriContentMetatable = new Table(script);
            uriContentMetatable.Set("__index", DynValue.NewCallback((_, args) =>
            {
                if (args.Count != 2 || args[0].Type != DataType.Table || args[1].Type != DataType.String || !uriContents.TryGetValue(args[0].Table, out var value)) return DynValue.Nil;
                return args[1].String switch
                {
                    "SourceType" => DynValue.NewString(value.Uri.Length == 0 ? "None" : "Uri"),
                    "Uri" when value.Uri.Length != 0 => DynValue.NewString(value.Uri),
                    _ => DynValue.Nil
                };
            }));
            uriContentMetatable.Set("__newindex", DynValue.NewCallback((_, _) => throw new ScriptRuntimeException("Content values are immutable.")));
            uriContentMetatable.Set("__eq", DynValue.NewCallback((_, args) => DynValue.NewBoolean(args.Count == 2 && args[0].Type == DataType.Table && args[1].Type == DataType.Table && uriContents.TryGetValue(args[0].Table, out var left) && uriContents.TryGetValue(args[1].Table, out var right) && left == right)));
        }
        var table = new Table(script) { MetaTable = uriContentMetatable };
        uriContents.Add(table, new UriContent(uri));
        runtimeTypeTags.Add(table, new LuaXTypeTag("Content"));
        return DynValue.NewTable(table);
    }

    private static string? CharacterMeshProperty(SceneNode node, string name) =>
        node.Type == "CharacterMesh" ? CharacterMeshData.Properties.FirstOrDefault(p => p.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue GetCharacterMeshProperty(SceneNode node, string name)
    {
        var data = node.CharacterMesh ?? new CharacterMeshData();
        if (name == "BodyPart") return DynValue.NewString(data.BodyPart);
        if (CharacterMeshData.IdProperties.Contains(name)) return DynValue.NewNumber(CharacterMeshData.AssetId(data.GetUri(name)));
        return MakeUriContent(data.GetUri(name));
    }

    private DynValue SetCharacterMeshProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.CharacterMesh ?? new CharacterMeshData();
        if (name == "BodyPart")
        {
            if (value.Type != DataType.String || !AvatarDescriptionPartData.BodyParts.Contains(value.String))
                throw new ScriptRuntimeException("Expected a BodyPart enum.");
            if (data.BodyPart == value.String) return DynValue.Nil;
            data.BodyPart = value.String;
            node.CharacterMesh = data;
            NotifyPropertyChanged(node, name, value);
            return DynValue.Nil;
        }
        string uri;
        if (CharacterMeshData.IdProperties.Contains(name))
        {
            if (value.Type != DataType.Number || !CharacterMeshData.IsAssetId(value.Number))
                throw new ScriptRuntimeException("Expected an exact nonnegative asset ID.");
            uri = CharacterMeshData.AssetUri((long)value.Number);
        }
        else
        {
            if (value.Type != DataType.Table || !uriContents.TryGetValue(value.Table, out var content))
                throw new ScriptRuntimeException("Expected URI or empty Content.");
            uri = content.Uri;
        }
        var previous = data.GetUri(name);
        if (previous == uri) return DynValue.Nil;
        data.SetUri(name, uri);
        node.CharacterMesh = data;
        var index = Array.IndexOf(CharacterMeshData.IdProperties, name);
        if (index < 0) index = Array.IndexOf(CharacterMeshData.ContentProperties, name);
        var id = CharacterMeshData.IdProperties[index];
        var contentName = CharacterMeshData.ContentProperties[index];
        if (CharacterMeshData.AssetId(previous) != CharacterMeshData.AssetId(uri))
            NotifyPropertyChanged(node, id, GetCharacterMeshProperty(node, id));
        NotifyPropertyChanged(node, contentName, GetCharacterMeshProperty(node, contentName));
        return DynValue.Nil;
    }
}
