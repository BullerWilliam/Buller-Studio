using BullerStudio.Services;
using BullerStudio.Models;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
var root = Path.Combine(Path.GetTempPath(), "BullerImport-" + Guid.NewGuid().ToString("N"));
var assets = Path.Combine(root, "assets");
var source = Path.Combine(root, "source");
Directory.CreateDirectory(assets);
Directory.CreateDirectory(source);
try
{
    var original = Path.Combine(assets, "image.png");
    var first = Path.Combine(source, "image.png");
    var second = Path.Combine(source, "other.png");
    var unrelated = Path.Combine(assets, "unrelated.png");
    await File.WriteAllTextAsync(original, "original");
    await File.WriteAllTextAsync(unrelated, "unrelated");
    await File.WriteAllTextAsync(first, "new one");
    await File.WriteAllTextAsync(second, "new two");
    var existing = new ProjectAsset { Name = "image.png", RelativePath = Path.Combine("assets", "image.png") };
    var project = new GameProject { Assets = [existing] };
    var saved = 0;
    async Task ImportFailure(IEnumerable<string> paths, Func<Task> save)
    {
        try
        {
            await AssetImportTransaction.ImportAsync(project, paths, assets, assets, save);
            throw new Exception("Import unexpectedly succeeded");
        }
        catch (IOException) { }
        Check(project.Assets.SequenceEqual(new[] { existing }), "Partial asset metadata persisted");
        Check(Directory.GetFiles(assets).Length == 2, "Temporary or partial files leaked");
        Check(await File.ReadAllTextAsync(original) == "original" &&
            await File.ReadAllTextAsync(unrelated) == "unrelated", "Existing files changed");
    }
    await ImportFailure(new[] { first, Path.Combine(source, "missing.png") }, () => { saved++; return Task.CompletedTask; });
    Check(saved == 0, "Saved incomplete import");
    await ImportFailure(new[] { first, second }, () => throw new IOException("Synthetic save failure"));
    var imported = await AssetImportTransaction.ImportAsync(project, new[] { first, second, first }, assets, assets,
        () => { saved++; Check(project.Assets.Count == 4, "Save called before all metadata was staged"); return Task.CompletedTask; });
    Check(saved == 1 && project.Assets.Count == 4, "Successful import did not commit exactly once");
    Check(imported.Select(x => x.Name).SequenceEqual(new[] { "image-2.png", "other.png", "image-3.png" }), "Collision handling failed");
    Check(await File.ReadAllTextAsync(Path.Combine(assets, "image-2.png")) == "new one", "Imported file contents changed");
    Check(await File.ReadAllTextAsync(original) == "original", "Overwrote original");
}
finally { Directory.Delete(root, true); }
Console.WriteLine("Asset import rollback and collision handling passed.");
