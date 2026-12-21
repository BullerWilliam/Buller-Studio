using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (!OperatingSystem.IsWindows() || args is not [var file, var expectedHash])
        {
            Console.Error.WriteLine("Usage on Windows: WindowsPlayerExact <trusted-player.exe> <expected SHA-256>");
            return 2;
        }
        try
        {
            Verify(file, expectedHash);
            Console.WriteLine("Exact player opened the exported project and ran its Lua startup script on an isolated desktop.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error is Win32Exception native
                ? $"{native.Message} (Win32 {native.NativeErrorCode}: {new Win32Exception(native.NativeErrorCode).Message})"
                : error.Message);
            return 1;
        }
    }

    private static void Verify(string file, string expectedHash)
    {
        byte[] expected = Convert.FromHexString(expectedHash);
        if (expected.Length != 32)
            throw new ArgumentException("Expected SHA-256 must contain exactly 64 hexadecimal characters.");

        var root = Directory.CreateTempSubdirectory("buller-exact-player-");
        try
        {
            var executable = Path.Combine(root.FullName, "FixturePlayer.exe");
            File.Copy(file, executable);
            using (var stream = File.OpenRead(executable))
                if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(stream), expected))
                    throw new InvalidDataException("Player SHA-256 did not match; the executable was not launched.");

            string marker = $"EXACT_STARTUP_{Guid.NewGuid():N}";
            var fixture = new
            {
                Name = "Buller exact player QA",
                Workspace = new { Id = "workspace", Type = "Workspace", Name = "Workspace",
                    Children = new[] { new { Id = "fixture-part", Type = "Part", Name = "FixturePart", Anchored = true } } },
                ServerScriptService = new { Id = "server-script-service", Type = "ServerScriptService", Name = "ServerScriptService",
                    Children = new[] { new { Id = "fixture-script", Type = "Script", Name = "FixtureScript" } } },
                Scripts = new[] { new { Id = "fixture-script", Name = "FixtureScript", Source = $"print('{marker}')" } }
            };
            File.WriteAllText(Path.Combine(root.FullName, "game.buller.json"), JsonSerializer.Serialize(fixture));
            Directory.CreateDirectory(Path.Combine(root.FullName, "assets"));
            RunOnSeparateDesktop(executable, root.FullName, marker);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private static void RunOnSeparateDesktop(string executable, string workingDirectory, string marker)
    {
        var name = $"BullerQA-{Guid.NewGuid():N}";
        int desktopError = 0;
        nint desktop = 0;
        var creator = new Thread(() =>
        {
            desktop = CreateDesktop(name, null, 0, 0, 0x00C7, 0);
            if (desktop == 0) desktopError = Marshal.GetLastWin32Error();
        });
        creator.Start();
        creator.Join();
        if (desktop == 0) throw new Win32Exception(desktopError, "Could not create an isolated desktop");

        nint child = 0;
        nint thread = 0;
        nint verifiedWindow = 0;
        const string ExtractBase = "DOTNET_BUNDLE_EXTRACT_BASE_DIR";
        string? originalExtractBase = Environment.GetEnvironmentVariable(ExtractBase);
        try
        {
            Environment.SetEnvironmentVariable(ExtractBase, Path.Combine(workingDirectory, "runtime"));
            var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>(), Desktop = name };
            if (!CreateProcess(executable, null, 0, 0, false, 0, 0, workingDirectory, ref startup, out var process))
                throw NativeError("Could not start the exact player on the isolated desktop");
            child = process.Process;
            thread = process.Thread;

            var deadline = Stopwatch.StartNew();
            while (deadline.Elapsed < TimeSpan.FromSeconds(30))
            {
                if (WaitForSingleObject(child, 0) == 0)
                    throw new InvalidOperationException("The exact player exited before reporting its startup marker.");

                Marshal.SetLastPInvokeError(0);
                bool completed = EnumDesktopWindows(desktop, (window, _) =>
                {
                    GetWindowThreadProcessId(window, out uint windowProcess);
                    if (windowProcess != process.ProcessId) return true;
                    var title = new StringBuilder(512);
                    GetWindowText(window, title, title.Capacity);
                    if (title.ToString().Contains(marker, StringComparison.Ordinal))
                        verifiedWindow = window;
                    return true;
                }, 0);
                if (!completed)
                {
                    int error = Marshal.GetLastPInvokeError();
                    if (error != 0) throw new Win32Exception(error, "Could not inspect the isolated desktop");
                }
                if (verifiedWindow != 0) return;
                Thread.Sleep(100);
            }
            throw new TimeoutException("No startup marker after 30 seconds; the isolated desktop may not support the player's graphics initialization.");
        }
        finally
        {
            Environment.SetEnvironmentVariable(ExtractBase, originalExtractBase);
            if (child != 0)
            {
                if (verifiedWindow != 0) PostMessage(verifiedWindow, 0x0010, 0, 0);
                if (WaitForSingleObject(child, 4000) == 0x00000102)
                {
                    TerminateProcess(child, 1);
                    WaitForSingleObject(child, 2000);
                }
                CloseHandle(child);
            }
            if (thread != 0) CloseHandle(thread);
            CloseDesktop(desktop);
        }
    }

    private static Win32Exception NativeError(string message) => new(Marshal.GetLastWin32Error(), message);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo
    {
        public int Size;
        public string? Reserved, Desktop, Title;
        public uint X, Y, Width, Height, XChars, YChars, Fill, Flags;
        public ushort ShowWindow, ReservedSize;
        public nint ReservedPointer, StandardInput, StandardOutput, StandardError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInfo
    {
        public nint Process, Thread;
        public uint ProcessId, ThreadId;
    }

    private delegate bool WindowVisitor(nint window, nint parameter);

    [DllImport("user32.dll", EntryPoint = "CreateDesktopW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern nint CreateDesktop(string desktop, string? device, nint deviceMode, uint flags, uint access, nint security);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseDesktop(nint desktop);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumDesktopWindows(nint desktop, WindowVisitor visitor, nint parameter);
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetWindowText(nint window, StringBuilder title, int capacity);
    [DllImport("user32.dll", EntryPoint = "PostMessageW", ExactSpelling = true)]
    private static extern bool PostMessage(nint window, uint message, nuint wParam, nint lParam);
    [DllImport("kernel32.dll", EntryPoint = "CreateProcessW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool CreateProcess(string application, StringBuilder? commandLine, nint processSecurity, nint threadSecurity,
        bool inheritHandles, uint flags, nint environment, string workingDirectory, ref StartupInfo startup, out ProcessInfo process);
    [DllImport("kernel32.dll")]
    private static extern uint WaitForSingleObject(nint handle, uint timeout);
    [DllImport("kernel32.dll")]
    private static extern bool TerminateProcess(nint process, uint exitCode);
    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
}
