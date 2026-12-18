---
name: qin-game-enhancement-skill
description: Decide what should move in one image, route animation, shader, VFX, lighting and steady regions to real Unity bindings and test their playback. Improve Unity game feel, playability and visual quality when an action is hard to read or animation, shader, VFX or lighting feedback feels weak. Generate one enhanced target from a gameplay frame, then map the differences to real Unity owners. Supports lit, unlit and mixed scenes. Use the specialist directly for a known single-effect fix, asset compression or frame-time optimization.
---

# Qin Game Enhancement

On first use in a Git installation, run `python3 -IB "scripts/companion_update.py" qin-game-enhancement-skill` relative to this Skill folder. Skip offline, read-only or no-update tasks. Reopen this file on `updated`. Continue locally if unavailable.

Start with one player decision. What should the player notice, when can they act, and how will they know the outcome? A successful block should read differently from taking damage, even in a crowd.

Follow the receiving game's rules, registered workflows and asset permissions first. Use [Qin Unity](https://github.com/qinbatista/qin-unity-skills/blob/master/unity-code-skill/references/global-skill-routing.md#choose-by-task) for the relevant specialist work. Keep captured frames, generation inputs and private findings with the game. A visual review alone authorizes no game edits.

## Inspect each image in the host’s complete set

Use [key and fill lighting](references/dual-light.md) before art generation and when implementing the receiver. Follow the host's full screen inventory and deduplication plan. The frame map reviews one state at a time.

For a new image, a reskin or a whole-scene motion pass, use [one-image direction](references/one-image.md) before splitting art. Deliver the source-bound map and verify the full set of approved cues in play. Use this route for “万物动起来” and “哪些要动”. A request to improve an existing hard-to-read action follows the comparison below. Send download, texture and runtime cost work to [Qin Optimization](https://github.com/qinbatista/qin-optimization-skill/blob/main/SKILL.md).

## Design for both targets

For every new or revised effect, [author WebGL and non-WebGL paths together](references/portable-vfx.md). Pair the trigger and timing before implementation. Use local Addressables for deferred effect content, keep an immediately available response, and prove both paths with the same gameplay trace.

## Find the weak cue

1. Use the supplied gameplay capture or reproduce the action in the permitted game runner. Record the camera, viewport, action, event and frame. For a general request, choose the most consequential unclear moment, such as a wind-up, a hit or a pickup.
2. Look at the lead-in, contact and recovery when playback is available. Compare a failure or near miss. Identify what competes with the cue at play size. A single screenshot supports a composition review only. Mark timing and missing systems as hypotheses until checked.
3. Choose the route per visible surface. Honor the requested lighting constraint. Check the active camera renderer, material pass and actual response to lights or baked lighting. A light in the hierarchy or a bright painted edge alone proves little.

| Evidence | Read before generating |
| --- | --- |
| The surface uses scene lighting, including a lit sprite or mesh | [Lit](references/lit.md) |
| The surface uses authored color, an unlit pass or an explicit no-light budget | [Unlit](references/unlit.md) |
| Lit actors with unlit markers, particles or HUD | Read both. Assign each draw once and compose one frame. |

With a screenshot alone, state the working assumption and keep uncertain light response provisional. Prefer a light-independent proposal if the renderer is unknown. For a balance, control or progression problem, identify the gameplay owner before proposing cosmetic work.

## Generate one target frame

When a visual gap is visible, use the available image editing tool on the actual gameplay frame and show **one** enhanced image before building the implementation index. Inspect the source and the result at gameplay size. Keep a review-only or no-generation request within its stated limits. If no usable frame can be obtained, ask for the missing capture. If image editing is unavailable, report the limitation and label any analysis as baseline-only.

Adapt this brief to the observed action and the chosen route. Replace the bracketed details with evidence from the game.

> Edit the supplied gameplay screenshot into one plausible in-engine frame at the same instant and aspect ratio. Preserve the camera, crop, character identity, pose, object count, positions, level geometry, hit areas, HUD text and controls. Keep the existing art direction. Make [the player decision or confirmed outcome] readable first at [the exact region]. Use [the selected route's treatment]. Reduce competition from [the observed distraction]. Keep [the next threat or interaction] legible. Return one full game view without labels, comparison panels, new mechanics or cinematic reframing.

Label the result **Target concept**. Discard differences that move a hit boundary, invent an affordance or obscure an input. Do not place the generated frame over the game or present it as a Unity capture.

## Index the differences

Compare the baseline and target region by region. For each useful change, trace the active scene instance through its Prefab or override to the actual component, asset and event writer. Search the project's index and registered case catalog for the mechanism, then confirm the match in source. With screenshots alone, give lookup targets and mark bindings unverified. Never invent paths or claim a missing component from pixels.

| Observed difference | First place to look | Isolation check |
| --- | --- | --- |
| Pose, anticipation, contact or recovery | [Animation](https://github.com/qinbatista/qin-unity-skills/blob/master/unity-animation-skill/SKILL.md), clip, rig, state and event clock | Scrub across the event and compare the silhouette at normal speed. |
| Color or highlight attached to a surface | [Shader](https://github.com/qinbatista/qin-unity-skills/blob/master/unity-shader-skill/SKILL.md), renderer slot, mask and property writer | Disable the override and check another instance sharing the material. |
| Sparks, trails or debris moving away from the surface | [VFX](https://github.com/qinbatista/qin-unity-skills/blob/master/unity-vfx-skill/SKILL.md), emitter, simulation space and lifetime | Mute the emitter, then cancel and retrigger at another position. |
| Several surfaces respond together to light or shadow | The game's lighting owner, affected layers, receivers and bake settings | Use the selected route's light test. Mark scene lighting excluded for unlit draws. |
| A cue disappears behind another layer | [Effects](https://github.com/qinbatista/qin-unity-skills/blob/master/unity-effects-skill/SKILL.md), camera, depth, sorting and compositing | Isolate the layers and restore the composite at the same tick. |

Return a ranked table with one row per change. Include **priority, region and frame, observed problem → target, player benefit, mechanism, verified owner or lookup, trigger and reset, cost risk, acceptance check**. Separate visible evidence from motion proposals. Rank a missed warning or false success above decoration. Omit effects that add no information. Give the smallest useful first change.

## Verify in play

For a concept request, finish with the image and table. For an implementation request, apply the first change in the receiving game, verify it and continue through the requested scope. Preserve input windows, hit detection, camera and rewards unless the task explicitly changes them.

Replay the same action, a near miss, interruption and overlapping events. Compare matched native frames and a short normal-speed replay. Check the next actionable cue, reset on reuse and [runtime costs](https://github.com/qinbatista/qin-unity-skills/blob/master/unity-performance-skill/SKILL.md#review-every-unity-task) on the target device or supported runtime. Report what was observed, what remains a hypothesis and what requires a playtest. A better-looking still cannot establish improved playability.
