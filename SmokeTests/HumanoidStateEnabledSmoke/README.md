# Local Humanoid state-enabled subset

Implements the pinned public `Humanoid:GetStateEnabled()` and `SetStateEnabled()` methods for local per-runtime Humanoids, with strict enum-name/arity/boolean validation and default-enabled state. `StateEnabledChanged` fires only when a value changes and carries the state name and boolean enabled value; disconnected listeners stop receiving callbacks. State entries and event listeners are removed on instance destruction and cleared when `RunAll()` resets the runtime. State settings are runtime-local and are not serialized or replicated.

Disabled `Jumping` blocks the local `Humanoid.Jump` property, explicit `ChangeState(Jumping)`, and resulting actual local upward physics motion; disabled `Seated` blocks the explicit local `ChangeState(Seated)` path. The test verifies independent Humanoids, repeated no-op writes, event payloads, disconnect, destroy/recreate, and a fresh runtime. Other automatic Roblox humanoid transitions and complete state-machine parity are not claimed.

Official reference: https://create.roblox.com/docs/reference/engine/classes/Humanoid
