using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using BullerStudio;
using BullerStudio.Models;
using BullerStudio.Services;

internal static class Program
{
    private const string FixtureName = "Buller export QA";
    private const string Marker = "BULLER_EXPORT_STARTUP_OK";
    private const string Asset = "assets/models/fixture.txt";

    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--play-export"])
            return PlayExport();
        if (args.Length != 0)
            throw new ArgumentException("Expected no arguments.");
        return PackageAndPlay();
    }

    private static int PackageAndPlay()
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("No executable path.");
        if (!string.Equals(Path.GetFileName(executable), "WindowsExportPlayback.exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Publish and run the WindowsExportPlayback single-file executable.");
        var temp = Directory.CreateTempSubdirectory("buller-playback-");
        try
        {
            var project = new GameProject { Name = FixtureName, ProjectPath = Path.Combine(temp.FullName, "Kilde Øvelse 世界") };
            project.Workspace.Children.Add(new SceneNode { Id = "fixture-part", Name = "FixturePart", Type = "Part", Anchored = true });
            project.ServerScriptService.Children.Add(new SceneNode { Id = "fixture-script", Name = "FixtureScript", Type = "Script" });
            project.Scripts.Add(new GameScript { Id = "fixture-script", Name = "FixtureScript", Source = $"print('{Marker}')" });
            GameProjectStore.SaveAsync(project).GetAwaiter().GetResult();
            var asset = Path.Combine(project.ProjectPath, Asset);
            Directory.CreateDirectory(Path.GetDirectoryName(asset)!);
            File.WriteAllText(asset, "export fixture asset");
            var exportMethod = typeof(GameBuildService).GetMethod("ExportWithTemplate", BindingFlags.Static | BindingFlags.NonPublic)
                ?? throw new MissingMethodException("GameBuildService.ExportWithTemplate");
            var output = Path.Combine(temp.FullName, "Eksport Øvelse 世界");
            var player = (string)exportMethod.Invoke(null, [project.ProjectPath, output, "Øvelse-世界", executable])!;
            var start = new ProcessStartInfo(player)
            {
                WorkingDirectory = output, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            start.Environment["DOTNET_BUNDLE_EXTRACT_BASE_DIR"] = Path.Combine(temp.FullName, "runtime");
            start.ArgumentList.Add("--play-export");
            using var child = Process.Start(start) ?? throw new InvalidOperationException("Could not start fixture player.");
            var stdout = child.StandardOutput.ReadToEndAsync();
            var stderr = child.StandardError.ReadToEndAsync();
            if (!child.WaitForExit(30000))
            {
                child.Kill(entireProcessTree: true);
                child.WaitForExit();
                throw new TimeoutException("The exported fixture player did not exit within 30 seconds.");
            }
            Console.Write(stdout.GetAwaiter().GetResult());
            Console.Error.Write(stderr.GetAwaiter().GetResult());
            return child.ExitCode;
        }
        finally
        {
            temp.Delete(recursive: true);
        }
    }

    private static int PlayExport()
    {
        var game = GameProjectStore.LoadPackaged();
        if (game.Name != FixtureName || !game.Workspace.Children.Any(part => part.Id == "fixture-part")
            || File.ReadAllText(Path.Combine(game.ProjectPath, Asset)) != "export fixture asset")
            throw new InvalidDataException("The exported project or nested asset did not load.");

        var application = new Application();
        application.DispatcherUnhandledException += (_, failure) =>
        {
            Console.Error.WriteLine(failure.Exception);
            failure.Handled = true;
            application.Shutdown(1);
        };
        bool rendered = false, scriptRan = false;
        var player = new PlayerWindow(game, scriptOutput: line => scriptRan |= line.Contains(Marker, StringComparison.Ordinal))
        {
            ShowActivated = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth + 1000,
            Top = SystemParameters.VirtualScreenTop + 40,
            Width = 640,
            Height = 480
        };
        player.ContentRendered += (_, _) => rendered = true;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            Console.WriteLine($"fixture loaded={player.IsLoaded}; rendered={rendered}; startup script={scriptRan}");
            application.Shutdown(player.IsLoaded && rendered && scriptRan ? 0 : 1);
        };
        timer.Start();
        return application.Run(player);
    }
}
