# Focused smoke tests

With .NET SDK 8 and Bash, run the portable class checks from the repository root:

```bash
bash SmokeTests/run-portable.sh
```

This runs Ray geometry, the BrickColor palette, FloatCurve math, MarkerCurve math and animation marker JSON/timeline checks. Set `DOTNET` to an absolute SDK executable path if needed. The script stops at the first failure and does not publish binaries. The Windows runtime smoke tests remain separate.
