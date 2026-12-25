# AnimationBinding smoke

This fixture verifies the official `AnimationBinding` class surface from the pinned Roblox API dump: `Instance` ancestry, `SlotName` string storage, and `Target` live-Instance references. It checks direct assignment, `SetProperty`, strict type rejection, property-signal deduplication, cleanup when a target is destroyed, subtree clone ID remapping, and `GameProjectStore` save/load normalization. It does not claim Roblox animation graph execution.

Run from the repository root:

```bash
SmokeTests/AnimationBindingSmoke/run.sh
```

Expected evidence includes `ANIMATION_BINDING_JSON_CLONE_OK`, a passing headless runtime build, and a passing WPF-targeted fixture build.
