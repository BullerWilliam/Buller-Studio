# Local ContextActionService tool membership signals

The actual existing runtime parenting/character lifecycle paths feed `LocalToolEquipped` and `LocalToolUnequipped` when a Tool is added directly to or removed directly from the current local player's character. The local client listeners receive the same Tool table identity. A committed parent change, not the separate host Tool.Equipped activation notification, decides whether membership changed. Nested descendants, another character, non-Tool nodes, no-op transitions, and initial/preexisting children do not produce synthetic signals. Switching to a replacement character rebaselines membership and continues to observe actual later changes. Connection disconnect and owner destruction cancel pending/future delivery.

The fixture exercises the actual host SetParent boundary, independent tool notifications, external insertion/removal, script Parent changes, character replacement and client/server ownership. It does not claim remote character replication, native input dispatch or full tool activation behavior.

Reference: https://create.roblox.com/docs/reference/engine/classes/ContextActionService#LocalToolEquipped
