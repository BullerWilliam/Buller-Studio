# Offline Instance.new presence probe

Run the clean-archive coverage driver with the optional constructor flag:

```sh
python tools/coverage_probe.py --repo . --revision HEAD \
  --dotnet /path/to/dotnet --api-dump /path/to/API-Dump.json \
  --luau-names /path/to/luau-function-names.txt --instance-construction \
  > coverage-with-instance-construction.json
```

The original function and service report stays unchanged. The additional
`instance_construction` records use the same official eligibility filter as
`instance_coverage.py`: exclude NotCreatable, Service, NotScriptable and
Abstract tags; retain deprecated classes if otherwise creatable. Each record
includes the pinned API's direct superclass and whether the archived runtime
literal registry lists that name.

The fixture starts a new local GameProject, does not open a user project or
save files, and calls `Instance.new(name)` without a parent. It requires a
returned table with the documented raw ClassName, matching LuaX `typeof` tag,
and `IsA(name)` and `IsA("Instance")` returning true. The raw Parent must be
nil and `game:IsAncestorOf` must be false. Only fresh detached returned
handles with unique nonempty local IDs and matching class/type are eligible
for a `Destroy` call; existing scene/virtual-root handles and previously
seen IDs are excluded. The before/after serialized local scene and script
collection must be byte-identical; a mismatch fails the probe. No ancestor
object or user file is deleted. This check is not proof of internal memory
reclamation or all lifecycle behavior.

`registered_count` is the archived literal name count. `returned_table_count`
is the raw table-return count. `observed_count` requires all detached identity
checks and successful guarded Destroy invocation. `superclass_isa_count`
counts, among those observed classes, the separate `IsA` check against their
immediate documented parent class. It does not claim complete inheritance or
conformance for the class. Counts of registry-only or probe-only classes
are explicitly separate. Every expected name must yield exactly one complete
record and both the script completion and unchanged-scene markers must occur
exactly once.

This probe measures local constructor identity and a limited type relationship
only. It does not assess class properties, method semantics, event dispatch,
parenting behavior, physics, native rendering or Windows execution.
