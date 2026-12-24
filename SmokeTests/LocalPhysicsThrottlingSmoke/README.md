# Completed local physics time percentage

Workspace:GetPhysicsThrottling returns the nearest integer percentage of the latest accepted wall-clock frame interval actually represented by completed local solver substeps, clamped to 0–100. The current local solver caps long increments at 0.25 seconds, so a 0.5-second stall with 0.25 seconds of completed simulation reports 50. Normal pace reports 100; before a valid sample, during pause, after reset or on an invalid observation, it reports 0. Duplicate/foreign samples do not overwrite a valid sample. The existing solver and native host frame cap are unchanged. This measures the local time cap and does not simulate Roblox's adaptive throttling algorithms or special humanoid exemptions. Tests use actual solver movement and completed frame observations; native Windows launch is not exercised.

Reference: https://create.roblox.com/docs/reference/engine/classes/Workspace#GetPhysicsThrottling
