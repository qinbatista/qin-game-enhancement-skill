# Author both paths with each effect

Start in the first Unity scene, before choosing a particle package or splitting art. For each moving landmark record the trigger, stable ID, anchor and coordinate space, timing to impact, lifetime, cancellation, visibility under reduced motion, material, enhanced and portable renderers, local key and fallback. Identify which state survives a rebuild, reload or platform handoff. Keep the game state and action receipt with the game. Reconstruct the current visual phase from that state without applying the action again.

## Pair the renderers

| Cue | Supported device | WebGL 2 or constrained device | Acceptance |
| --- | --- | --- | --- |
| Trail reaches a target | Supported graph or authored mesh, driven by the moving tip | Sample the same curve on CPU, draw a short strip and an endpoint pulse | Same tip, arrival tick, clip and stop |
| Impact and burst | GPU particles on a compatible pipeline or the authored UI mesh | Pooled Particle System and bounded UI quads | Immediate hit, same position and event count, no stale particles after reuse |
| Reflective outline or animated surface | Pipeline-specific material pass | Tested WebGL shader with a shared mask and clock or a prebuilt sprite | Readable silhouette at peak, no pink material or extra hit target |
| Weather | Layered particles and lighting | Lower spawn rate and fill, preserve the focus and silhouette | No change to the gameplay clock or touch bounds |

WebGL can still render compatible enhanced meshes and shaders. Keep compute-dependent graphs, unsupported passes, native plugins and their indirect dependencies outside the WebGL assemblies, scene dependencies and active groups. Check the target and actual renderer capabilities. Retain the supported graph when creating a compatibility path. The Canvas kit uses mesh output and CPU particles. Its browser label `vfx` does not establish VFX Graph support. A browser without WebGL 2 or WebAssembly needs an explicit compatibility page, retry or supported client. Do not start a Unity Web player on that browser.

## Bind on demand

- Use one key per platform and coherent use window. Pair the same stable cue names, units, source identity and time origin. Keep the fallback resident and independent of any optional catalog, shader, prefab or network response. An existing cross-platform implementation can share the authored values. Select the platform at build time and the supported renderer at runtime.
- Install the receiver's compatible Addressables package and lock the version. The reference integration uses Unity 6000.3 and Addressables 2.10.4. [The build adapter](../assets/canvas/Editor/QinStageCueBuild.cs) creates Local LZ4 groups for the two targets and includes only the active group. Reserve the generated cue directory and group names for the adapter. Keep the authoring plan intact. In the isolated receiver run [separate](../scripts/optional_profile.py) with `bank=True` and the target's `web` flag before building. Use `publish(..., bank=True)` for the browser's optional ambient profile. The staged event input stays outside Assets. Verify the event values are absent from the player's Resources and ambient profile.
- [The event loader](../assets/canvas/Game/QinStageCueBank.cs) requests one TextAsset on first eligible use. It validates the target, source, cue, shape and budgets, copies plain parameters and releases the handle. Keep a live asset handle until all dependent instances stop. Pair InstantiateAsync with ReleaseInstance. Never spin, wait synchronously or require Task on the WebGL main thread. Deduplicate simultaneous requests and release exactly once on success, failure or cancellation.
- Latch the renderer when emitting each event. During loading, failure or reduced capability, play its portable response immediately. A completion can affect subsequent events only. Never emit the same award twice. For long-lived motion preserve phase, reset pooled transforms on stop and discard a completion after teardown. Respect reduced motion and restore from current game state.
- Use [Qin Optimization](https://github.com/qinbatista/qin-optimization-skill/blob/main/unity-performance-skill/references/web-player.md#local-addressables) for path versioning, delivery, cache and byte accounting. A local group on the Web requires same-site HTTP delivery. Explicitly test cold, cached and missing content. Distinguish an extracted package with its own server from offline browser support.

## Verify both routes

Use the same input sequence, viewport, orientation and seed. Compare supported and portable runs at emission, peak, arrival and clearance. Inspect the actual player and the extracted archive. Check zero requests before first use and on a constrained device, one bundle per required group, visible fallback on a missing bundle and identical ordered gameplay events and balances. Test invalid keys, wrong source, disabled motion, cancellation, reuse, context loss and unsupported browsers. List unexecuted platforms. Preserve old evidence on the left and the changed build on the right. Report first-use traffic separately from initial transfer and ZIP bytes.
