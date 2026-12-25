# AdGui local authoring smoke

Implements and tests only the pinned public authoring fields `AdShape`, `EnableVideoAds`, and `FallbackImage` on an `AdGui` attached to a local Part. The fallback string is persisted as a content reference only; this runtime does not fetch/render ad or fallback media, connect to ad services, or report live `Status`. `FallbackImageContent` and deprecated `OnAdEvent` are not implemented. The single pinned `AdShape` enum member is `HorizontalRectangle`.

Official API docs: [AdGui](https://create.roblox.com/docs/reference/engine/classes/AdGui), [AdShape](https://create.roblox.com/docs/reference/engine/enums/AdShape).
