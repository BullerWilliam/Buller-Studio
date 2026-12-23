`Workspace:GetServerTimeNow()` uses Buller Studio's local authoritative
runtime clock. The Unix timestamp is anchored to host UTC at runtime
construction and advances using elapsed monotonic Stopwatch time, not
simulation ticks or subsequent wall-clock changes. Emulated server and
client scripts in the same runtime share the clock. The method is not a
remote Roblox server connection, does not synchronize different processes,
and is not a secure time authority.

Roblox's reference for the Unix-seconds, monotonic server-time API is
https://create.roblox.com/docs/reference/engine/classes/Workspace#GetServerTimeNow.
The focused fixture checks an actual local time range, consecutive monotonic
reads, progression across paused simulation, both script contexts, strict
arguments, and protection from a child with the same name as the method.
