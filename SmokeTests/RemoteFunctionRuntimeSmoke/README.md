# RemoteFunction runtime smoke

Verifies local public RemoteFunction callback behavior: server invocation with explicit nil arguments and nil-containing multi-return tuples, valid local-player `InvokeClient`, callback replacement/removal, invalid-target filtering, and save/load where callbacks are runtime-only. It does not claim network parity or invoke a real Roblox server.
