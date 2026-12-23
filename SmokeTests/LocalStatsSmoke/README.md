# Local Stats compatibility

The service reports local measurements of the Buller Studio runtime, not Roblox infrastructure.

- `InstanceCount`: currently registered scene objects, including detached instances retained by the local runtime, unique service-root tables and the DataModel. Engine internals, ephemeral non-scene object tables, and destroyed handles retained by scripts are not included.
- `PrimitivesCount`: parts in the runtime's Workspace physics list, including anchored parts.
- `MovingPrimitivesCount`: unanchored Workspace parts with nonzero finite linear or angular velocity, not Roblox's sleeping-island or assembly instrumentation.
- `GetTotalMemoryUsageMb()`: operating system working set for the hosting process in MiB. In the editor this can also include editor memory.
- `MemoryTrackingEnabled`: false; the runtime does not implement Roblox memory-category instrumentation.
- Network traffic, GPU/renderer statistics, and other uninstrumented metrics are deliberately not exposed.

Reference: [Stats](https://create.roblox.com/docs/reference/engine/classes/Stats).
