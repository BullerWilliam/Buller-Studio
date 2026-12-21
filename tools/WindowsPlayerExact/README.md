# Verify the exact distributed Windows player

On Windows with a graphics-capable interactive session and .NET 8 SDK, pass a trusted, independently verified SHA-256 for the player EXE from the release ZIP:

```powershell
dotnet run --project tools/WindowsPlayerExact -- "C:\path\to\PlayerTemplate\BullerStudioPlayer.exe" "<trusted-player-sha256>"
```

The driver copies and hashes the executable before running it. It seeds a temporary project and launches the production player on a separate Windows desktop that it never switches to. It checks only that process's window title for a unique Lua startup marker, then closes the window or terminates its own child after a short timeout. Neither the editor nor any user project is opened. Do not run this with an untrusted executable: a separate desktop avoids focus changes but is not a security sandbox.

The marker verifies the actual shipped EXE's startup, project loading and Lua execution, not visual correctness. Unsupported isolated-desktop or graphics configurations fail explicitly rather than switching to the active desktop. On normal exit the temporary files and desktop are removed.
