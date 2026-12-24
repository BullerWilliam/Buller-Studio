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

if (root.IndexOfAny(['%', ',', ';']) >= 0)
{
    var templateExport = await service.BuildAsync(project, false, null);
    Equal(templateExport, template);
    Equal(Path.Combine(Path.GetDirectoryName(templateExport)!, "assets", "textures", "sample.bin"), asset);
    File.Delete(templatePath);
    await File.WriteAllTextAsync(Path.Combine(root, "BullerStudio.csproj"), "<Project />");
    var neverInvoke = Path.Combine(root, "unexpected-sdk");
    await File.WriteAllTextAsync(neverInvoke, "#!/bin/sh\nexit 99\n");
    File.SetUnixFileMode(neverInvoke, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    var guarded = new GameBuildService(neverInvoke);
    var guardedReports = new List<string>();
    foreach (var included in new[] { true, false })
    {
        await Expect<InvalidDataException>(() => guarded.BuildAsync(project, included, guardedReports.Add), "MSBuild");
        Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 1, "unsafe SDK path leaves no output");
        Require(!guardedReports.Any(report => report.StartsWith("Publishing ", StringComparison.Ordinal)), "unsafe SDK path rejected before invocation");
        Equal(templateExport, template);
    }
    Console.WriteLine("Passed: unsafe SDK staging path rejected; SDK-free template export unaffected.");
    return;
}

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

var originalProjectFile = Path.Combine(projectDirectory, "original-project-fixture.json");
var outsideProjectFile = Path.Combine(root, "unrelated-fixture.json");
await File.WriteAllBytesAsync(outsideProjectFile, asset);
File.Move(projectFile, originalProjectFile);
try
{
    foreach (var target in new[] { outsideProjectFile, Path.Combine(root, "absent-project-file.json") })
    {
        foreach (var included in new[] { false, true })
        {
            File.CreateSymbolicLink(projectFile, target);
            await Expect<InvalidDataException>(() => service.BuildAsync(project, included, null), "project file");
            Require((File.GetAttributes(projectFile) & FileAttributes.ReparsePoint) != 0, "project file link preserved");
            Equal(outsideProjectFile, asset);
            Require(!File.Exists(Path.Combine(root, "absent-project-file.json")), "dangling target not created");
            Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "linked project leaves no export");
            File.Delete(projectFile);
        }
    }
}
finally
{
    if (File.Exists(projectFile) || new FileInfo(projectFile).LinkTarget != null) File.Delete(projectFile);
    File.Move(originalProjectFile, projectFile);
}
Equal(projectFile, GameProjectStore.FixtureBytes);


foreach (var invalidName in new[] { "CONIN$.txt", "CONOUT$", "NUL.txt", "COM¹.bin", "LPT9", "texture.", "texture ", "asset:stream" })
{
    var invalidAsset = Path.Combine(assetDirectory, invalidName);
    await File.WriteAllBytesAsync(invalidAsset, asset);
    await Expect<InvalidDataException>(() => service.BuildAsync(project, false, null), "not supported on Windows");
    Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "invalid asset leaves no output");
    File.Delete(invalidAsset);
}
var invalidFolder = Directory.CreateDirectory(Path.Combine(assetDirectory, "AUX.data")).FullName;
await Expect<InvalidDataException>(() => service.BuildAsync(project, false, null), "not supported on Windows");
Directory.Delete(invalidFolder);
var collisionFile = Path.Combine(assetDirectory, "Case.bin");
var collisionFolder = Path.Combine(assetDirectory, "case.bin");
await File.WriteAllBytesAsync(collisionFile, asset);
Directory.CreateDirectory(collisionFolder);
await Expect<InvalidDataException>(() => service.BuildAsync(project, false, null), "case-insensitive name collision");
File.Delete(collisionFile);
Directory.Delete(collisionFolder);
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "invalid folder and collision leave no output");
Equal(first, template);
Equal(second, template);

