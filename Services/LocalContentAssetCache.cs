using System.IO;
using System.Runtime.CompilerServices;
using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalContentAssetCache
{
    private const int MaxAssetBytes = 16 * 1024 * 1024;
    private const int MaxCacheBytes = 32 * 1024 * 1024;
    private const int MaxEntries = 256;
    private static readonly ConditionalWeakTable<GameProject, Cache> caches = new();

    private sealed record Entry(byte[] Bytes, DateTime WriteTime, long Length, long Sequence);
    private sealed class Cache
    {
        public readonly Dictionary<string, Entry> Entries = new(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, long> Failures = new(StringComparer.OrdinalIgnoreCase);
        public long Sequence;
        public long Bytes;
    }

    private static string Normalize(string key)
    {
        var path = key.Replace('\\', '/').TrimStart('/');
        return path.StartsWith("assets/", StringComparison.OrdinalIgnoreCase) ? path[7..] : path;
    }

    private static (string Key, string? Path) Resolve(GameProject project, string reference)
    {
        var key = "request:" + reference;
        if (reference.Length is 0 or > 1024 || string.IsNullOrWhiteSpace(project.ProjectPath)) return (key, null);
        var normalized = Normalize(reference);
        var asset = project.Assets.FirstOrDefault(item => string.Equals(Normalize(item.RelativePath), normalized, StringComparison.OrdinalIgnoreCase))
            ?? project.Assets.FirstOrDefault(item => string.Equals(item.Name, reference, StringComparison.OrdinalIgnoreCase));
        if (asset is null && Path.IsPathRooted(reference))
        {
            try
            {
                var full = Path.GetFullPath(reference);
                asset = project.Assets.FirstOrDefault(item =>
                {
                    try { return string.Equals(Path.GetFullPath(Path.Combine(project.ProjectPath, NormalizeSeparators(item.RelativePath))), full, StringComparison.OrdinalIgnoreCase); }
                    catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException) { return false; }
                });
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException) { return (key, null); }
        }
        if (asset is null) return (key, null);
        key = "asset:" + Normalize(asset.RelativePath);
        try
        {
            if (!Directory.Exists(Path.Combine(project.ProjectPath, "assets"))) return (key, null);
            return (key, GameProjectStore.GetSafeAssetFilePath(project, NormalizeSeparators(asset.RelativePath)));
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return (key, null); }
    }

    private static string NormalizeSeparators(string path) => path.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);

    private static bool IsCurrent(string path, Entry entry)
    {
        try
        {
            var info = new FileInfo(path);
            return info.Exists && info.Length == entry.Length && info.LastWriteTimeUtc == entry.WriteTime
                && (info.Attributes & FileAttributes.ReparsePoint) == 0;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return false; }
    }

    private static void Remove(Cache cache, string path)
    {
        if (cache.Entries.Remove(path, out var old)) cache.Bytes -= old.Bytes.LongLength;
    }

    private static Entry? Current(Cache cache, string path)
    {
        if (!cache.Entries.TryGetValue(path, out var entry)) return null;
        if (IsCurrent(path, entry)) return entry;
        Remove(cache, path);
        return null;
    }

    public static string Status(GameProject project, string reference)
    {
        var resolved = Resolve(project, reference);
        var cache = caches.GetValue(project, _ => new Cache());
        lock (cache)
        {
            if (resolved.Path is { } path && Current(cache, path) is not null) return "Success";
            return cache.Failures.ContainsKey(resolved.Key) ? "Failure" : "None";
        }
    }

    public static string Preload(GameProject project, string reference) => Preload(project, reference, MaxAssetBytes, out _);

    public static string Preload(GameProject project, string reference, int byteBudget, out int loadedBytes)
    {
        loadedBytes = 0;
        var resolved = Resolve(project, reference);
        var cache = caches.GetValue(project, _ => new Cache());
        lock (cache)
        {
            if (resolved.Path is { } path)
            {
                if (Current(cache, path) is not null)
                {
                    cache.Failures.Remove(resolved.Key);
                    return "Success";
                }
                try
                {
                    var before = new FileInfo(path);
                    var length = before.Length;
                    var timestamp = before.LastWriteTimeUtc;
                    if (length <= 0 || length > MaxAssetBytes || length > byteBudget) return Failed(cache, resolved.Key);
                    using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                    if (file.Length != length) return Failed(cache, resolved.Key);
                    var bytes = new byte[(int)length];
                    file.ReadExactly(bytes);
                    var entry = new Entry(bytes, timestamp, length, ++cache.Sequence);
                    if (!IsCurrent(path, entry)) return Failed(cache, resolved.Key);
                    while (cache.Bytes + length > MaxCacheBytes || cache.Entries.Count >= MaxEntries)
                    {
                        var oldest = cache.Entries.MinBy(pair => pair.Value.Sequence).Key;
                        Remove(cache, oldest);
                    }
                    cache.Entries.Add(path, entry);
                    cache.Bytes += length;
                    loadedBytes = bytes.Length;
                    cache.Failures.Remove(resolved.Key);
                    return "Success";
                }
                catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                {
                    return Failed(cache, resolved.Key);
                }
            }
            return Failed(cache, resolved.Key);
        }
    }

    private static string Failed(Cache cache, string key)
    {
        cache.Failures[key] = ++cache.Sequence;
        if (cache.Failures.Count > MaxEntries) cache.Failures.Remove(cache.Failures.MinBy(pair => pair.Value).Key);
        return "Failure";
    }

    public static Stream? OpenCached(GameProject project, string safePath)
    {
        if (!caches.TryGetValue(project, out var cache)) return null;
        lock (cache)
            return Current(cache, safePath) is { } entry ? new MemoryStream(entry.Bytes, writable: false) : null;
    }
}
