# Local bound utility-tool activation

ContextActionService.BindActivate and UnbindActivate support accepted Keyboard and Gamepad1 button input for the actual equipped local Tool. The native host passes fresh, non-sunk, non-text-focused input after its existing prompt and hotbar/drop priority handling. Activation uses existing tool lifecycle events and respects Enabled, RequiresHandle and ManualActivationOnly; repeated input, consumed or stale events are ignored. Multiple held bindings keep one tool active until the last release, and old input cannot deactivate a replacement tool. Focus loss, pause, unbind, owner removal and reset clean the local binding/held state. The fixture uses a harmless generic utility Tool and actual Lua events. No synthetic mouse events, ClickDetector or GuiButton activation, additional gamepads, or physical Windows input verification is claimed.

Reference: https://create.roblox.com/docs/reference/engine/classes/ContextActionService#BindActivate
