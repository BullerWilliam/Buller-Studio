# Tween service API and metadata

This fixture verifies the existing local tween engine's easing function via `TweenService:GetValue`, including input alpha clamping, common curve values, endpoint behavior and invalid argument rejection. It does not claim exact numerical parity with every native Roblox easing implementation.

Tween instances expose their read-only configuration, target and playback state. Play enters Delayed when configured with an initial delay; Pause does not interrupt that delay. Playback state notifications and Completed notifications use the deferred scheduler and actual connection handles. Disconnecting before a queued notification runs suppresses it, and owner/runtime cleanup disconnects listeners.

The existing supported interpolation types and repeat scheduling are unchanged beyond recognition of the initial delay state. SmoothDamp, signal Wait/Once, and other unsupported interpolation types are not added.

References: [TweenService](https://create.roblox.com/docs/reference/engine/classes/TweenService), [Tween](https://create.roblox.com/docs/reference/engine/classes/Tween), [TweenBase](https://create.roblox.com/docs/reference/engine/classes/TweenBase).