var assetRoot = Path.Combine(projectDirectory, "assets");
var originalAssetRoot = Path.Combine(projectDirectory, "asset-root-backup");
Directory.Move(assetRoot, originalAssetRoot);
foreach (var malformed in new[] { "dangling-link", "file" })
{
    if (malformed == "file") await File.WriteAllBytesAsync(assetRoot, asset);
    else Directory.CreateSymbolicLink(assetRoot, Path.Combine(projectDirectory, "absent-assets-target"));
    var malformedReports = new List<string>();
    await Expect<InvalidDataException>(() => service.BuildAsync(project, false, malformedReports.Add), "assets");
    Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, malformed + " asset root leaves no output");
    Require(!malformedReports.Any(report => report.StartsWith("Build ready:", StringComparison.Ordinal)), malformed + " asset root not reported ready");
    File.Delete(assetRoot);
}
Directory.Move(originalAssetRoot, assetRoot);

File.CreateSymbolicLink(assetFile, projectFile);
await Expect<InvalidDataException>(() => service.BuildAsync(project, false, null));
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "staging cleanup");
File.Delete(assetFile);
var invalidPEs = new Dictionary<string, byte[]>();
foreach (var (name, offset, value) in new (string, int, int)[] {
    ("zero-entry", 104, 0), ("entry-in-headers", 104, 16), ("outside-image", 328 + 12, 0x3000),
    ("nonexec-section", 328 + 36, 0x40000040), ("invalid-alignment", 124, 513),
    ("headers-overlap", 148, 768), ("not-desktop", 156, 1),
    ("misaligned-headers", 148, 400), ("misaligned-raw-size", 328 + 16, 511),
    ("misaligned-virtual-address", 328 + 12, 0x1001), ("misaligned-raw-offset", 328 + 20, 513),
    ("too-many-data-directories", 88 + 108, 17), ("negative-data-directory-count", 88 + 108, -1),
    ("virtual-header-overlap", 328 + 12, 0), ("import-directory-outside-image", 88 + 120, 0x1ff0),
    ("certificate-directory-outside-file", 88 + 144, 1016)
})
{
    var invalid = name == "misaligned-raw-offset" ? template.Concat(new byte[512]).ToArray() : template.ToArray();
    if (name == "not-desktop") BinaryPrimitives.WriteUInt16LittleEndian(invalid.AsSpan(offset), (ushort)value);
    else BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(offset), value);
    if (name == "misaligned-virtual-address") BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(104), value);
    if (name == "virtual-header-overlap") BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(104), 16);
    if (name is "import-directory-outside-image" or "certificate-directory-outside-file")
    {
        BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(88 + 108), 16);
        BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(offset + 4), name == "import-directory-outside-image" ? 32 : 16);
    }
    invalidPEs.Add(name, invalid);
    await File.WriteAllBytesAsync(templatePath, invalid);
    var invalidReports = new List<string>();
    await Expect<InvalidDataException>(() => service.BuildAsync(project, false, invalidReports.Add), "Re-extract the full Buller Studio ZIP");
    Require(!invalidReports.Any(report => report.StartsWith("Build ready:", StringComparison.Ordinal)), name + " not ready");
    Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, name + " leaves no output");
}
var adjacent = new byte[1536];
template.CopyTo(adjacent, 0);
BinaryPrimitives.WriteUInt16LittleEndian(adjacent.AsSpan(70), 2);
BinaryPrimitives.WriteInt32LittleEndian(adjacent.AsSpan(144), 0x3000);
".data"u8.CopyTo(adjacent.AsSpan(368));
BinaryPrimitives.WriteInt32LittleEndian(adjacent.AsSpan(368 + 8), 512);
BinaryPrimitives.WriteInt32LittleEndian(adjacent.AsSpan(368 + 12), 0x2000);
BinaryPrimitives.WriteInt32LittleEndian(adjacent.AsSpan(368 + 16), 512);
BinaryPrimitives.WriteInt32LittleEndian(adjacent.AsSpan(368 + 20), 1024);
BinaryPrimitives.WriteInt32LittleEndian(adjacent.AsSpan(368 + 36), 0x40000040);
var validatePlayer = typeof(GameBuildService).GetMethod("ValidatePlayerExecutable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
using (var adjacentStream = new MemoryStream(adjacent)) validatePlayer.Invoke(null, new object[] { adjacentStream, "valid non-overlapping sections" });
foreach (var (name, offset, value) in new[] { ("overlap-virtual", 368 + 12, 0x1000), ("overlap-raw", 368 + 20, 512) })
{
    var invalid = adjacent.ToArray();
    BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(offset), value);
    invalidPEs.Add(name, invalid);
    await File.WriteAllBytesAsync(templatePath, invalid);
    var invalidReports = new List<string>();
    await Expect<InvalidDataException>(() => service.BuildAsync(project, false, invalidReports.Add), "Re-extract the full Buller Studio ZIP");
    Require(!invalidReports.Any(report => report.StartsWith("Build ready:", StringComparison.Ordinal)), name + " not ready");
    Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, name + " leaves no output");
}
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

