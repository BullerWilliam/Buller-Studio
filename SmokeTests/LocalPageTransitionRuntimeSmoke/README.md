# Local UIPageLayout timed transitions

This fixture verifies the runtime clock and the renderer-facing transition state. Animated page changes expose progress from 0 to 1, complete once after the configured `TweenTime`, and emit `Stopped` only after uninterrupted completion. A canceled/restarted transition emits only the replacement target. `Animated=false` transitions are immediate and emit no `Stopped`. The WPF renderer consumes the transient from/to/progress fields to place both pages during the transition; native Windows visual launch was not run in cloud verification.
