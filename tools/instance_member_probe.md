# Offline instance member presence probe

Run the clean-archive driver with the optional flag:

```sh
python tools/coverage_probe.py --repo . --revision HEAD \
  --dotnet /path/to/dotnet --api-dump /path/to/API-Dump.json \
  --luau-names /path/to/luau-function-names.txt --instance-members \
  > coverage-with-instance-members.json
```

The original function and service reports remain unchanged. The optional
`instance_member` report measures class-specific, own public Function/Event
entries on official eligible creatable classes, with the same class eligibility
filter as `instance_coverage.py`. It excludes Hidden, Deprecated or
NotScriptable members and requires Security=None. Deprecated classes otherwise
eligible remain in scope. Abstract or inherited member owners, services,
properties and callbacks are excluded. Classes with no such entries have no
member denominator in this probe.

The fixture starts a new local GameProject and calls `Instance.new(owner)`
without a parent, once per owner. The returned object must be a fresh table
with matching raw ClassName, matching LuaX `typeof` tag, a unique nonempty
local ID, no raw Parent, and a false DataModel ancestry check. Existing scene
and virtual-root objects and previously seen handles/IDs are excluded. This
probe uses direct raw member slots only; no candidate function, dynamic
getter or event connection is invoked. Method slots count as present when
Lua type is function; event slots count when tagged RBXScriptSignal and
having a raw callable Connect field. A guarded Destroy call cleans eligible
disposable local handles. Persisted scene and scripts must remain byte-identical.

`owners` reports a verified `observed` owner or an unmeasured reason (constructor
error/nil/non-table, identity mismatch, reused handle, attached or unverified,
cleanup unavailable/error). A failed owner makes all its members unmeasured.
`records` records each pair's kind and status. On measured owners, `nil_raw`
means no non-nil direct slot, `wrong_type` means the slot is not the expected
kind, `event_shape_only` is an untagged table with callable Connect,
`event_tag_without_connect` lacks a directly callable Connect, and
`member_lookup_error` means inspection failed. Only `function` and
`event_signal` are affirmative. The summary separates all documented pairs,
registered-owner pairs, measured-owner pairs and affirmative pairs.

These are direct runtime presence counts, not full behavior or API parity.
Dynamic/inherited members, overloads, property access, real network services,
event dispatch, native rendering and Windows execution are untested. An
incomplete, duplicate, malformed or owner/status-inconsistent record set fails
the entire probe.