await File.WriteAllTextAsync(Path.Combine(root, "BullerStudio.csproj"), "<Project />");
var fakeSdk = Path.Combine(Directory.CreateDirectory(Path.Combine(root, "no-tools")).FullName, "dotnet");
var sdkFixture = Path.Combine(root, "sdk-player.exe");
await File.WriteAllBytesAsync(sdkFixture, template);
Environment.SetEnvironmentVariable("BULLER_TEST_PE", sdkFixture);
await File.WriteAllBytesAsync(sdkFixture + ".truncated", template[..^1]);
foreach (var (name, invalid) in invalidPEs) await File.WriteAllBytesAsync(sdkFixture + "." + name, invalid);
await File.WriteAllTextAsync(fakeSdk, """
#!/bin/sh
if [ -n "$BULLER_TEST_EXPECT_PROJECT" ] && [ "$2" != "$BULLER_TEST_EXPECT_PROJECT" ]; then exit 25; fi
while [ "$#" -gt 0 ]; do
    if [ "$1" = "--output" ]; then out="$2"; shift; fi
    case "$1" in -p:AssemblyName=*) assembly="${1#*=}";; esac
    case "$1" in
        -p:GameProjectPath=*) game="${1#*=}" ;;
        -p:GameAssetsPath=*) assets="${1#*=}" ;;
    esac
    shift
done
case "$assembly" in *[\,\;\%]*) exit 24;; esac
printf 'partial SDK output' > "$out/partial.txt"
if [ "$BULLER_TEST_PUBLISH" = "fail" ]; then exit 9; fi
if [ "$BULLER_TEST_PUBLISH" = "noexe" ]; then exit 0; fi
if [ "$game" != "${out%/output}/input/game.buller.json" ] || [ "$assets" != "${out%/output}/input/assets" ]; then exit 22; fi
if [ ! -f "$game" ] || [ ! -f "$assets/textures/sample.bin" ] || [ -L "$assets/textures/sample.bin" ]; then exit 23; fi
if [ "$BULLER_TEST_PUBLISH" = "badexe" ]; then printf 'synthetic executable' > "$out/$assembly.exe"; exit 0; fi
if [ "$BULLER_TEST_PUBLISH" = "truncated" ]; then /bin/cp "$BULLER_TEST_PE.truncated" "$out/$assembly.exe"; exit 0; fi
if [ "$BULLER_TEST_PUBLISH" = "linkexe" ]; then /bin/ln -s "$BULLER_TEST_PE" "$out/$assembly.exe"; exit 0; fi
if [ -f "$BULLER_TEST_PE.$BULLER_TEST_PUBLISH" ]; then /bin/cp "$BULLER_TEST_PE.$BULLER_TEST_PUBLISH" "$out/$assembly.exe"; exit 0; fi
/bin/cp "$BULLER_TEST_PE" "$out/$assembly.exe"
""");
File.SetUnixFileMode(fakeSdk, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
var fakeService = new GameBuildService(fakeSdk);
Directory.Move(assetRoot, originalAssetRoot);
foreach (var malformed in new[] { "file", "dangling-link" })
{
    if (malformed == "file") await File.WriteAllBytesAsync(assetRoot, asset);
    else Directory.CreateSymbolicLink(assetRoot, Path.Combine(projectDirectory, "absent-assets-target"));
    foreach (var included in new[] { true, false })
    {
        reports.Clear();
        await Expect<InvalidDataException>(() => fakeService.BuildAsync(project, included, reports.Add), "assets");
        Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "SDK malformed asset root leaves no output");
        Require(!reports.Any(report => report.StartsWith("Publishing ", StringComparison.Ordinal)), "SDK malformed asset root rejected before publishing");
    }
    File.Delete(assetRoot);
}
Directory.Move(originalAssetRoot, assetRoot);
Environment.SetEnvironmentVariable("BULLER_TEST_PUBLISH", "fail");
reports.Clear();
await Expect<InvalidOperationException>(() => fakeService.BuildAsync(project, true, reports.Add), "exit code 9");
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "failed SDK publish leaves no output");
Require(!reports.Any(report => report.StartsWith("Build ready:", StringComparison.Ordinal)), "failed SDK publish not reported ready");
Environment.SetEnvironmentVariable("BULLER_TEST_PUBLISH", "noexe");
await Expect<FileNotFoundException>(() => fakeService.BuildAsync(project, true, null), "game executable");
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "missing SDK executable leaves no output");
Environment.SetEnvironmentVariable("BULLER_TEST_PUBLISH", "fail");
File.CreateSymbolicLink(assetFile, projectFile);
reports.Clear();
await Expect<InvalidDataException>(() => fakeService.BuildAsync(project, true, reports.Add), "symbolic links");
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "SDK included asset link leaves no output");
Require(!reports.Any(report => report.StartsWith("Publishing ", StringComparison.Ordinal)), "SDK included asset link rejected before publishing");
Environment.SetEnvironmentVariable("BULLER_TEST_PUBLISH", "success");
await Expect<InvalidDataException>(() => fakeService.BuildAsync(project, false, null));
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "SDK external asset failure leaves no output");
File.Delete(assetFile);
var sdkInvalid = Path.Combine(assetDirectory, "PRN.txt");
await File.WriteAllBytesAsync(sdkInvalid, asset);
reports.Clear();
await Expect<InvalidDataException>(() => fakeService.BuildAsync(project, true, reports.Add), "not supported on Windows");
Require(!reports.Any(report => report.StartsWith("Publishing ", StringComparison.Ordinal)), "SDK invalid asset rejected before publishing");
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "SDK invalid asset leaves no output");
File.Delete(sdkInvalid);
await File.WriteAllBytesAsync(assetFile, asset);
foreach (var mode in new[] { "badexe", "truncated", "linkexe" }.Concat(invalidPEs.Keys))
{
    Environment.SetEnvironmentVariable("BULLER_TEST_PUBLISH", mode);
    foreach (var included in new[] { true, false })
    {
        reports.Clear();
        await Expect<InvalidDataException>(() => fakeService.BuildAsync(project, included, reports.Add), "published game executable");
        Require(!reports.Any(report => report.StartsWith("Build ready:", StringComparison.Ordinal)), "invalid SDK executable not reported ready");
        Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 2, "invalid SDK executable leaves no output");
    }
}
Environment.SetEnvironmentVariable("BULLER_TEST_PUBLISH", "success");
var sdkExport = await fakeService.BuildAsync(project, false, reports.Add);
Require(!Path.GetDirectoryName(sdkExport)!.Contains(".buller-export-", StringComparison.Ordinal), "SDK reports final path");
Require(reports.Last() == $"Build ready: {sdkExport}", "SDK final ready report");
Equal(sdkExport, template);
Equal(Path.Combine(Path.GetDirectoryName(sdkExport)!, GameProjectStore.GameFileName), GameProjectStore.FixtureBytes);
Equal(Path.Combine(Path.GetDirectoryName(sdkExport)!, "assets", "textures", "sample.bin"), asset);
var sdkIncluded = await fakeService.BuildAsync(project, true, null);
Equal(sdkIncluded, template);
Require(!Directory.Exists(Path.Combine(Path.GetDirectoryName(sdkExport)!, "input")), "external SDK input snapshot not distributed");
Require(!Directory.Exists(Path.Combine(Path.GetDirectoryName(sdkIncluded)!, "input")), "included SDK input snapshot not distributed");
Require(!File.Exists(Path.Combine(Path.GetDirectoryName(sdkIncluded)!, GameProjectStore.GameFileName)), "included SDK has no external game json");
Require(!Directory.Exists(Path.Combine(Path.GetDirectoryName(sdkIncluded)!, "assets")), "included SDK has no external assets");
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 4, "only completed SDK output folders remain");
Equal(first, template);
Equal(second, template);

