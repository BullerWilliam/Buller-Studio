# Humanoid.Jumping and Humanoid.FreeFalling

The current Creator Hub documents both active-boolean state entry/exit signals: https://create.roblox.com/docs/reference/engine/classes/Humanoid#Jumping and https://create.roblox.com/docs/reference/engine/classes/Humanoid#FreeFalling. Jumping false is not itself a landing notification.

These local signals consume the same actual sampled states as the existing post-physics Humanoid.StateChanged pass. They report the observed state's exit before entry into the next state, maintain current attached Workspace state baselines, do not synthesize initial or detached activations, and reject stale destroyed signal handles. The existing state solver, locomotion, and Running speed event are unchanged; no unsupported climbing, swimming, ragdoll, exact Roblox movement physics, native input, network replication or native execution are claimed.

The actual headless fixture uses PhysicsSimulationService and the PlayerWindow host boundary for jump request consumption and actual upward velocity, followed by controlled host-synchronized airborne position, upward and downward phases, landing, pause, death while jumping, unchanged-state dedupe, initial airborne and detached humanoids, exact boolean arguments, order, detached/reattached baseline and disabled-owner/destroy cleanup.
