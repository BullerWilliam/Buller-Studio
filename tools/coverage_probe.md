# Offline runtime presence probe

Run from the repository with local snapshots and a locally installed .NET SDK:

```sh
python tools/coverage_probe.py --repo . --revision HEAD \
  --dotnet /path/to/dotnet --api-dump /path/to/API-Dump.json \
  --luau-names /path/to/luau-function-names.txt > coverage-probe.json
```

The function names file is UTF-8, one unique qualified function name per line.
The API dump is the official Roblox API dump schema. The probe includes every
class tagged Service, including restricted or internal classes. It builds only
from a clean archive of the requested commit, uses temporary fixtures and an
isolated package cache with the checked-in package feed (no remote restore),
and leaves the original source checkout untouched.

The JSON output records the Git tree, input and fixture hashes, counts,
individual observed types and service results, and raw Lua runtime logs.
A missing or duplicate record or missing script completion marker fails the
whole run rather than silently lowering coverage. The service and function
logs can be passed to runtime_surface.py using its existing probe options.

This measures presence only, not behavior, signature coverage, complete Roblox
compatibility or native Windows execution. In particular, function values are
never invoked, and a service object appearing does not prove its methods work.
