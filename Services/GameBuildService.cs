using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using Microsoft.Win32;
using BullerStudio.Models;

namespace BullerStudio.Services;

public sealed class GameBuildService
{
    private readonly string dotnetCommand;

    public GameBuildService() : this("dotnet") { }

    internal GameBuildService(string dotnetCommand)
    {
        this.dotnetCommand = dotnetCommand;
    }

    public async Task<string> BuildAsync(GameProject project, bool included, Action<string>? report)
    {
        ValidateProjectSaveTarget(project.ProjectPath);
        await GameProjectStore.SaveAsync(project);
        var downloads = GetDownloadsFolder();
        Directory.CreateDirectory(downloads);
        var buildSuffix = $"-Build-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..8]}";
        var titleLimit = 255 - System.Text.Encoding.UTF8.GetByteCount(buildSuffix);
        var safeProjectName = LimitBuildName(GameProjectStore.SanitizeName(project.Name), titleLimit);
        if (IsWindowsDeviceName(safeProjectName)) safeProjectName = LimitBuildName("_" + safeProjectName, titleLimit);
        var buildFolderName = safeProjectName + buildSuffix;
        var output = Path.Combine(downloads, buildFolderName);
        var assemblyName = safeProjectName.Replace(' ', '-');
        if (IsWindowsDeviceName(assemblyName)) assemblyName = "_" + assemblyName;
        var template = Path.Combine(AppContext.BaseDirectory, "PlayerTemplate", "BullerStudioPlayer.exe");
        if (!included && HasExternalPlayerTemplate(template))
        {
            report?.Invoke($"Packaging {project.Name} (external assets, no SDK required)…");
            var exported = await Task.Run(() => ExportWithTemplate(project.ProjectPath, output, assemblyName, template));
            report?.Invoke($"Build ready: {exported}");
            return exported;
        }

        if (downloads.IndexOfAny(['%', ',', ';']) >= 0)
            throw new InvalidDataException("The SDK export cannot safely use a Downloads path containing %, comma or semicolon (MSBuild can misinterpret resource paths). Choose a Downloads folder without these characters, or use the SDK-free external-assets export.");

        var projectFile = FindProjectFile();
        var compilerAssemblyName = assemblyName.IndexOfAny(['%', ',', ';']) >= 0 ? "BullerStudioGame" : assemblyName;
        var staging = Path.Combine(downloads, $".buller-export-{Guid.NewGuid():N}");
        Directory.CreateDirectory(staging);
        try
        {
            var input = Path.Combine(staging, "input");
            var published = Path.Combine(staging, "output");
            Directory.CreateDirectory(input);
            Directory.CreateDirectory(published);
            await Task.Run(() => CopyExternalProject(project.ProjectPath, input));
            var start = new ProcessStartInfo(dotnetCommand) { WorkingDirectory = Path.GetDirectoryName(projectFile)!, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            foreach (var argument in new[]
            {
                "publish", projectFile, "--configuration", "Release", "--runtime", "win-x64", "--self-contained", "true",
                "--output", published,
                $"-p:GameProjectPath={Path.Combine(input, GameProjectStore.GameFileName)}",
                $"-p:GameAssetsPath={Path.Combine(input, "assets")}",
                $"-p:GameBuildMode={(included ? "Included" : "Excluded")}",
                $"-p:AssemblyName={compilerAssemblyName}", "-p:PublishSingleFile=true", "-p:IncludeNativeLibrariesForSelfExtract=true", "-p:EnableCompressionInSingleFile=true"
            }) start.ArgumentList.Add(argument);
            using var process = new Process { StartInfo = start, EnableRaisingEvents = true };
            var outputLog = new List<string>();
            process.OutputDataReceived += (_, eventArgs) => { if (eventArgs.Data is { Length: > 0 } line) { lock (outputLog) outputLog.Add(line); report?.Invoke(line); } };
            process.ErrorDataReceived += (_, eventArgs) => { if (eventArgs.Data is { Length: > 0 } line) { lock (outputLog) outputLog.Add(line); report?.Invoke(line); } };
            report?.Invoke($"Publishing {project.Name} ({(included ? "assets included" : "external assets")})…");
            process.Start(); process.BeginOutputReadLine(); process.BeginErrorReadLine();
            await process.WaitForExitAsync();
            if (process.ExitCode != 0)
            {
                string details; lock (outputLog) details = string.Join(Environment.NewLine, outputLog.TakeLast(30));
                throw new InvalidOperationException($"dotnet publish failed with exit code {process.ExitCode}.{Environment.NewLine}{details}");
            }
            var executable = Path.Combine(published, $"{compilerAssemblyName}.exe");
            if (!File.Exists(executable)) throw new FileNotFoundException("The game executable was not produced.", executable);
            if ((File.GetAttributes(executable) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("The published game executable cannot be a symbolic link.");
            using (var publishedExecutable = File.OpenRead(executable))
                ValidatePlayerExecutable(publishedExecutable, "The published game executable is damaged or is not a Windows x64 executable. Check the build tools and try again.");
            if (!included)
            {
                await Task.Run(() => CopyExternalProject(input, published));
            }
            if (compilerAssemblyName != assemblyName)
                File.Move(executable, Path.Combine(published, $"{assemblyName}.exe"));
            Directory.Move(published, output);
            var finalExecutable = Path.Combine(output, $"{assemblyName}.exe");
            report?.Invoke($"Build ready: {finalExecutable}");
            return finalExecutable;
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }
    }

    private static bool HasExternalPlayerTemplate(string template)
    {
        FileAttributes attributes;
        try { attributes = File.GetAttributes(template); }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
        if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new InvalidDataException("The player template must be a regular file, not a directory or symbolic link. Re-extract the full Buller Studio ZIP and try again.");
        return true;
    }

    private static string ExportWithTemplate(string projectFolder, string output, string assemblyName, string template)
    {
        if ((File.GetAttributes(template) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("The player template cannot be a symbolic link.");
        using var source = File.OpenRead(template);
        ValidatePlayerExecutable(source, "The player template is damaged or is not a Windows x64 executable. Re-extract the full Buller Studio ZIP and try again.");
        var staging = Path.Combine(Path.GetDirectoryName(output)!, $".buller-export-{Guid.NewGuid():N}");
        Directory.CreateDirectory(staging);
        var executableName = $"{assemblyName}.exe";
        try
        {
            using (var destination = new FileStream(Path.Combine(staging, executableName), FileMode.CreateNew, FileAccess.Write))
                source.CopyTo(destination);
            CopyExternalProject(projectFolder, staging);
            Directory.Move(staging, output);
            return Path.Combine(output, executableName);
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }
    }

    private static void ValidatePlayerExecutable(Stream source, string message)
    {
        using (var reader = new PEReader(source, PEStreamOptions.LeaveOpen))
        {
            PEHeaders headers;
            try { headers = reader.PEHeaders; }
            catch (BadImageFormatException error) { throw new InvalidDataException(message, error); }
            var pe = headers.PEHeader;
            if (headers.CoffHeader.Machine != Machine.Amd64 ||
                pe?.Magic != PEMagic.PE32Plus ||
                (headers.CoffHeader.Characteristics & Characteristics.ExecutableImage) == 0 ||
                (headers.CoffHeader.Characteristics & Characteristics.Dll) != 0 ||
                headers.SectionHeaders.Length is < 1 or > 96 ||
                headers.CoffHeader.SizeOfOptionalHeader < 112 ||
                pe.NumberOfRvaAndSizes < 0 ||
                pe.NumberOfRvaAndSizes > (headers.CoffHeader.SizeOfOptionalHeader - 112) / 8 ||
                pe.Subsystem is not (Subsystem.WindowsCui or Subsystem.WindowsGui) ||
                pe.FileAlignment is < 512 or > 65536 ||
                (pe.FileAlignment & (pe.FileAlignment - 1)) != 0 ||
                pe.SectionAlignment < pe.FileAlignment ||
                (pe.SectionAlignment < 4096 && pe.SectionAlignment != pe.FileAlignment) ||
                pe.SizeOfHeaders < (long)headers.PEHeaderStartOffset + headers.CoffHeader.SizeOfOptionalHeader + 40L * headers.SectionHeaders.Length ||
                pe.SizeOfHeaders % pe.FileAlignment != 0 ||
                pe.SizeOfHeaders > source.Length ||
                pe.SizeOfImage < pe.SizeOfHeaders ||
                pe.SizeOfImage % pe.SectionAlignment != 0 ||
                headers.SectionHeaders.Any(section =>
                    section.VirtualAddress < 0 || section.VirtualSize < 0 || section.SizeOfRawData < 0 ||
                    (Math.Max(section.VirtualSize, section.SizeOfRawData) != 0 &&
                        section.VirtualAddress % pe.SectionAlignment != 0) ||
                    (long)section.VirtualAddress + Math.Max(section.VirtualSize, section.SizeOfRawData) > pe.SizeOfImage ||
                    (section.SizeOfRawData != 0 &&
                        (section.SizeOfRawData % pe.FileAlignment != 0 ||
                            section.PointerToRawData % pe.FileAlignment != 0 ||
                            section.PointerToRawData < pe.SizeOfHeaders ||
                            (long)section.PointerToRawData + section.SizeOfRawData > source.Length))) ||
                HasOverlappingSections(headers.SectionHeaders.Select(section =>
                    (Start: (long)section.VirtualAddress, End: (long)section.VirtualAddress + Math.Max(section.VirtualSize, section.SizeOfRawData)))) ||
                HasOverlappingSections(headers.SectionHeaders.Select(section =>
                    (Start: (long)section.PointerToRawData, End: (long)section.PointerToRawData + section.SizeOfRawData))) ||
                !DataDirectoriesFit(source, headers.PEHeaderStartOffset, pe.NumberOfRvaAndSizes, pe.SizeOfImage) ||
                pe.AddressOfEntryPoint <= 0 ||
                !headers.SectionHeaders.Any(section =>
                    (section.SectionCharacteristics & SectionCharacteristics.MemExecute) != 0 &&
                    pe.AddressOfEntryPoint >= section.VirtualAddress &&
                    (long)pe.AddressOfEntryPoint - section.VirtualAddress <
                        Math.Min(section.VirtualSize == 0 ? section.SizeOfRawData : section.VirtualSize, section.SizeOfRawData)))
                throw new InvalidDataException(message);
        }
        source.Position = 0;
    }

    private static bool DataDirectoriesFit(Stream source, int optionalHeaderStart, int count, int imageSize)
    {
        source.Position = (long)optionalHeaderStart + 112;
        using var reader = new BinaryReader(source, System.Text.Encoding.UTF8, leaveOpen: true);
        for (var index = 0; index < Math.Min(count, 15); index++)
        {
            var address = reader.ReadUInt32();
            var size = reader.ReadUInt32();
            if (size != 0 && (long)address + size > (index == 4 ? source.Length : imageSize)) return false;
        }
        return true;
    }

    private static bool HasOverlappingSections(IEnumerable<(long Start, long End)> ranges)
    {
        long previousEnd = 0;
        foreach (var range in ranges.Where(range => range.End > range.Start).OrderBy(range => range.Start))
        {
            if (range.Start < previousEnd) return true;
            previousEnd = range.End;
        }
        return false;
    }

    private static void ValidateProjectSaveTarget(string projectFolder)
    {
        FileAttributes attributes;
        try { attributes = File.GetAttributes(Path.Combine(projectFolder, GameProjectStore.GameFileName)); }
        catch (FileNotFoundException) { return; }
        catch (DirectoryNotFoundException) { return; }
        if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new InvalidDataException("The project file must be a regular file, not a directory or symbolic link.");
    }

    private static void CopyExternalProject(string projectFolder, string output)
    {
        var source = Path.Combine(projectFolder, GameProjectStore.GameFileName);
        if ((File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("The project file cannot be a symbolic link.");
        File.Copy(source, Path.Combine(output, GameProjectStore.GameFileName));
        var sourceAssets = Path.Combine(projectFolder, "assets");
        FileAttributes attributes;
        try { attributes = File.GetAttributes(sourceAssets); }
        catch (FileNotFoundException) { return; }
        catch (DirectoryNotFoundException) { return; }
        if ((attributes & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Build assets cannot include symbolic links or junctions.");
        if ((attributes & FileAttributes.Directory) == 0)
            throw new InvalidDataException("The project's assets path must be a directory.");
        CopyDirectory(sourceAssets, Path.Combine(output, "assets"));
    }

    private static void CopyDirectory(string source, string destination)
    {
        var sourceInfo = new DirectoryInfo(source);
        if (!sourceInfo.Exists) return;
        if ((sourceInfo.Attributes & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Build assets cannot include symbolic links or junctions.");
        var files = Directory.GetFiles(source);
        var folders = Directory.GetDirectories(source);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in files.Concat(folders))
        {
            var name = Path.GetFileName(entry);
            if (!IsWindowsAssetName(name))
                throw new InvalidDataException($"Build asset name is not supported on Windows: {name}");
            if (!names.Add(name))
                throw new InvalidDataException($"Build assets contain a case-insensitive name collision: {name}");
        }
        Directory.CreateDirectory(destination);
        foreach (var file in files)
        {
            if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Build assets cannot include symbolic links or junctions.");
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
        }
        foreach (var folder in folders) CopyDirectory(folder, Path.Combine(destination, Path.GetFileName(folder)));
    }

    private static bool IsWindowsAssetName(string name)
    {
        if (name.Length == 0 || name.EndsWith(' ') || name.EndsWith('.') ||
            name.Any(character => character < 32 || "<>:\\\"/|?*".Contains(character)))
            return false;
        return !IsWindowsDeviceName(name);
    }

    private static string LimitBuildName(string name, int maximumBytes)
    {
        int bytes = 0, characters = 0;
        foreach (var rune in name.EnumerateRunes())
        {
            if (bytes + rune.Utf8SequenceLength > maximumBytes) break;
            bytes += rune.Utf8SequenceLength;
            characters += rune.Utf16SequenceLength;
        }
        var result = name[..characters].TrimEnd(' ', '.');
        return string.IsNullOrWhiteSpace(result) ? "Untitled Game" : result;
    }

    private static bool IsWindowsDeviceName(string name)
    {
        var stem = name.Split('.')[0].TrimEnd(' ').ToUpperInvariant();
        if (stem is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$") return true;
        return stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) &&
            "123456789¹²³".Contains(stem[3]);
    }

    private static string FindProjectFile()
    {
        foreach (var origin in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            var directory = new DirectoryInfo(origin);
            while (directory is not null)
            {
                var candidate = Path.Combine(directory.FullName, "BullerStudio.csproj");
                if (File.Exists(candidate)) return candidate;
                directory = directory.Parent;
            }
        }
        throw new FileNotFoundException("Could not locate BullerStudio.csproj. Install the build tools or run the editor from its source distribution.");
    }

    private static string GetDownloadsFolder()
    {
        if (OperatingSystem.IsWindows())
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders");
            if (key?.GetValue("{374DE290-123F-4565-9164-39C4925E467B}") is string downloads && !string.IsNullOrWhiteSpace(downloads))
            {
                var expanded = Environment.ExpandEnvironmentVariables(downloads);
                if (Path.IsPathRooted(expanded)) return expanded;
            }
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }
}
