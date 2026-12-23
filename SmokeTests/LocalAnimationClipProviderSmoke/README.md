# Local animation clip providers

AnimationClipProvider and the legacy KeyframeSequenceProvider share a temporary, in-process KeyframeSequence registry. RegisterAnimationClip and RegisterKeyframeSequence return distinct local IDs in the `buller-animation://` namespace. The source is synchronized, copied and validated at registration; neither later edits nor destruction of the source change the private snapshot or its playable clip.

GetAnimationClipAsync and GetKeyframeSequenceAsync retrieve independent detached copies of registered local sequences (or existing local KeyframeSequence names/IDs). Local Animator.LoadAnimation resolves temporary IDs against the same registry. The registry is cleared at runtime reset. An empty registered sequence can be retrieved but is not playable.

Limits: 128 registered clips, 2048 nodes/24 nesting levels per sequence, 4096 total registered nodes, 4 MiB serialized per snapshot and 16 MiB total serialized snapshot data. No Roblox asset URLs, upload/download, cloud inventory, active/live registration, CurveAnimation playback, or facial NumberPose playback are implemented. The fixture checks actual marker playback, track length/priority/loop, snapshot isolation and reset.

References: [AnimationClipProvider](https://create.roblox.com/docs/reference/engine/classes/AnimationClipProvider), [KeyframeSequenceProvider](https://create.roblox.com/docs/reference/engine/classes/KeyframeSequenceProvider).
