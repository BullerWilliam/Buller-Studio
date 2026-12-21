using System.Buffers.Binary;
using BullerStudio.Models;
using BullerStudio.Services;

if (args.Length != 1 || OperatingSystem.IsWindows())
    throw new InvalidOperationException("Run the isolated Linux smoke test via run.sh.");

var root = Path.GetFullPath(args[0]);
if (Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) != root
    || Environment.CurrentDirectory != root
    || !AppContext.BaseDirectory.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
    throw new InvalidOperationException("The export smoke test requires an isolated home, working directory and app folder.");

var projectDirectory = Path.Combine(root, "fixture");
var assetDirectory = Directory.CreateDirectory(Path.Combine(projectDirectory, "assets", "textures")).FullName;
var project = new GameProject("Export Fixture", projectDirectory);
var projectFile = Path.Combine(projectDirectory, GameProjectStore.GameFileName);
var assetFile = Path.Combine(assetDirectory, "sample.bin");
var templateDirectory = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "PlayerTemplate")).FullName;
var templatePath = Path.Combine(templateDirectory, "BullerStudioPlayer.exe");
var template = PlayerFixture();
var asset = new byte[] { 0, 0x7f, 0x80, 0xff };
await File.WriteAllBytesAsync(templatePath, template);
await File.WriteAllBytesAsync(assetFile, asset);
var service = new GameBuildService();

var first = await service.BuildAsync(project, false, null);
Require(first.EndsWith("Export-Fixture.exe", StringComparison.Ordinal), "filename");
var firstDirectory = Path.GetDirectoryName(first)!;
Equal(first, template);
Equal(Path.Combine(firstDirectory, GameProjectStore.GameFileName), GameProjectStore.FixtureBytes);
Equal(Path.Combine(firstDirectory, "assets", "textures", "sample.bin"), asset);

File.Delete(assetFile);
var second = await service.BuildAsync(project, false, null);
var secondDirectory = Path.GetDirectoryName(second)!;
Require(firstDirectory != secondDirectory, "independent export folders");
Require(!File.Exists(Path.Combine(secondDirectory, "assets", "textures", "sample.bin")), "no stale asset");
Equal(Path.Combine(firstDirectory, "assets", "textures", "sample.bin"), asset);
Equal(projectFile, GameProjectStore.FixtureBytes);

File.CreateSymbolicLink(assetFile, projectFile);
await Expect<InvalidDataException>(() => service.BuildAsync(project, false, null));
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "staging cleanup");
File.Delete(assetFile);
await File.WriteAllBytesAsync(templatePath, template[..^1]);
var reports = new List<string>();
await Expect<InvalidDataException>(() => service.BuildAsync(project, false, reports.Add), "Re-extract the full Buller Studio ZIP");
Require(!reports.Any(report => report.StartsWith("Build ready:", StringComparison.Ordinal)), "malformed template not reported ready");
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "malformed template leaves no staged or final output");
Equal(first, template);
Equal(second, template);
await Expect<FileNotFoundException>(() => service.BuildAsync(project, true, null), "BullerStudio.csproj");
File.Delete(templatePath);
await Expect<FileNotFoundException>(() => service.BuildAsync(project, false, null), "BullerStudio.csproj");
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "fallback leaves no partial output");

Console.WriteLine("Passed: byte preservation, nested assets, independent exports, link rejection, malformed template rejection, cleanup and SDK fallback selection.");

static byte[] PlayerFixture()
{
    var image = new byte[1024];
    "MZ"u8.CopyTo(image);
    BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(60), 64);
    "PE\0\0"u8.CopyTo(image.AsSpan(64));
    BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(68), 0x8664);
    BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(70), 1);
    BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(84), 240);
    BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(86), 2);
    BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(88), 0x020b);
    ".text"u8.CopyTo(image.AsSpan(328));
    BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(344), 512);
    BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(348), 512);
    return image;
}

static void Require(bool condition, string check)
{
    if (!condition) throw new InvalidOperationException("Export smoke test failed: " + check);
}

static void Equal(string path, byte[] bytes) => Require(File.ReadAllBytes(path).SequenceEqual(bytes), path);

static async Task Expect<T>(Func<Task<string>> action, string? message = null) where T : Exception
{
    try { await action(); }
    catch (T error) when (message is null || error.Message.Contains(message, StringComparison.Ordinal)) { return; }
    throw new InvalidOperationException("Expected exception: " + typeof(T).Name);
}

namespace BullerStudio.Models
{
    public sealed record GameProject(string Name, string ProjectPath);
}

namespace BullerStudio.Services
{
    public static class GameProjectStore
    {
        public const string GameFileName = "game.buller.json";
        public static readonly byte[] FixtureBytes = [0xef, 0xbb, 0xbf, 0x7b, 0x7d, 0x0d, 0x0a];

        public static string SanitizeName(string name) => name;

        public static Task SaveAsync(GameProject project) =>
            File.WriteAllBytesAsync(Path.Combine(project.ProjectPath, GameFileName), FixtureBytes);
    }
}
