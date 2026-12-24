# LogService.GetLogger and Logger

The current Creator Hub documents named loggers, ordered path segments, stable identity while a reference is held, parent/child propagation, structured context, and non-throwing Logger.Error: https://create.roblox.com/docs/reference/engine/classes/Logger and https://create.roblox.com/docs/reference/engine/classes/LogService#GetLogger

This local implementation uses a weak bounded lookup (128 live loggers, 256-character path: Buller Studio local limits) with strong descendant and connection ownership, actual existing structured log templates/snapshots/history/output, and callback lifecycle. An entry has a local loggerPath field in history to retain its full path; the public docs do not specify the exact Roblox history key. The existing MessageType string-backed enum representation and recursive MessageOut suppression are preserved. No Roblox server, remote logs, exact GC timing, structured LogService.Error throw semantics, or native Developer Console are claimed.

The actual runtime fixture checks stable and distinct identities, read-only names, invalid names and bounded live paths, descendant/ancestor/global fanout without duplicate output, severity including non-throwing Logger.Error, snapshots, invalid arguments, disconnect, disabled script owner cleanup, ClearOutput and ordinary structured logs unchanged.
