# Headless LuaX runtime regression

Run from the repository with .NET 8 (Linux or Windows with Bash):

```sh
bash SmokeTests/HeadlessRuntimeSmoke/run.sh
bash SmokeTests/HeadlessRuntimeSmoke/run.sh CFrameMultiplySmoke PivotToSmoke WorldPivotSmoke
bash SmokeTests/HeadlessRuntimeSmoke/run.sh --extended
bash SmokeTests/HeadlessRuntimeSmoke/run.sh --values
bash SmokeTests/HeadlessRuntimeSmoke/run.sh --authoring
bash SmokeTests/HeadlessRuntimeSmoke/run.sh --lifecycle
bash SmokeTests/HeadlessRuntimeSmoke/run.sh --services
bash SmokeTests/HeadlessRuntimeSmoke/run.sh --list
```

The runner compiles each selected existing script fixture unchanged against production LuaXRuntime, actual model and non-UI service source, and the same exact WattleScript.Interpreter.BullerStudio version as the Windows application. The repository NuGet.Config and tracked third-party package supply the private interpreter. Its original license, provenance and NOTICE live under third_party/wattle. No source extraction or copied implementation is used. It stops on the first failed compilation or nonzero fixture exit; each fixture runs independently. Restore can use caches and disables the network vulnerability-audit query for this offline runtime test only; it is not a vulnerability assessment.

The only WPF stand-ins are a four-channel color data type/hex and named-color parser, white color constant, and CornerRadius data type. Native graphics, actual WPF colors and rendering, audio playback, gamepad interaction, mesh import, windows, keyboard/mouse handling and packaged player startup are not tested by this harness. Core geometry, model operations, data and script dispatch use the original implementation. Windows runtime/UI and packaged-player validation remain separate release requirements. Do not extend the fixture list to APIs which depend on these stand-ins' platform-specific semantics without separate verification.

The optional extended suite exercises instance hierarchy and services; Region3, Ray and model bounds/pivots; SunRaysEffect and CanvasGroup authoring; NumberPose, animation hierarchy/tracks, and humanoid accessories; and typed Color3 value equality. CanvasGroup and Color3 fixtures use exact byte-channel values so their data comparisons are valid with the headless color adapter; they do not prove WPF rendering. The default suite remains shorter. All groups stop on the first failure.

The optional values suite exercises CFrame constructors, vector/point transforms, rotations and value persistence; Euler/rotation curve authoring; logical SoundId and playback-state properties (no audio); derived Vector2/3 operations; and BrickColor values and palette IDs. The `--list` option lists every allowed fixture name on its own line without invoking .NET; unknown arguments are rejected before any build.

The optional authoring suite exercises FloatCurve, MarkerCurve, Vector3Curve, CompositeValueCurve and CurveAnimation authoring and persistence; animation-marker callbacks for local and imported synthetic data; TextBox focus through simulated host callbacks; TextColor3 logical byte-channel properties; disabled-seat interaction, and adornment visibility, hidden ForceField protection and Folder-only metadata through the actual model services. It does not verify graphics, native focus or physical keyboard input, or visual animation rendering.

The optional lifecycle suite exercises BindableEvent asynchronous callbacks and disconnects, yielding BindableFunction return tuples and callback replacement, ModuleScript caching/concurrent yielding require/recursion, constrained value data and persistence, and the local simulation of RemoteEvent and UnreliableRemoteEvent dispatch and target filtering. These fixtures run actual production Lua code; the remote tests do not test networked multiplayer, transport reliability, or external sessions.

The optional services suite exercises CollectionService tag normalization, persistence, detached and attached tag queries and signals; RunService frame phases around actual model physics steps and script connection lifetime; and simulated UserInputService/ContextActionService dispatch, repeat suppression and priority. It does not drive real keyboard, mouse, gamepad or display hardware.

The services group also exercises tween interpolation, pause/resume, cancellation/completion replay, and inactive owner/target guards. These are logical runtime tests, not rendered animation.

The services group also covers world raycast filtering and CanQuery persistence, basic flat-route pathfinding with no-path and cleanup cases, and task scheduling order, nil-containing argument tuples and cancellation of waiting/deferred work. These are local model/runtime fixtures, not Roblox networking or native visual tests.

The attachment legacy fixture validates consistent local/world position, orientation and axis access through the same reference transform, including writes and a persisted reload. It does not validate native scene rendering or animated bone pose.

The overlap query fixture exercises rigid CFrame box orientation, the legacy vector query form, radius and part queries, descendant filters, MaxParts and local query/collision flags.

The values group includes the Rect constructor, typed value equality and immutable snapshot, with logical ImageLabel SliceCenter normalization, clone and persistence. The service group includes physical-model touch contact lifecycle, script connection disconnection and removal, and Debris scheduled cleanup. These do not prove native collision rendering or network replication.

The assembly fixture covers the logical connected-part set, linear and off-center impulse response, point velocity, anchored no-op and joint-break independent impulse. It does not cover mixed-angle weld transforms or native renderer.

The services suite includes `LocalPhysicsCollisionGroupContainsSmoke`, which verifies the local deprecated PhysicsService collision-group membership and assignment APIs against live BasePart instances, rename/unregister transitions, invalid objects, stale instances, and unknown groups. It is local state only and does not claim networked physics parity.
