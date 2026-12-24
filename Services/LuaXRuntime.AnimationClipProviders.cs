using System.Text.Json;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const string LocalAnimationIdPrefix = "buller-animation://";
    private const string LocalActiveAnimationIdPrefix = "active://";
    private static bool IsLocalAnimationIdentifier(string id) => id.StartsWith(LocalAnimationIdPrefix, StringComparison.Ordinal)
        || id.StartsWith(LocalActiveAnimationIdPrefix, StringComparison.Ordinal);
    private sealed record RegisteredLocalAnimation(SceneNode Snapshot, AnimationClip? Clip, int Nodes, int Bytes);
    private readonly Dictionary<string, RegisteredLocalAnimation> registeredLocalAnimations = new(StringComparer.Ordinal);

    private Table CreateLocalAnimationProvider(bool legacy)
    {
        var type = legacy ? "KeyframeSequenceProvider" : "AnimationClipProvider";
        var provider = new Table(script);
        runtimeTypeTags.Add(provider, new LuaXTypeTag(type));
        provider.Set("Name", DynValue.NewString(type));
        provider.Set("ClassName", DynValue.NewString(type));
        provider.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(provider, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.String
                && (args[i].String == type || args[i].String is "Object" or "Instance"));
        }));
        DynValue Register(CallbackArguments args, bool active)
        {
            var i = GetServiceMethodArgumentIndex(provider, args);
            if (args.Count != i + 1 || ReadLiveInstance(args[i]) is not { Type: "KeyframeSequence" } sequence)
                throw new ScriptRuntimeException("The local animation provider supports live KeyframeSequence instances only.");
            SynchronizeInstances();
            if (!IsLiveInstance(sequence, args[i].Table))
                throw new ScriptRuntimeException("The animation source is no longer live.");
            int nodes = ValidateLocalKeyframeTree(sequence);
            int bytes = LocalKeyframeSnapshotSize(sequence);
            if (registeredLocalAnimations.Count >= 128 || registeredLocalAnimations.Values.Sum(entry => entry.Nodes) + nodes > 4096
                || registeredLocalAnimations.Values.Sum(entry => (long)entry.Bytes) + bytes > 16 * 1024 * 1024)
                throw new ScriptRuntimeException("The local temporary animation registry is full.");
            var snapshot = GameProjectStore.CloneSubtree(sequence, out var ignoredIds, respectArchivable: false)
                ?? throw new ScriptRuntimeException("The animation could not be copied.");
            var clip = TryBuildAnimationClip(snapshot, out var built) ? built : null;
            var id = (active ? LocalActiveAnimationIdPrefix + "buller-local-" : LocalAnimationIdPrefix) + Guid.NewGuid().ToString("N");
            registeredLocalAnimations.Add(id, new RegisteredLocalAnimation(snapshot, clip, nodes, bytes));
            return DynValue.NewString(id);
        }
        provider.Set(legacy ? "RegisterKeyframeSequence" : "RegisterAnimationClip", DynValue.NewCallback((_, args) => Register(args, false)));
        provider.Set(legacy ? "RegisterActiveKeyframeSequence" : "RegisterActiveAnimationClip", DynValue.NewCallback((_, args) => Register(args, true)));
        provider.Set(legacy ? "GetKeyframeSequenceAsync" : "GetAnimationClipAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(provider, args);
            if (args.Count != i + 1 || args[i].Type != DataType.String || string.IsNullOrEmpty(args[i].String))
                throw new ScriptRuntimeException("Expected a local animation ID or KeyframeSequence name.");
            var id = args[i].String;
            SceneNode source;
            if (registeredLocalAnimations.TryGetValue(id, out var entry)) source = entry.Snapshot;
            else
            {
                if (IsLocalAnimationIdentifier(id))
                    throw new ScriptRuntimeException("The temporary local animation was not found.");
                SynchronizeInstances();
                source = KnownNodes().FirstOrDefault(node => node.Type == "KeyframeSequence" && instances.ContainsKey(node.Id)
                    && (node.Id == id || node.Name == id))
                    ?? throw new ScriptRuntimeException("The local animation was not found; Roblox asset downloads are not supported.");
                ValidateLocalKeyframeTree(source);
                LocalKeyframeSnapshotSize(source);
            }
            return MakeDetachedLocalKeyframeCopy(source);
        }));
        if (!legacy) InstallLocalAnimatedImageQueries(provider);
        provider.ReadOnly = true;
        return provider;
    }

    private static int ValidateLocalKeyframeTree(SceneNode sequence)
    {
        var stack = new Stack<(SceneNode Node, int Depth)>();
        stack.Push((sequence, 0));
        int count = 0;
        while (stack.Count > 0)
        {
            var (node, depth) = stack.Pop();
            if (++count > 2048 || depth > 24)
                throw new ScriptRuntimeException("The local KeyframeSequence is too large or deeply nested.");
            foreach (var child in node.Children)
            {
                bool valid = node.Type switch
                {
                    "KeyframeSequence" => child.Type == "Keyframe",
                    "Keyframe" => child.Type is "Pose" or "NumberPose" or "KeyframeMarker",
                    "Pose" => child.Type is "Pose" or "NumberPose",
                    _ => false
                };
                if (!valid) throw new ScriptRuntimeException("Invalid local KeyframeSequence hierarchy.");
                stack.Push((child, depth + 1));
            }
        }
        return count;
    }

    private static int LocalKeyframeSnapshotSize(SceneNode sequence)
    {
        try
        {
            var length = JsonSerializer.SerializeToUtf8Bytes(sequence, GameProjectStore.JsonOptions).Length;
            if (length > 4 * 1024 * 1024) throw new ScriptRuntimeException("The local KeyframeSequence exceeds the 4 MiB snapshot limit.");
            return length;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new ScriptRuntimeException("The local KeyframeSequence cannot be serialized.");
        }
    }

    private DynValue MakeDetachedLocalKeyframeCopy(SceneNode source)
    {
        var clone = GameProjectStore.CloneSubtree(source, out _, respectArchivable: false)
            ?? throw new ScriptRuntimeException("The local animation could not be copied.");
        var nodes = new[] { clone }.Concat(GameProjectStore.Flatten(clone.Children)).ToArray();
        foreach (var node in nodes) createdNodes[node.Id] = node;
        foreach (var node in nodes) instances[node.Id] = CreateInstance(node);
        foreach (var node in nodes)
        {
            var parent = FindParentNode(node);
            instances[node.Id].Set("Parent", parent is not null ? DynValue.NewTable(instances[parent.Id]) : DynValue.Nil);
            RefreshParentChildren(node);
        }
        return DynValue.NewTable(instances[clone.Id]);
    }

    private bool TryGetRegisteredLocalClip(string id, out AnimationClip clip)
    {
        if (registeredLocalAnimations.TryGetValue(id, out var entry) && entry.Clip is { } registered)
        {
            clip = registered;
            return true;
        }
        clip = new AnimationClip(0, false, []);
        return false;
    }
}
