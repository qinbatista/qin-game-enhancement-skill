# Gameplay enhancement

Review each state of a multi-screen game, preserving the host inventory and shared art. Define [key and fill lights](../../references/dual-light.md) before generation.

[Choose the weak cue](../../SKILL.md#find-the-weak-cue) and select [lit](../../references/lit.md) or [unlit](../../references/unlit.md) per draw. Mixed scenes share one [target frame](../../SKILL.md#generate-one-target-frame). The [implementation index](../../SKILL.md#index-the-differences) links observations to verified scene bindings or explicit lookup targets. Check event timing in the game with the [test map](../testing-skill/SKILL.md).

Use [one-image direction](../../references/one-image.md) for landmark decisions, portable Canvas templates and playback probes. Run `python -B -m unittest discover -s skills/testing-skill/tests` with Pillow and NumPy. Verify source identity, missing bindings, stable controls, package GUIDs and native replay in the receiver.

[Paired effects](../../references/portable-vfx.md) own event timing, on-demand Local groups and CPU fallback. Test both platform keys in Unity and replay missing-content recovery in the receiving player.

## Follow a weak cue to evidence

1. [compile_frame](../../scripts/frame_plan.py) ties the observation to the source image. Keep an unknown hinge or event as a lookup until a game binding confirms it.
2. Check role and cue ownership in [validate_motion](../../scripts/canvas.py). For a WebGL payload, check [separate](../../scripts/optional_profile.py) before attributing optional bytes to startup.
3. Use [the pixel checks](../../scripts/visibility.py) to compare moving regions and steady controls. Sample beyond one turning point and cover reduced motion and resume. A valid plan alone cannot establish that a Player showed the cue.
