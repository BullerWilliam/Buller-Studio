# UserGameSettings local subset

Verifies the official client accessor `UserSettings().GameSettings`, stable `UserSettings():GetService("UserGameSettings")` identity and Parent, read-only singleton tables, DynamicThumbstick onboarding completion, `InStudioMode`, strict IDs/arity, and client/server rejection. Camera visibility/fullscreen methods are intentionally unsupported without measured UI state; onboarding is session-local, not cross-game persistence.
