# Camera.GetRenderCFrame

The documented API returns the actual view transform, including roll and VR when applicable: https://create.roblox.com/docs/reference/engine/classes/Camera#GetRenderCFrame

The desktop PlayerWindow provides values directly from its current Helix PerspectiveCamera, avoiding the stored camera node position/rotation when orbit and subject-follow change the viewport. The shared runtime converts position, look and up into a fresh rigid CFrame, rejects unavailable or invalid view poses, verifies current camera identity and protects the method from child-name collisions. Workspace.CurrentCamera is linked at initialization after camera instances exist. The headless fixture drives this exact host boundary with two different non-unit view bases, roll, invalid poses, wrong camera and argument checks. Non-current cameras, headless render state without an adapter, VR and physical/native rendering are not claimed.
