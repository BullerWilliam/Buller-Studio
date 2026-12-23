# Local HapticService

Buller Studio exposes the legacy client-side HapticService methods for the one XInput controller selected by its existing player polling loop (Gamepad1). Actual XInput capability motor resolutions determine Large/Small availability, and the player submits two-motor vibration packets through XInputSetState. The runtime records motor values only when the host accepts a packet. Intensity is clamped to 0–1; unsupported controller slots, VR/mobile motors, trigger motors, and devices without reported vibration support are not driven.

The output is stopped and cleared on controller selection changes, loss of player focus, pause, reset and player close on a best-effort basis. Device availability becomes known after the player first polls its controller. Editor runtimes without a connected host report no support.

The fixture uses a simulated packet writer for the same portable output state class used by the native player. It verifies packet conversion, independent motor values, failed-write behavior, device switching, disconnect, pause/reset and client restrictions. It does not claim successful physical-controller testing, Roblox haptic intensity settings, a Roblox network service, multiple simultaneous controllers or the newer HapticEffect API.

References: [HapticService](https://create.roblox.com/docs/reference/engine/classes/HapticService), [XInput capabilities](https://learn.microsoft.com/en-us/windows/win32/api/xinput/ns-xinput-xinput_capabilities), [XInputSetState](https://learn.microsoft.com/en-us/windows/win32/api/xinput/nf-xinput-xinputsetstate).
