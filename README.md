# Qin Game Enhancement

[Version 1.1.0](VERSION)

Git installations [check for updates](scripts/companion_update.py) on first Skill use each local day. Qin Unity and direct Skill use share one check. A new commit on the official `main` advances a clean checkout by fast-forward only. Unchanged or offline installations keep working locally. Set `QIN_SKILLS_OFFLINE=1` to skip checks.

Turn one unclear Unity gameplay moment into a target image and a ranked list of changes. Start with a real frame. A short clip also makes it possible to check anticipation, impact and recovery.

[Open the Skill](SKILL.md) · [Lit example](references/lit.md) · [Unlit example](references/unlit.md) · [Implementation index](SKILL.md#index-the-differences)

## Try it with Qin Unity

Ask for a gameplay enhancement through [Qin Unity Skills](https://github.com/qinbatista/qin-unity-skills). For example, “This shield block looks like a hit. Keep the camera and combat timing. Show one better frame, then trace the changes to the game. The shield is lit and the HUD is unlit.”

From the installed pack, run `python3 -B unity-effects-skill/scripts/enhancement_link.py read` to read the current instructions. Use `lit` or `unlit` for the matching guide. The launcher reads this independent Git repository. The host's image editing tool generates the concept and the receiving game supplies native evidence.

Keep game captures, private assets and scene-specific decisions in the receiving project. This repository contains reusable guidance and examples.

Use [one-image direction](references/one-image.md) for landmark decisions, portable Canvas templates and playback probes. Run `python -B -m unittest discover -s skills/testing-skill/tests` with Pillow and NumPy. Verify source identity, missing bindings, stable controls, package GUIDs and native replay in the receiver.
