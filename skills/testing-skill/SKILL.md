---
name: testing-skill
description: Verify the Qin Game Enhancement workflow, route selection and handoff from Qin Unity.
---

# Enhancement checks

| Purpose | Level | Owner, runner and pass condition |
| --- | --- | --- |
| Skill discovery | 1 | Run Skill Creator's `scripts/quick_validate.py` on the repository root. Check [the picker](../../agents/openai.yaml) names the [entry](../../SKILL.md). |
| Select the correct guide | 2 | Use the packaged Qin Unity `unity-effects-skill/scripts/enhancement_link.py` with `read`, `lit` and `unlit`. Compare its UTF-8 output with the corresponding source files. [Qin Unity integration tests](https://github.com/qinbatista/qin-unity-skills/blob/master/.agents/skills/testing-skill/tests/test_enhancement_link.py) own first use and edit protection. |
| Map a block and a miss | 2 | Walk the [lit shield](../../references/lit.md) and [flat shield](../../references/unlit.md) through the same impact. Require a receiver check for spill and no added lights in the flat version. For a lit shield plus an unlit HUD, produce one target. A still cannot verify contact timing. With no frame or accessible game, request the capture. |
| Verify gameplay changes | 2 | Use the receiving game's runner for [native replay](../../SKILL.md#verify-in-play). Compare a block and miss at the same viewport, check reset and report measured costs. Keep these inputs and results with the game. |

Use [one-image direction](../../references/one-image.md) for landmark decisions, portable Canvas templates and playback probes. Run `python -B -m unittest discover -s skills/testing-skill/tests` with Pillow and NumPy. Verify source identity, missing bindings, stable controls, package GUIDs and native replay in the receiver.

For [paired VFX](../../references/portable-vfx.md) run the portable bank tests, then the receiver’s Unity and WebGL suites. Compare normal, missing-bundle and constrained-device traces. Verify the installed launcher with the `vfx` action.
