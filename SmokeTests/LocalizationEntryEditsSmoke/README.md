This fixture covers local `LocalizationTable:RemoveEntry`, `RemoveEntryValue`
and `SetEntryExample`, using the Roblox Creator reference at
https://create.roblox.com/docs/reference/engine/classes/LocalizationTable.

A nonempty key identifies its entry independently of supplied source/context;
otherwise source and context identify the entry. Missing removals are harmless,
locale-specific removals preserve other translations, example changes do not
replace translation text, and setting an absent example creates a new entry.
Because older Buller Studio tables allow duplicated source/context across
distinct keys, an ambiguous unkeyed lookup is explicitly rejected instead of
editing an arbitrary row. Incorrect argument types and invalid locale IDs
are rejected before mutation. The fixture checks live translator updates,
cloning, and serialized reload; it does not claim remote localization,
format-string translation syntax, or automatic GUI text replacement.
