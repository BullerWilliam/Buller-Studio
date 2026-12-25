# Lighting moon-direction smoke

Exercises the pinned public `Lighting:GetMoonDirection()` method against Buller Studio's existing deterministic local sun/time model. Since the local runtime does not model lunar orbit or latitude-dependent celestial motion, its result is explicitly only a normalized vector opposite the existing local sun direction. It is not a claim of Roblox celestial parity. The fixture also preserves current ClockTime/TimeOfDay/SetMinutesAfterMidnight behavior and checks finite unit output and argument/service guards.

The pinned API dump marks `GetMoonDirection` and `GetMoonPhase` public (`Security=None`), but Roblox Creator Hub's Lighting reference only lists `GetMoonPhase` as deprecated and does not document its return behavior. Therefore this fixture deliberately does not implement a guessed phase value. Source: [Creator Hub Lighting API](https://create.roblox.com/docs/reference/engine/classes/Lighting).
