`LocalizationService:GetTableEntries()` returns ordered snapshots of the
local service's LocalizationTable entries: one array per live direct child
table, in the same order used by the local service translator. Nil/default,
live local scene-instance, DataModel, and actual virtual-service contexts are
accepted; forged or destroyed contexts are rejected. The current local model
allows only direct child LocalizationTables under the service, and does not
implement GuiBase2d.RootLocalizationTable or cloud tables. Those search-path
features and automatic GUI translation are outside this bounded implementation.

The focused fixture verifies multiple tables, an empty table, exclusion of
outside tables, copied nested values, real and invalid contexts, live translator
ordering after deletion/update, and persisted reload. Reference:
https://create.roblox.com/docs/reference/engine/classes/LocalizationService#GetTableEntries.
