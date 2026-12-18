# Lighting a set of related screens

Let the host enumerate its states and decide which pages require new artwork. A single reference describes one state's evidence. It does not limit production to one page. Before generation agree on composition, the dominant light and the secondary source, their direction, colour, relative strength, receivers, keep-clear areas and the intended contrast at the important event. Carry those decisions into each art prompt. Retain usable highlights and shadow detail. Keep transient flashes, rain, deposits, payout text and selection glow out of shared source textures.

Use [the frame map](one-image.md) per state. Record whether a changed surface uses the same native, placement, material, animated joint or a new visual state. Hand the host a map from the specific source digest to bind points and probes. Keep the shared source ID when a surface recurs. Give modal overlays a foreground-only plan. Identify which underlying animation pauses, which fixed controls stay readable and where lighting resets.

## Portable Canvas implementation

For a lit scene, supply keyX/keyY, keyColor and intensity in the 1600 × 900 top-left frame. An authored second light adds fillX/fillY, fillColor, fillIntensity and fillRadius. The receiver converts both to the same projection. Keep the sources separated and check both independently. An unlit scene clears dynamic light fields and preserves source colour. A legacy receiver without a second light can use its existing lamp. Measure the result on actual art.

The stock surface caches its normal target per shared texture. Rebuild it after target loss and release it with the receiver. Deposit and AccumulationRate control appearance and growth separately. ApplyResponse can update lightweight uniforms once per active material. Use the optional canvas.install response filename for a game-owned include in Assets/Game. This file declares QIN_RECEIVER_LIGHT, ReceiverLight and ReceiverInspect. Never edit the cached portable Shader to store one game's paytable, signed masks, event rules or reward thresholds. Leave the include unset for receivers without a response.

Check direct and reflected highlights separately, the combined key and fill, a regular event, the high-priority event, cancellation, recovery, reduced motion and a cold first use. Keep [both render paths](portable-vfx.md) functional. Portability means equivalent information, event timing and cleanup, with fewer particles or cheaper shading where required. Record the target actually exercised.
