`LogService:ClearOutput()` clears the local runtime's log-history queue and
calls the optional host output-clear callback. The player resets its latest
log-message title; when Studio forwards script output to its Output panel,
the callback clears that panel too. Existing `MessageOut` listener connections
are preserved, and subsequent or nested messages appear normally. The API
does not touch files, saved games, or logs of other runtimes.

The focused portable fixture uses a local display sink to verify the exact
order of clears and messages, including a clear inside a `MessageOut` handler,
an unchanged prior history snapshot, and invalid-argument rejection. It does
not assert native WPF rendering. The documented behavior is referenced at
https://create.roblox.com/docs/reference/engine/classes/LogService#ClearOutput.
