# Humanoid.Running

Creator Hub documents Running(speed: number) and its use for current walking speed and stopping: https://create.roblox.com/docs/reference/engine/classes/Humanoid#Running

This local signal samples the existing post-physics humanoid state pass and actual finite horizontal root velocity while the existing solver classifies the humanoid as grounded Running. It reports changed magnitudes, zero when a previously moving humanoid stops or leaves Running, no synthetic initial idle event, and no positive speed from anchored, detached, seated or airborne states. No character movement/physics solver, WalkSpeed semantics, floor-relative moving-platform correction, native input, network replication, or exact Roblox event timing is claimed.

The actual headless fixture uses PhysicsSimulationService plus the existing PlayerWindow host sequence and checks actual root velocity, start/stop and changed speed, unchanged magnitude, airborne, landing, pause, seated, anchored, death, detached/reattached and connection destruction, disabled owner cleanup. Additional existing humanoid/frame/contact tests protect the nearby behavior.

Detached models can temporarily remove their Humanoid descendants from KnownNodes entirely, so the existing per-humanoid cleanup alone misses their last speed. The post-physics pass now prunes the speed baseline against the exact Workspace humanoid set. The stricter regression checks two actual 3-stud/s event payloads across detachment and same-speed reattachment, no extra callbacks from duplicate velocity or equal-magnitude direction updates, and that owner disabling is reached before a later 7-stud/s change.
