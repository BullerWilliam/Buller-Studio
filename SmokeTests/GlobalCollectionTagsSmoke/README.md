# CollectionService global tag signals

The local `TagAdded` and `TagRemoved` signals report first-use and last-use transitions for a tag among attached project instances. Multiple tagged siblings, duplicate additions, and moves between attached roots do not repeat global events. Detached nodes do not contribute until attached. These global notifications are queued to the existing deferred scheduler, not called inline.

The existing per-instance added and removed signals retain their independent behavior. Disconnecting a global connection before its queued callback resumes suppresses that callback. Script-owner cleanup and runtime reset disconnect listeners.

The fixture exercises tag add/remove, subtree attach/detach, destruction, reentrant deferred callbacks, disconnect and runtime reset. Roblox server/client replication is not implemented by this local feature.

Reference: [CollectionService](https://create.roblox.com/docs/reference/engine/classes/CollectionService).
