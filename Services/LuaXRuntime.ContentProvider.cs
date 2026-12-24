using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Table CreateLocalContentProvider()
    {
        var service = new Table(script);
        runtimeTypeTags.Add(service, new LuaXTypeTag("ContentProvider"));
        service.Set("Name", DynValue.NewString("ContentProvider"));
        service.Set("ClassName", DynValue.NewString("ContentProvider"));
        service.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.String && args[i].String is "Object" or "Instance" or "ContentProvider");
        }));
        service.Set("GetAssetFetchStatus", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != i + 1 || args[i].Type != DataType.String || args[i].String.Length > 1024)
                throw new ScriptRuntimeException("GetAssetFetchStatus expects a content reference.");
            var status = LocalContentAssetCache.Status(project, args[i].String);
            RefreshContentWatches();
            return DynValue.NewString(status);
        }));
        InstallContentProviderSignals(service);
        var validate = DynValue.NewCallback((_, args) =>
        {
            if (args.Count < 1 || args[0].Type != DataType.Table || runtimeTypeTags.TryGetValue(args[0].Table, out var ignoredTag)
                || args.Count > 1 && !args[1].IsNil() && args[1].Type != DataType.Function)
                throw new ScriptRuntimeException("PreloadAsync expects an asset list and optional callback.");
            var list = args[0].Table;
            var count = list.Pairs.Count();
            if (count > 64 || list.Pairs.Any(pair => pair.Key.Type != DataType.Number || pair.Key.Number < 1
                || pair.Key.Number > count || pair.Key.Number != Math.Truncate(pair.Key.Number)))
                throw new ScriptRuntimeException("PreloadAsync expects a dense array of at most 64 assets.");
            var snapshot = new Table(script);
            int next = 1;
            for (int n = 1; n <= count; n++)
            {
                var item = list.Get(n);
                string reference;
                if (item.Type == DataType.String) reference = item.String;
                else if (ReadLiveInstance(item) is { } node)
                {
                    reference = node.Type switch
                    {
                        "ImageLabel" or "ImageButton" => ReadPendingAnimationString(node, "Image", node.Asset),
                        "Decal" or "Texture" or "ParticleEmitter" or "Trail" => ReadPendingAnimationString(node, "Texture", node.Texture),
                        "Sound" => ReadPendingAnimationString(node, "SoundId", node.Asset),
                        "VideoFrame" => ReadPendingAnimationString(node, "Video", node.Video),
                        _ => throw new ScriptRuntimeException("Local PreloadAsync supports strings and selected image, texture, sound or video instances.")
                    };
                    if (reference.Length == 0) continue;
                }
                else throw new ScriptRuntimeException("PreloadAsync asset list contains an invalid entry.");
                if (reference.Length is 0 or > 1024) throw new ScriptRuntimeException("Invalid local content reference.");
                snapshot.Set(next++, DynValue.NewString(reference));
            }
            return DynValue.NewTable(snapshot);
        });
        var fetch = DynValue.NewCallback((_, args) =>
        {
            var reference = args[0].String;
            RefreshContentWatches();
            var status = LocalContentAssetCache.Preload(project, reference, (int)args[1].Number, out var loaded);
            RefreshContentWatches();
            if (status == "Failure")
            {
                QueueContentEvent(ContentFailureKey, reference);
                DrainContentEvents();
            }
            return DynValue.NewTuple(DynValue.NewString(status), DynValue.NewNumber(loaded));
        });
        var factory = script.DoString("""
            return function(service, validate, fetch)
                return function(a, b, c)
                    local list, callback
                    if a == service then list, callback = b, c else list, callback = a, b end
                    local assets = validate(list, callback)
                    local remaining = 67108864
                    for i = 1, #assets do
                        local reference = assets[i]
                        local status, loaded = fetch(reference, remaining)
                        remaining = remaining - loaded
                        if callback ~= nil then callback(reference, status) end
                    end
                end
            end
            """);
        service.Set("PreloadAsync", script.Call(factory, DynValue.NewTable(service), validate, fetch));
        service.ReadOnly = true;
        return service;
    }
}
