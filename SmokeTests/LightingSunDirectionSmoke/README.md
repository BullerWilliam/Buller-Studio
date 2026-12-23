`Lighting:GetSunDirection()` reports the normalized direction toward the sun
in the existing local Lighting.ClockTime solar path. It continues below the
horizon at night. The renderer and LuaX query now share the same solar-path
calculation; the existing renderer's minimum elevation and dim night-fill
behavior are preserved. This is a local artistic model, not a reconstruction
of Roblox's geographic-latitude/earth-tilt astronomy, and no moon direction
or remote behavior is claimed.

The focused portable fixture checks all quarter-hour renderer trajectory
samples against the previous formula and verifies actual LuaX direction,
normalization, day/night, clock aliases, time wrapping and strict arguments.
Roblox API reference:
https://create.roblox.com/docs/reference/engine/classes/Lighting#GetSunDirection.
