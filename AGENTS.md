# Qin Game Enhancement

Keep the [standalone daily updater](scripts/companion_update.py) aligned with Qin Unity's [launcher helper](https://github.com/qinbatista/qin-unity-skills/blob/master/unity-code-skill/scripts/companion_update.py). Both use the same per-checkout record. Keep offline, read-only and local edits safe.

The release covers the Skill, guides, scripts and Canvas templates. Use [VERSION](VERSION) as the release number. For each release, update it and the [README](README.md) label together. Increment the patch for fixes, the minor for compatible features or the major for breaking changes. Verify the two values match before pushing.

Use the [AI index](skills/ai-index/SKILL.md) to maintain this independent Skill. Write reusable guidance in English. Keep real game inputs and private evidence in the receiving project.

The [Skill](SKILL.md) owns the target frame and implementation index. Use [the test map](skills/testing-skill/SKILL.md) before delivery. Verify the installed Qin Unity handoff when changing paths. Keep the public branch on `main`.
