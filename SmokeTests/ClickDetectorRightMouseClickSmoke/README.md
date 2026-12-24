# ClickDetector.RightMouseClick

The documented event delivers the clicking Player, with the Character within activation distance: https://create.roblox.com/docs/reference/engine/classes/ClickDetector#RightMouseClick

This fixture uses the existing local BasePart hit/distance selector and actual runtime signal and host gesture boundary. It checks same target, exact Player identity and argument count, release exactly once, blocked/cancelled or moved gestures, wrong target, range loss, pause/reset, detach, disconnection and destruction. The native PlayerWindow source routes its existing right mouse press/release/movement through this boundary without changing orbit math. Four device-independent pixels of movement tolerance is a Buller Studio local policy, not a verified Roblox threshold. No physical Windows interaction, touch, gamepad, remote networking, Model/Folder detector selection or DragDetector support is claimed.
