# DataModel hierarchy

The local game root now exposes live hierarchy queries against its registered services and attached project instances. The legacy `game.Gui` alias resolves to the same StarterGui service and is not enumerated twice. Runtime-only service tables (for example Stats) are included as root children, while detached and destroyed scene nodes are excluded.

The query methods use local exact-name/class and inheritance rules; recursive searches prefer direct roots and then attached descendants. Results are new arrays, not mutable aliases of engine state. Script-injected fields on the existing LuaX game table are not registered as real roots.

This does not add arbitrary non-service roots, service creation/lazy discovery, Roblox replication, or parent-property behavior for all virtual services.

Reference: [Services](https://create.roblox.com/docs/scripting/services), [Instance](https://create.roblox.com/docs/reference/engine/classes/Instance), [DataModel](https://create.roblox.com/docs/reference/engine/classes/DataModel).
