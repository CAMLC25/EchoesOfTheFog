# ApprovedHudBackground production asset provenance

Date: 2026-10-14
Generator: built-in ImageGen edit; transparent_background=false. One attempt, successful. No CLI/API fallback.
Reference JPEG viewed before editing: [original local path omitted]/02-lantern-hud.jpg
Tool-reported generated output: [original local path omitted]/exec-4d34db9e-2d75-4d8b-9c8f-83b95bb7f12a.png
Workspace PNG is a byte-for-byte copy of that output; generated original and reference preserved. No existing runtime/source texture overwritten. No Unity source edited.
Preview: ApprovedHudBackground.preview.jpg, prepared with user's helper, JPEG quality90 / 4:4:4 and no upscaling.

## Inspection

Full-detail JPEG inspected. All HUD elements are removed: top-left cards and decorative strokes, Pause control, lower-left quickslots/seed label, lower-right buttons. No text, symbols, panels, bars or frame ghosts observed. Central path and fence remain, with the distant lit village, tall tower, lake, mountains, twilight sky, conifer forest, framing trunks/leaves, wildflowers and the right-hand rock/amber lantern/butterflies. Removed UI regions contain continuous painted scenery. Exact framing and original dimensions are retained; this is a generative reconstruction rather than a claim of identical pixels outside UI masks.

## Measured file data

```json
{
  "path": "[original local path omitted]/ApprovedHudBackground.png",
  "size": [
    1672,
    941
  ],
  "mode": "RGB",
  "alphaRange": null,
  "sha256": "ea89e615a7706d44e5874968851c1bcd6de77bf9e8e8c2f870c9d24ba1014218"
}
```

## Exact prompt

Use case: precise-object-edit.
Asset type: ONE production opaque game background painting, to sit behind a native Unity HUD.
Edit target: the supplied approved Lantern HUD concept JPEG.
Primary request: remove EVERY HUD/UI element and reconstruct the painting naturally behind them. Do not redesign the scene. Output only its clean background artwork.
Remove completely:
- both dark upper-left information panels, their borders, all headings, numbers, text, progress bar, lantern thumbnail, moth, stars and decorative divider;
- the small upper-right Pause button, pause symbol, label and border;
- the lower-left Seeds label, leaf symbol, divider and all three inventory/quickslot cards including their lantern/key/pouch illustrations, numbers, labels, check mark and borders;
- both lower-right action buttons, all labels, their leaf/reset icons, colored fills and borders.
After removal there must be ZERO UI text, letters, numbers, icons, slots, panels, bars, borders or decorative UI strokes anywhere.
Hard scene invariants: retain the exact existing landscape composition and painterly gouache brushwork. Preserve the CENTRAL winding earth footpath from the bottom foreground toward the distant village; preserve the same wooden fence on its left, dark framing tree trunks and overhead foliage, wildflowers and grasses, conifer forest, distant village with warmly lit windows and its tall church tower, reflective lake below the village, layered purple mountains and twilight orange/lavender sky. Preserve the large AMBER SCENE LANTERN sitting on the right-hand rock, its size, location, handle, silhouette and light. This large real lantern is part of the scene and MUST remain; only the small HUD lantern icons disappear. Keep the two luminous gold butterflies beside the scene lantern.
Reconstruct the hidden background in the removed UI areas: continuous dark tree bark/foliage under the top-left cards, foliage under the top-right Pause button, naturally continuous foreground plants and path edge under the lower-left quickslots, and rock/grass/flowers under the lower-right buttons. No rectangular ghosts or blank patches.
Keep the same quiet dusk atmosphere, warm highlights and cool deep forest shadows. Do not change framing, shift the lantern, enlarge the village, reroute the path, add characters, animals, props, a moon or extra lights.
Opaque landscape 16:9, requested same input dimensions 1672 x 941 or equivalent 16:9. No transparency, no poster text, no watermark, no new interface. A clean seamless scene plate matching the approved image.


Absolute workstation paths are shortened to original filenames. Exact records remain in the full delivery Review/Baseline/ArtSources. This does not verify rights.
