using System.IO;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class AssetImportTransaction
{
    internal static async Task<IReadOnlyList<ProjectAsset>> ImportAsync(GameProject project, IEnumerable<string> sources,
        string assetsRoot, string targetFolder, Func<Task> save)
    {
        var ownedFiles = new List<string>();
        var imported = new List<ProjectAsset>();
        try
        {
            foreach (var source in sources)
            {
                var name = Path.GetFileName(source);
                var destination = Path.Combine(targetFolder, name);
                var suffix = 2;
                while (File.Exists(destination) || Directory.Exists(destination))
                {
                    var extension = Path.GetExtension(name);
                    destination = Path.Combine(targetFolder, $"{Path.GetFileNameWithoutExtension(name)}-{suffix++}{extension}");
                }
                await using (var input = File.OpenRead(source))
                await using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true))
                {
                    ownedFiles.Add(destination);
                    await input.CopyToAsync(output);
                }
                var info = new FileInfo(destination);
                imported.Add(new ProjectAsset
                {
                    Name = info.Name,
                    RelativePath = Path.Combine("assets", Path.GetRelativePath(assetsRoot, destination)),
                    Type = info.Extension.TrimStart('.').ToLowerInvariant(),
                    Size = info.Length
                });
            }
            project.Assets.AddRange(imported);
            await save();
            return imported;
        }
        catch (Exception failure)
        {
            foreach (var asset in imported) project.Assets.Remove(asset);
            var cleanupFailures = new List<Exception>();
            foreach (var path in ownedFiles)
            {
                try { File.Delete(path); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { cleanupFailures.Add(error); }
            }
            if (cleanupFailures.Count != 0)
                throw new AggregateException("Asset import failed and some new files could not be removed.", new[] { failure }.Concat(cleanupFailures));
            throw;
        }
    }
}
