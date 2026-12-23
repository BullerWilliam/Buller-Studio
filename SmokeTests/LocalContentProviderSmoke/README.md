# Local ContentProvider

The local ContentProvider preloads registered project assets by name or relative path (or their matching registered absolute file path). It reads the actual file bytes through the project's safe asset resolver into a bounded per-project cache. The WPF GUI image loader consumes a read-only stream from this cache when one is available. Success means raw bytes were read and cached, not that every renderer/media decoder has finished loading the asset.

`PreloadAsync` supports local string references and selected image, decal/texture, particle/trail, sound and video instances. Its optional callback runs once per resolved input and receives the content reference and final local status. `GetAssetFetchStatus` reports None, Success, or Failure for this local cache. Old cache entries are invalidated when file size or modification time changes. Missing, unregistered, oversized and unsafe assets fail without a network request. No Roblox URLs, encryption keys, background streaming, mesh instance traversal, or remote content services are implemented.

Limits: 64 references and 64 MiB newly read per call, 16 MiB per file, 32 MiB retained per project, 256 entries/failure records. The local read is synchronous; no artificial network wait or Loading state is simulated. The fixture verifies bytes, callback results, aliases, path confinement, cache isolation/invalidation and symbolic-link denial when supported. Native GUI image decoding is not executed in the headless fixture.

Reference: [ContentProvider](https://create.roblox.com/docs/reference/engine/classes/ContentProvider), [AssetFetchStatus](https://create.roblox.com/docs/reference/engine/enums/AssetFetchStatus).
