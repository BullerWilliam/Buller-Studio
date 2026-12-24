# Measured local physics step cost

Stats.PhysicsStepTime and legacy PhysicsStepTimeMs report the actual monotonic wall-clock time taken by the most recently accepted completed local solver Step (including solver-owned synchronous callbacks). Values are seconds and milliseconds respectively, not simulated time or host frame interval. Unobserved, paused, or reset state reports zero; invalid or duplicate steps and foreign simulation sources cannot overwrite the last accepted cost. The fixture verifies actual movement, an intentionally delayed local movement callback, independent outer stopwatch bounds, exact Lua/host agreement, invalid wall interval independence, readonly values, and client Heartbeat. There is no claim of separate Roblox server compute, GPU profiling, native execution or remote telemetry.

Reference: https://create.roblox.com/docs/reference/engine/classes/Stats#PhysicsStepTime
