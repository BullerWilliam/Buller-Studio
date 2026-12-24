# Local ContextActionService tool icon

`GetCurrentLocalToolIcon()` returns the actual live `Tool.TextureId` content URI from a Tool directly in the current local player's character. The local host's tracked equipped tool is preferred when more than one direct Tool exists; otherwise direct child order decides the tie. A nested tool, backpack item, other player's tool, missing character, destroyed tool or server script does not supply a current local icon. A present tool with an empty TextureId returns the empty content string.

Tool.TextureId uses the existing persistent SceneNode.Texture field with runtime construction, direct script assignment, SetProperty/GetProperty, external model synchronization, property signal and reserved-child collision handling. The getter reads pending valid string assignment immediately. Tests cover clone and actual temporary save/load, local membership and tracked ownership, script and host changes, and no fabricated icon. No asset is fetched, decoded or displayed and no native tool activation/rendering behavior is claimed.

Reference: https://create.roblox.com/docs/reference/engine/classes/ContextActionService#GetCurrentLocalToolIcon
