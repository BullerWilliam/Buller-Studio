using BullerStudio.Services;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
var root = Path.Combine(Path.GetTempPath(), "BullerProjectWriter-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    var file = Path.Combine(root, "game.buller.json");
    await File.WriteAllTextAsync(file, "old");
    await File.WriteAllTextAsync(file + ".tmp", "unrelated");
    var writes = Enumerable.Range(0, 20).Select(i => ProjectFileWriter.WriteAsync(file, i + ":æ" + new string('x', 500000))).ToArray();
    await Task.WhenAll(writes);
    Check((await File.ReadAllTextAsync(file)) == "19:æ" + new string('x', 500000), "Overlapping saves did not preserve newest snapshot");
    Check(await File.ReadAllTextAsync(file + ".tmp") == "unrelated", "Pre-existing temporary file overwritten");
    Check(Directory.GetFiles(root).Length == 2, "Owned temporary files leaked");
    var blocked = Path.Combine(root, "blocked");
    Directory.CreateDirectory(blocked);
    await File.WriteAllTextAsync(Path.Combine(blocked, "keep"), "original data");
    try
    {
        await ProjectFileWriter.WriteAsync(blocked, "cannot replace directory");
        throw new Exception("Invalid destination accepted");
    }
    catch (IOException) { }
    catch (UnauthorizedAccessException) { }
    Check(File.Exists(Path.Combine(blocked, "keep")), "Failure overwrote existing contents");
    Check(!Directory.EnumerateFiles(root).Any(path => path.StartsWith(blocked + ".", StringComparison.Ordinal)), "Failed save leaked temporary file");
    Directory.Delete(blocked, true);
    await ProjectFileWriter.WriteAsync(blocked, "retry works");
    Check(await File.ReadAllTextAsync(blocked) == "retry works", "Same-path retry failed");
}
finally { Directory.Delete(root, true); }
Console.WriteLine("Project file writer passed.");