var specialProject = new GameProject("My, Demo; 100%", projectDirectory);
foreach (var included in new[] { true, false })
{
    reports.Clear();
    var specialExport = await fakeService.BuildAsync(specialProject, included, reports.Add);
    Require(Path.GetFileName(specialExport) == "My,-Demo;-100%.exe", "display filename preserves valid punctuation");
    Equal(specialExport, template);
    Require(!File.Exists(Path.Combine(Path.GetDirectoryName(specialExport)!, "BullerStudioGame.exe")), "internal compiler filename not distributed");
    Require(reports.Last() == $"Build ready: {specialExport}", "special project final ready report");
}
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 6, "special project completed exports only");

await File.WriteAllBytesAsync(templatePath, template);
Directory.Move(assetRoot, originalAssetRoot);
var noAssets = await service.BuildAsync(project, false, null);
Equal(noAssets, template);
Equal(Path.Combine(Path.GetDirectoryName(noAssets)!, GameProjectStore.GameFileName), GameProjectStore.FixtureBytes);
Require(!Directory.Exists(Path.Combine(Path.GetDirectoryName(noAssets)!, "assets")), "missing optional assets directory remains valid");
Directory.Move(originalAssetRoot, assetRoot);
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 7, "assetless export is the only additional output");

foreach (var reserved in new[] { "CON", "nul.txt", "COM¹", "CONIN$", "CONOUT$.game" })
{
    var reservedProject = new GameProject(reserved, projectDirectory);
    var reservedExport = await service.BuildAsync(reservedProject, false, null);
    Require(Path.GetFileName(reservedExport) == "_" + reserved + ".exe", "reserved project name uses a safe executable name");
    Require(Path.GetFileName(Path.GetDirectoryName(reservedExport)!).StartsWith("_" + reserved + "-Build-", StringComparison.Ordinal), "reserved project title uses a safe output directory");
    Equal(reservedExport, template);
    File.Delete(templatePath);
    foreach (var included in new[] { true, false })
    {
        var sdkReserved = await fakeService.BuildAsync(reservedProject, included, null);
        Require(Path.GetFileName(sdkReserved) == "_" + reserved + ".exe", "SDK reserved project name uses a safe executable name");
        Require(Path.GetFileName(Path.GetDirectoryName(sdkReserved)!).StartsWith("_" + reserved + "-Build-", StringComparison.Ordinal), "SDK reserved project title uses a safe output directory");
        Equal(sdkReserved, template);
    }
    await File.WriteAllBytesAsync(templatePath, template);
}
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 22, "all reserved-name exports completed");

