# Local Humanoid move velocity

Exercises `Humanoid:GetMoveVelocity()` as an intended local movement vector, not an actual physics velocity. The fixture uses the real `PlayerCharacterService.ApplyInput` calculation and the same runtime input boundary used by PlayerWindow, including analog input magnitude, camera yaw, normalization, WalkSpeed, and a distinct actual root velocity. It also checks the existing script MoveTo target path, completion and timeout, actual local SeatInteractionService seating/release, death/respawn, detached and destroyed instances, and detach/reattach cleanup.

Scope is the local keyboard/controller movement path and currently implemented MoveTo target path only; no native input dispatch, physical locomotion parity, remote network behavior, or unimplemented movement APIs are claimed.

Reference: https://create.roblox.com/docs/reference/engine/classes/Humanoid#GetMoveVelocity
