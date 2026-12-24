# Local active animation registration

`AnimationClipProvider:RegisterActiveAnimationClip()` and `KeyframeSequenceProvider:RegisterActiveKeyframeSequence()` reuse the real local temporary animation snapshot/clip registry, with a distinct documented active:// identifier form (`active://buller-local-...`). They support the currently playable KeyframeSequence subset; CurveAnimation and unsupported clip types are explicitly rejected rather than advertised as functional. The returned URI is local to this runtime, not a Roblox asset identifier, and unknown active URIs are rejected before name/file lookup. Both active and ordinary registrations share the existing entry/node/byte ceilings and reset lifecycle.

The fixture checks distinct ids, cross-provider retrieval, detached independent snapshots after source mutation/destruction, real Animator loading and marker playback with both active ids, unknown active URI rejecting even colliding local names, shared registration capacity and RunAll invalidation. No upload/download, cloud asset lookup, native renderer playback or unsupported CurveAnimation playback is claimed.

References: https://create.roblox.com/docs/reference/engine/classes/AnimationClipProvider#RegisterActiveAnimationClip and https://create.roblox.com/docs/reference/engine/classes/KeyframeSequenceProvider#RegisterActiveKeyframeSequence
