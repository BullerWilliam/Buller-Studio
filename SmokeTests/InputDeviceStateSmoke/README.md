# Local input device state

The additional UserInputService methods and events read the existing player input host's delivered events: mouse buttons, keyboard keys, and the single controller that the XInput polling service selects as Gamepad1.

Mouse-button and keyboard snapshots are independent. Focus-loss clearing releases all held buttons, including mouse buttons. Gamepad connection state is based on the host's reported availability; disconnect releases held controller buttons. Last-input tracking advances on input begins and real movement/stick changes, not synthetic releases.

The headless test injects host input reports and verifies Lua callbacks and state. No physical gamepad is used. It does not claim simultaneous Gamepad2–8, touch hardware, analog gamepad snapshots, OS-global input observation, or device-specific profiles. Queries for other controller slots return disconnected. Existing LuaX enum strings are used.

Reference: [UserInputService](https://create.roblox.com/docs/reference/engine/classes/UserInputService).
