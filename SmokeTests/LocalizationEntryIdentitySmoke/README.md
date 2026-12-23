`LocalizationTable:SetEntryKey`, `SetEntrySource`, and `SetEntryContext`
change the selected local entry's identity field while retaining its translation
values and example. The key identifies a keyed row independently of the
supplied source/context; an unkeyed lookup uses source and context. If there is
no match the methods create a row using the resulting identity. Unique-key and
unkeyed source/context conflicts, ambiguous lookup, missing final key/source,
invalid arguments, and the existing table-size limit are checked before
mutation. Key changes can convert keyed and unkeyed rows in either direction.

This verifies the local data model and live translator lookup, clone/reload,
not cloud translation, automatic text matching, or full Roblox format-string
grammar. Source fields use the existing local translator's behavior.
Reference: https://create.roblox.com/docs/reference/engine/classes/LocalizationTable.
