# Local DataStore version listing

`DataStore:ListVersionsAsync(key, sortDirection, minDate, maxDate, pageSize)` enumerates the real retained local version metadata for an exact standard store key, using the existing scoped/AllScopes address resolver. It returns typed DataStoreVersionPages and DataStoreObjectVersionInfo with read-only Version, CreatedTime and IsDeleted. CreatedTime is the stored per-write Updated timestamp in Unix milliseconds (the separate persisted Created field is the key's lifecycle start, not the version write time). Latest and retained deletion records are accurately marked and never exposed as values.

The local default is Ascending and 1024, zero dates are unbounded, nonzero date boundaries are inclusive, and tied timestamps use existing persisted insertion order (reversed for descending). The small up-to-16-version retained metadata set is snapshotted for deterministic page advancement; later writes are reflected by a new listing, not retroactively mixed into the existing pages. The local retention policy is unchanged and does not model Roblox hourly backup retention, cloud pagination or network behavior.

Tests use actual local writes separated by real host time, compare version ids/times to the persisted temporary sidecar, verify historical GetVersionAsync correspondence, date filter, order, deletion/revival, scope and ordered isolation, read-only fields, retained cap and stable snapshot, no sidecar change on read, and direct client rejection of borrowed server handles/pages. No cloud data or user project is involved.

Reference: https://create.roblox.com/docs/reference/engine/classes/DataStore#ListVersionsAsync
