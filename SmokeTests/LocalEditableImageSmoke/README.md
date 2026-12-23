# Local AssetService / EditableImage

The local AssetService creates standalone, non-Instance EditableImage objects backed by real row-major RGBA byte storage. Size is immutable; new images are initialized to transparent black (all bytes zero). ReadPixelsBuffer returns an independent copy and WritePixelsBuffer validates the complete region and exact buffer length before changing it.

DrawRectangle supports integer, clipped fills with Overwrite (default) or standard straight-alpha BlendSourceOver. DrawImage supports clipped, integer copies using explicit Overwrite or BlendSourceOver; self-copy uses a stable source snapshot. Other blend and alpha modes, including the native default legacy AlphaBlend for DrawImage, deliberately raise an unsupported-mode error. This does not claim exact native pixels for unimplemented modes or fractional/antialiased drawing.

Limits: default 512×512, dimensions 1–512, 8 MiB total active image pixels and at most 128 active images per runtime. A memory-budget failure returns nil. Destroy releases pixel storage and invalidates operations; runtime reset clears active image data as well. Existing local buffers are capped at 1 MiB.

No Roblox asset fetching, publishing, permissions, Content.fromObject renderer binding, editable meshes, or remote services are implemented. The fixture verifies byte layout, copy ownership, clipping, alpha composition, self-copy, invalid bounds, budget and destruction.

References: [AssetService](https://create.roblox.com/docs/reference/engine/classes/AssetService), [EditableImage](https://create.roblox.com/docs/reference/engine/classes/EditableImage).
