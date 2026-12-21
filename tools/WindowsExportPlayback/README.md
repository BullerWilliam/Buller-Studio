# Native Windows export-to-player QA

Publish from a checkout on Windows with .NET 8 SDK, then run the test executable:

```powershell
$out = Join-Path ([System.IO.Path]::GetTempPath()) ("buller-playback-harness-" + [guid]::NewGuid().ToString("N"))
dotnet publish tools/WindowsExportPlayback/WindowsExportPlayback.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $out
& (Join-Path $out 'WindowsExportPlayback.exe')
```

The test seeds and saves a synthetic project in a private temporary directory. It calls the production SDK-free staging routine with the harness itself as the template, then runs the copied executable beside the exported game and asset files. The child uses the production project loader, offscreen WPF player and script runtime. It exits successfully only if the project and nested asset load, the window renders and the startup script runs.

This exercises the export staging routine, not the editor's Build menu or template selection. It does not launch the distributed player executable. No user project or Downloads folder is touched. Run in an interactive Windows session with graphics support; it does not activate the game window or place it on the taskbar.
