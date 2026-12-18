# Decide what moves in one image

Review each state of a multi-screen game, preserving the host inventory and shared art. Define [key and fill lights](dual-light.md) before generation.

Use the supplied original as the target for a new interactive scene. Preserve the full image outside Resources. A new game with a single approved concept needs no extra paint-over. A review of an existing action can still use the [target comparison](../SKILL.md#generate-one-target-frame).

Record [both renderer paths and each local key](portable-vfx.md) for moving landmarks before authoring. Keep stable controls outside these effect groups.

## Inspect in depth order

Scan the whole composition at player scale, including corners, sky, foreground silhouettes, lamps, reflective edges, the avatar, attached pieces, symbols and controls. Describe visible evidence separately from inferred timing. Follow each visible cause to nearby consequences. For a fan, connect its axle to the blades, airflow to nearby ribbons and displaced dust, and moving highlights to metal. Include small independent motions with low cost. Keep predictable rest intervals and quiet areas around choices. Keep numbers and hit rectangles stable.

| Evidence and ownership | Implementation and isolation |
| --- | --- |
| Articulated part, rigid bob or swinging weight | Animation owns hinge, parent space, inertia, offset and return. Place the pivot at the actual attachment, use editable curves or a rig and follow the moving tip. Test continuity and pause. |
| Flow or highlight stays on a surface | Shader owns UV flow, emissive mask, edge or reflection. Choose lit receivers and unlit graphics per draw. Compare the isolated pass with the same pose. |
| A visible source affects other objects | Lighting owns falloff, occlusion and eligible receivers. Preserve existing painted shading. Check a nearby excluded surface. |
| Detached motes, sparks, impacts or trails | VFX owns emission position, space, lifetime, cap and reset. Keep the ordinary particle path functional without optional data. |
| Layers compete or hide an action | Effects owns sorting, masks, cue priority and interruption. Replay the overlap and cancel. |
| Text, readout, touch area or structural support | Hold steady. Apply decoration to a separate non-interactive layer. |

Give the art owner one stable ID per independent piece. Keep exposed stationary surfaces complete behind moving parts. Preserve hidden edges and true alpha. Omit particles, glare and moving objects from static backgrounds. Reuse a source, mesh, mask, clip or parameter whenever possible. Only request missing silhouette or material information. Exclude screenshots, video, frame swaps and comparison art from runtime content.

## Produce the handoff

Run `python -B scripts/frame_plan.py original.png observations.json` with Pillow. A human or vision model reviews landmarks first. The command classifies visible traits, checks the source digest and emits an owner for every region, event groups and independent playback probes. Pass real bindings and events to `compile_frame` before delivery. Original boxes use top-left pixels. Override the scaled probe in viewport pixels when runtime layout differs. Multiple mechanisms on an object need distinct local probes. Use separate rows for event-only changes.

```json
{
  "sourceSha": "<sha256>", "lighting": "Light", "viewport": [1280,720],
  "regions": [
    {"id":"bell","box":[100,90,92,134],"trait":"joint","pivot":[146,94],"evidence":"Suspended from ring","binding":"bell","driver":"Damped swing","reset":"Hang vertically"},
    {"id":"points","box":[496,622,130,40],"trait":"readout","evidence":"Score text","binding":"score","driver":"Hold layout","reset":"Keep last value"}
  ]
}
```

The [trait registry](../scripts/frame_plan.py) is authoritative. An optional `trigger` selects a game event. A provisional highlight centroid and local edge direction from [canvas.py](../scripts/canvas.py) only suggest placements. Never infer a lamp, weather, game rule or victory from color alone.

## Build and measure

[Canvas assets](../assets/canvas.json) supply an optional 1600 × 900 uGUI implementation with editable clips, bounded mesh particles, a standard ParticleSystem fallback, surface normals, masked lighting and custom UI materials. The kit includes a rounded mesh graphic and Editor tests for particle pooling, activation and cadence. Call `canvas.install(assets, namespace, host, prefix, shader_root)` on a fresh isolated receiver with absolute paths. Supply a host with Node and Tint, a prefixed Profile exposing sourceSha and IsPicture, a skin catalog, motion settings and a game event adapter. Keep GUIDs and the motion clock stable. Regenerate the digest manifest when editing the kit. Never overwrite an existing project's overrides. Other renderers can consume the frame plan independently.

[Optional profile](../scripts/optional_profile.py) separates ambient and Addressable event strokes in the isolated build copy. Use the [browser bridge](../assets/adaptive-effects.js) with capability detection, integrity and an offline fallback. Keep input and settlement clocks independent of scenery cadence. Use [visibility](../scripts/visibility.py) on actual 1280 × 720 Player captures at two known times and during continuous, reduced and resumed motion. Validate stable regions, individual moving landmarks and a missed or interrupted cue. A changed pixel count cannot prove correct attachment or intent. Inspect playback and refine weak areas. Pass measured archive, initial transfer, deferred bytes, frame cost and errors to Qin Optimization. Keep theme assets and evidence with the receiving game.

The [Canvas validator](../scripts/canvas.py) checks the source, particle count, reduced motion, surface controls, timing and valid tracks. Pass the host's roles, event names, accepted surfaces and number of animated items to `validate_motion`. Keep reward thresholds and business rules with the receiving game. Recheck that the live bindings resolve and use the exported probe rectangles on the rendered player.

For slow ambient motion, take six live frames and six after resuming at 650 ms intervals. A pair of samples near a turning point can miss a visible effect. Keep the two fixed poses, three reduced-motion frames, original regions and pixel criteria. Use [the same sampling definition](../scripts/visibility.py) for browser capture and review. Preserve an earlier failed run as separate evidence.
