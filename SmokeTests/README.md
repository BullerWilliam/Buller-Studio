# Focused smoke tests

With .NET SDK 8 and Bash, run the portable class checks from the repository root:

```bash
bash SmokeTests/run-portable.sh
```

This runs Ray geometry, the BrickColor palette, FloatCurve math, MarkerCurve math, Euler curve composition across all six rotation orders, and animation marker JSON/timeline checks. Set `DOTNET` to an absolute SDK executable path if needed. The script stops at the first failure and does not publish binaries. The Euler check tests rotation math only; Lua and the other Windows runtime smoke tests remain separate.
