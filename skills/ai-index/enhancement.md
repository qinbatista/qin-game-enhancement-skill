# Gameplay enhancement

Review each state of a multi-screen game, preserving the host inventory and shared art. Define [key and fill lights](../../references/dual-light.md) before generation.

[Choose the weak cue](../../SKILL.md#find-the-weak-cue) and select [lit](../../references/lit.md) or [unlit](../../references/unlit.md) per draw. Mixed scenes share one [target frame](../../SKILL.md#generate-one-target-frame). The [implementation index](../../SKILL.md#index-the-differences) links observations to verified scene bindings or explicit lookup targets. Check event timing in the game with the [test map](../testing-skill/SKILL.md).

Use [one-image direction](../../references/one-image.md) for landmark decisions, portable Canvas templates and playback probes. Run `python -B -m unittest discover -s skills/testing-skill/tests` with Pillow and NumPy. Verify source identity, missing bindings, stable controls, package GUIDs and native replay in the receiver.

[Paired effects](../../references/portable-vfx.md) own event timing, on-demand Local groups and CPU fallback. Test both platform keys in Unity and replay missing-content recovery in the receiving player.
