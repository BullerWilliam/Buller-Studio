# Local page transition clock

This fixture covers the bounded deterministic clock used for future `UIPageLayout` animation integration: instant and same-page requests remain inactive, timed transitions advance to completion only at the requested duration, and cancellation clears an in-flight transition. The current renderer still switches pages immediately, so this clock does not emit `Stopped` or claim visual animation by itself.
