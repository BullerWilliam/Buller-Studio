# Danish DateTime formatting

The local `da-DK` implementation provides the elemental and composite token family of [Roblox DateTime](https://create.roblox.com/docs/reference/engine/datatypes/DateTime) with Danish calendar names supplied by .NET globalization and conventional Danish day/month ordering, 24-hour times, and local composite patterns. These patterns are a documented local convention, not a byte-for-byte verification against the Roblox engine's locale data. The `A`/`a` tokens retain the explicit AM/PM convention for 12-hour formats. Other locales remain unchanged.

The fixture checks the UTC and local formatting paths, including Copenhagen winter/summer offsets when run with `TZ=Europe/Copenhagen`.
