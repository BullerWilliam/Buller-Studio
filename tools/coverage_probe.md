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

## Runtime member-name source inventory

```sh
python tools/runtime_surface.py /path/to/API-Dump.json \
  /path/to/luau-function-names.txt > runtime-surface.json
```

Schema version 2 retains `members.*.literal_set_overlap` as the original
main-file-only count. `runtime_all_literal_set_overlap` is the union of
that count with matches from adjacent `Services/LuaXRuntime.*.cs` partial
source files; `partial_only_literal_set_overlap` is the incremental set of
names, and `partial_literal_set_overlap_by_file` gives source-level evidence.
Each included partial is listed by filename and SHA-256 digest in
`input_sha256.runtime_partials`. The CLI discovers similarly named siblings
of the selected `--runtime` path and rejects non-regular files or sources
without the expected literal `partial class LuaXRuntime` declaration.
Use `--main-only` to explicitly reproduce the old source scope.

These are unique public member **names** from the pinned API dump, independently
matched to textual `.Set("Name", ...)` patterns, not percent of implemented
member instances. The same name can occur as more than one type of member or
on unrelated classes. The heuristic also matches property, enum, comment or
string keys and misses dynamic names and registrations in non-partial helpers.
There is no type, ownership, reachability, signature or behavior guarantee.

A future bounded member presence probe could use the clean-archive runtime
fixture and test only visible, Security=None members on recognized service
objects. For each `ServiceClass.Member` pair, a protected access could record
the Lua type or lookup failure without invoking the member; events could be
reported separately as observed signal-shaped objects with callable `Connect`.
Keep absent, lookup failure and unmeasured distinct, and record the exact
revision and service scope. Such a probe still would not establish method
semantics, event dispatch, or non-service instance coverage.
