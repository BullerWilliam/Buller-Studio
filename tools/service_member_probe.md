# Offline service member presence probe

Run the existing clean-archive coverage probe with the optional member scan:

```sh
python tools/coverage_probe.py --repo . --revision HEAD \
  --dotnet /path/to/dotnet --api-dump /path/to/API-Dump.json \
  --luau-names /path/to/luau-function-names.txt --service-members \
  > coverage-with-service-members.json
```

The original function and service records and schema remain unchanged. The
flag additionally emits a `service_member` report with `Class.Member` keys,
their documented member kinds, statuses, method and event counts, fixture
SHA-256, and the complete generated runtime log. It uses own declared public
Function and Event entries from nondeprecated API classes tagged Service, with
`Security=None` and without Hidden, Deprecated or NotScriptable member tags.
It does not include inherited members, properties, callbacks, or non-service
classes. The denominator counts class-specific members, not unique names.

The fixture starts an empty local GameProject. It calls only the existing
local `game:GetService` lookup and Lua primitives, not any service methods or
event connections. It requires a table whose raw `ClassName` and LuaX `typeof`
tag match the documented owner before doing a raw lookup of each member. Raw
lookups bypass `__index`; this deliberately avoids invoking property getters,
dynamic member handlers, or backend-facing members. A documented method is
observed if the raw member's Lua type is function. A documented event is
observed if the raw slot is tagged `RBXScriptSignal` and has a raw callable
`Connect` field. Neither is invoked.

Statuses are explicit:

- `function`, `event_signal`: affirmative observed direct runtime slots of the
  expected kind.
- `nil_raw`: no non-nil direct slot; dynamic/inherited lookup is not assessed.
- `wrong_type`: a non-nil raw slot does not match the requested kind.
- `event_shape_only`: a table has a direct callable `Connect` but no expected
  signal tag; excluded from affirmative events.
- `event_tag_without_connect`: expected signal tag without direct callable
  `Connect`; excluded from affirmative events.
- `service_lookup_error`, `service_nil`, `service_not_table`,
  `service_class_mismatch`, `service_tag_mismatch`: owner not established, so
  member unmeasured; these are not assertions about member implementation.
- `member_lookup_error`: direct slot inspection failed; member unmeasured.

An incomplete, malformed, duplicate or wrong-kind record set fails the run.
Counts describe only observed direct LuaX runtime slots on the pinned local
source revision. They do not measure overloads, inheritance, method semantics,
event dispatch, real backend connectivity, or native Windows execution.
