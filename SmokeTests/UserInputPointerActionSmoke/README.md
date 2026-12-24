# Local pointer wheel action

This fixture tests the local host wheel boundary for UserInputService.PointerAction. Actual WPF mouse wheel detents are normalized by 120 and delivered as (wheel, Vector2.zero, 0, gameProcessedEvent). The viewport uses its already handled camera zoom event; the game GUI canvas observes the bubble route after child handling, once per wheel event, without changing native scroll handling. No trackpad pan or pinch is implemented, nor native physical input exercised by this fixture.

The fixture verifies signed and fractional wheel values, true/false handling flags, same-value events, zero filtering, unrelated input, connection ownership, disconnect and runtime reset.

Reference: https://create.roblox.com/docs/reference/engine/classes/UserInputService#PointerAction
