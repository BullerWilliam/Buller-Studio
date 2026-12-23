# Local MemoryStoreQueue compatibility

This fixture covers an in-process, temporary queue shared by scripts in a single Buller Studio runtime. It is not a connection to Roblox Memory Stores and does not share state across processes, players' exported games, or servers.

Supported operations: `MemoryStoreService:GetQueue`, `MemoryStoreQueue:AddAsync`, `ReadAsync`, `GetSizeAsync` and `RemoveAsync`.

- Values must be non-nil, finite JSON-compatible values. Tables are copied on both addition and reading.
- Higher priority is read first; equal priority preserves insertion order.
- Expiration and visibility are measured in the runtime's simulation seconds; a paused runtime does not advance this clock.
- Reads return an item array and receipt. Use a zero wait timeout for partial or empty reads; the local implementation does not wait for missing items. Reads with enough items return immediately. Invalid or expired receipts have no effect.
- A local runtime restart clears queues. This is not persistent storage.
- The intentionally bounded local limits are 128 named queues, 512 active items total, and 32 KiB of serialized data per item. These are not Roblox service quotas.

Reference: [MemoryStoreQueue](https://create.roblox.com/docs/reference/engine/classes/MemoryStoreQueue), [MemoryStoreService](https://create.roblox.com/docs/reference/engine/classes/MemoryStoreService).
