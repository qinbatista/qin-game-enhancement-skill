# Unlit enhancement

Use this route for sprites, meshes, markers or overlays whose appearance must work without scene lighting. Keep the current pipeline and material family. Do not introduce Light components, light baking, shadow maps, lit material conversions or a dependency on bloom.

## Shape the target

Use silhouette, authored value groups, a local color ramp, edge masks and controlled motion. Paint depth with existing layers or a small contact shape. Keep any glow confined to its own graphic. Avoid cast light on neighboring objects. Keep sprite outlines, transparency, sorting, clipping and HUD contrast intact.

## Example — successful shield block

At the same blade contact as the [lit example](lit.md), the flat shield merges with the paving. Preserve the current palette, pose, weapon contact and the second enemy's wind-up.

> Keep the flat graphic style. Simplify the pavement values directly behind the shield. Draw a narrow cream crescent inside the struck edge, with two tapered outward flecks at contact. Keep the next enemy's silhouette clear. No light spill, new shadows, lens effects or changes to the HUD.

After generating the frame, map the differences using the [implementation index](../SKILL.md#index-the-differences).

| Cue | Candidate and proof |
| --- | --- |
| Shield reads against the paving | Check the sprite value groups and existing layer tints. Change only the competing region. Preserve other instances and atlas borders. |
| A crescent follows the shield | Use an authored mask and an instance-local unlit color pulse. Test the flipped pose and reset the pulse on cancel or reuse. |
| Block lands | Drive the recoil from the same confirmed block as the lit route. Use a short sprite or particle burst with a capped lifetime. A miss leaves no mark. |

Check against bright and dark backdrops at play size. Verify with lighting and bloom absent in an isolated replay, preserving the game configuration. Check transparent overdraw, sorting against nearby actors, pooling and the next input window. If the burst hides a threat, shorten or remove it before increasing contrast.
