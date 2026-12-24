# Local TweenService SmoothDamp

Tests the documented stateful (newValue, newVelocity) tuple, using an analytic critically damped local spring for number, Vector2 and Vector3. Finite maximum speed bounds the vector step and returned velocity; zero dt preserves the supplied state, zero maximum speed stops motion, and overshoot is limited. The omitted dt takes the actual current local frame delta, or a startup default of 1/60 before the first frame.

Rigid CFrame input uses the same spring for translation and a separate shortest-axis local rotation spring, with the angular velocity encoded in the returned CFrame rotation and bounded below pi to retain its representation. The exact Roblox integration algorithm, numerical tolerances and internal CFrame angular velocity encoding are not publicly specified; this is a local approximation, not an assertion of matching Roblox numerical results. The actual fixture validates scalar analytic values, tuple count, vector convergence and cap, explicit and frame-default dt, rigid frame translation/rotation convergence, invalid inputs, and stable finite outputs.

Reference: https://create.roblox.com/docs/reference/engine/classes/TweenService#SmoothDamp
