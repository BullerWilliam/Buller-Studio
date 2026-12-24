# Local DataStore historical time query

`DataStore:GetVersionAtTimeAsync(key,timestamp)` reads the actual retained standard-store version current at a positive integer Unix millisecond timestamp, no more than ten minutes ahead of the same UTC host clock used for local writes. It selects the greatest persisted per-write Updated time at or before that timestamp, with later persisted insertion winning equal timestamps. A retained deletion marker or time before the oldest available version returns exactly nil,nil. No purged history is invented and no cloud is contacted.

The returned value and DataStoreKeyInfo use the same existing snapshot helpers as GetAsync and GetVersionAsync, including independently copied value, metadata and user ID lists. The existing scoped/AllScopes address resolver and server-only authorization remain unchanged. The local 16-version retention policy is unchanged; this is not Roblox's cloud backup policy.

Tests use separate actual time-spaced writes and compare against persisted temporary sidecar ids/timestamps, historical intervals including deletion/revival and exact boundaries, metadata/user ID snapshot isolation, positive/future time guards, exact result arity, scope/other-store/ordered isolation, actual retention and same-time tie handling, direct client borrowed-handle denial, separate in-memory project, and read-only persisted file bytes.

Reference: https://create.roblox.com/docs/reference/engine/classes/DataStore#GetVersionAtTimeAsync
