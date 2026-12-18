# Lit enhancement

Use this route for surfaces that already respond to scene lights or baked lighting. Identify the receiving renderer, material, light source and layer before proposing a change. For mixed scenes keep overlays on their own [unlit route](unlit.md).

## Shape the target

Keep the scene's established light direction and time of day. Separate the subject from the closest competing value. Favor a small readable area on the action side, preserve contact shadows and leave the next threat visible. Reserve the brightest accent for the confirmed event. Avoid a full-screen exposure change.

## Example — successful shield block

At blade contact, the shield blends into a bright courtyard and the player cannot tell a block from damage. Keep the shield pose and the second enemy's wind-up fixed.

> Keep the existing sun and stone shadows. Quiet the brightest paving immediately behind the shield. Catch a narrow warm reflection on the struck metal lip and a few short sparks pointing away from the contact. Keep the second enemy's raised weapon clear. Leave the HUD unchanged.

After generating the frame, map the differences using the [implementation index](../SKILL.md#index-the-differences).

| Cue | Candidate and proof |
| --- | --- |
| Shield edge catches the sun | Check the lit material, normal response and smoothness mask. Rotate the subject in a controlled replay. The highlight should follow the surface and light. |
| Reflected light reaches adjacent armor | Check light layers and receivers. Use a bounded local accent only if nearby surfaces must respond and the device budget permits it. Compare the same shot with that contribution disabled. |
| Block lands | Bind a short shield recoil and sparse outward sparks to the confirmed block event. A miss produces neither. Keep the recovery inside the existing action timing. |

For a 2D lit sprite, check the active 2D renderer, affected sorting layers, blend style and normal input. For a mesh, check the material pass, shadow reception and baked versus dynamic contribution. Preserve baked scenery unless a bake change is in scope.

Verify the cue in light and shade, with overlapping actors and at the lowest supported quality. Check additional light passes, shadow cost and clipping of the bright region. If a light is too expensive, keep the accent on the shield through the material and explicitly drop the spill.