foreach (var title in new[] { new string('A', 240), new string('B', 300), new string('C', 221) + "😀😀😀😀" })
{
    var longProject = new GameProject(title, projectDirectory);
    var longExport = await service.BuildAsync(longProject, false, null);
    Require(System.Text.Encoding.UTF8.GetByteCount(Path.GetFileName(longExport)) <= 255, "long title executable component fits Windows limit");
    Require(System.Text.Encoding.UTF8.GetByteCount(Path.GetFileName(Path.GetDirectoryName(longExport)!)) <= 255, "long title build folder component fits Windows limit");
    Require(Path.GetFileName(longExport).StartsWith(title[..200], StringComparison.Ordinal), "long title retains meaningful prefix");
    Require(!Path.GetFileName(longExport).Contains("\uFFFD", StringComparison.Ordinal), "long title is not split inside a Unicode character");
    Equal(longExport, template);
    File.Delete(templatePath);
    foreach (var included in new[] { true, false })
    {
        var sdkLong = await fakeService.BuildAsync(longProject, included, null);
        Require(System.Text.Encoding.UTF8.GetByteCount(Path.GetFileName(sdkLong)) <= 255, "SDK long title executable component fits Windows limit");
        Require(System.Text.Encoding.UTF8.GetByteCount(Path.GetFileName(Path.GetDirectoryName(sdkLong)!)) <= 255, "SDK long title build folder component fits Windows limit");
        Equal(sdkLong, template);
    }
    await File.WriteAllBytesAsync(templatePath, template);
}
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 31, "long title exports leave only completed output folders");

