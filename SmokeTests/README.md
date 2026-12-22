# Focused smoke tests

With .NET SDK 8 and Bash, run the portable checks from the repository root:

```bash
bash SmokeTests/run-portable.sh
```

The runner is the authoritative list of portable projects. It checks geometry and value math, animation curves and marker JSON, editor completion, and property text round trips. Set `DOTNET` to an absolute SDK executable path if needed. The script stops at the first failure and does not publish binaries.

The portable checks do not execute the Windows editor or prove Lua runtime behavior. The Windows-specific projects target `net8.0-windows`; build and run each relevant smoke project on a Windows machine, for example:

```powershell
dotnet run --project SmokeTests/ServiceLookupSmoke/ServiceLookupSmoke.csproj -c Release
```

The main `SmokeTests/SmokeTests.csproj` and the focused Windows runtime harnesses are separate from the portable runner. Cross-compilation on Linux only proves they build. For isolated exported game and exact player verification, see [WindowsExportPlayback](../tools/WindowsExportPlayback/README.md) and [WindowsPlayerExact](../tools/WindowsPlayerExact/README.md).
