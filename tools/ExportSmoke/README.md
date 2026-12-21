# SDK-free export smoke test

On Linux with the .NET 8 SDK installed, run `bash tools/ExportSmoke/run.sh` from the repository root. Set `DOTNET` to an absolute SDK executable path if needed.

The harness compiles the production `GameBuildService` with a minimal project-store fixture, then runs the service with a temporary home and no SDK on its PATH. It checks executable and project bytes, nested asset copies, isolated repeated exports, symbolic-link rejection, staging cleanup, and selection of the SDK fallback for embedded export or when the player template is absent. Fallback testing stops at project-file discovery; it does not invoke the SDK. It does not launch a Windows player or test the editor UI.