File.Delete(templatePath);
foreach (var malformedTemplate in new[] { "dangling-link", "directory" })
{
    if (malformedTemplate == "dangling-link")
        File.CreateSymbolicLink(templatePath, Path.Combine(root, "absent-player-template.exe"));
    else
        Directory.CreateDirectory(templatePath);
    reports.Clear();
    await Expect<InvalidDataException>(() => fakeService.BuildAsync(project, false, reports.Add), "player template");
    Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 31, "malformed player template leaves no output");
    Require(!reports.Any(report => report.StartsWith("Publishing ", StringComparison.Ordinal)), "malformed player template rejected before SDK fallback");
    if (malformedTemplate == "dangling-link") File.Delete(templatePath);
    else Directory.Delete(templatePath);
}
var missingTemplateFallback = await fakeService.BuildAsync(project, false, null);
Equal(missingTemplateFallback, template);
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 32, "genuinely missing player template still permits SDK fallback");

var editorProjectFile = Path.Combine(AppContext.BaseDirectory, "BullerStudio.csproj");
var currentProjectFile = Path.Combine(root, "BullerStudio.csproj");
var currentOnlyFolder = Directory.CreateDirectory(Path.Combine(root, "working-source")).FullName;
var currentOnlyProjectFile = Path.Combine(currentOnlyFolder, "BullerStudio.csproj");
await File.WriteAllTextAsync(editorProjectFile, "<Project />");
File.Delete(templatePath);
try
{
    Environment.SetEnvironmentVariable("BULLER_TEST_EXPECT_PROJECT", editorProjectFile);
    foreach (var included in new[] { true, false })
        Equal(await fakeService.BuildAsync(project, included, null), template);
    File.Delete(editorProjectFile);
    File.Delete(currentProjectFile);
    await File.WriteAllTextAsync(currentOnlyProjectFile, "<Project />");
    Environment.CurrentDirectory = currentOnlyFolder;
    Environment.SetEnvironmentVariable("BULLER_TEST_EXPECT_PROJECT", currentOnlyProjectFile);
    foreach (var included in new[] { true, false })
        Equal(await fakeService.BuildAsync(project, included, null), template);
}
finally
{
    Environment.CurrentDirectory = root;
    Environment.SetEnvironmentVariable("BULLER_TEST_EXPECT_PROJECT", null);
}
Require(Directory.GetDirectories(Path.Combine(root, "Downloads")).Length == 36, "editor-source precedence and working-source fallback exports completed");


Console.WriteLine("Passed: byte preservation, nested assets, independent exports, malformed asset-root and link rejection, optional missing assets, malformed template and SDK executable rejection, SDK-safe project filenames, SDK fallback and transactional cleanup.");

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
    BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(104), 0x1000);
    BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(120), 0x1000);
    BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(124), 512);
    BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(144), 0x2000);
    BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(148), 512);
    BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(156), 3);
    ".text"u8.CopyTo(image.AsSpan(328));
    BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(336), 512);
    BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(340), 0x1000);
    BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(364), 0x60000020);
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
            ProjectFileWriter.WriteAsync(Path.Combine(project.ProjectPath, GameFileName), System.Text.Encoding.UTF8.GetString(FixtureBytes));
    }
}
