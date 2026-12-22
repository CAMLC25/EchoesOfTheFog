# ApprovedDuskPanel production material provenance

Date: 2026-10-14
Generator: built-in ImageGen edit; transparent_background=true. One successful attempt. No CLI/API fallback and no additional regeneration.
Geometry source: [original local path omitted]/ApprovedPanel.png, inspected through its existing ApprovedPanel.preview.jpg.
Palette reference: [original local path omitted]/07-dusk-settings.jpg, previously inspected.
Tool-reported generated output: [original local path omitted]/exec-e45bdfc6-0594-4f0f-9549-1bce8b04277c.png
Workspace PNG is a byte-for-byte copy of the generated output. Original source texture, generated PNG and reference remain untouched. No Unity/runtime source edited.
Preview: ApprovedDuskPanel.preview.jpg, created by the user's JPEG helper, quality90 / 4:4:4, alpha flattened onto white only for inspection.

## Inspection and limitations

Full-detail JPEG inspected. Deep aubergine/indigo painted-paper body with an empty quiet center. Worn cool lilac-silver edge replaces the source's golden border; no warm gold/orange edge line, controls, icons, lettering or new ornamental motif observed. Transparent exterior preserved and dimensions remain1448 x1086.

ImageGen did NOT preserve the original alpha channel exactly. The visible contour differs by approximately2–5 source pixels at its outer bounds; alpha-threshold128 silhouette IoU is0.9882154845. Per-pixel alpha differences include small opacity changes inside the panel; mean absolute alpha change is3.0176442/255. The source PNG was not deterministically masked, resized, recolored or otherwise altered after generation.

This difference was reported to the integrating parent before delivery. Parent accepted the small contour drift as a separate theme material subject to Player inspection, with shared layout unchanged, and explicitly instructed no further generation for exact-alpha matching. This acceptance is a scoped integration decision, not a completed Unity or user art acceptance check. Parent owns import and Player review.

## Measured comparison

```json
{
  "path": "[original local path omitted]/ApprovedDuskPanel.png",
  "size": [
    1448,
    1086
  ],
  "mode": "RGBA",
  "alphaRange": [
    0,
    255
  ],
  "sha256": "e4cec441fba82fb992f21d1095674e997b08cd9a0580f62839437c3cfe27fb3f",
  "source": "[original local path omitted]/ApprovedPanel.png",
  "sourceSha256": "124febc9f5da22e99e1516ea81de6053991cc605e49e13a09a70ba59a1d736c4",
  "sourceVisibleBoundsAlpha8": [
    35,
    41,
    1414,
    1046
  ],
  "outputVisibleBoundsAlpha8": [
    33,
    36,
    1417,
    1051
  ],
  "alphaIdentical": false,
  "differentAlphaPixels": 720532,
  "meanAbsoluteAlphaDifference": 3.0176442009299675,
  "silhouetteIoUAlpha128": 0.9882154845467614
}
```

## Exact prompt

Use case: precise-object-edit.
Asset type: ONE production transparent UI panel texture, Dusk theme color/material variant.
Input roles: Image 1 is ApprovedPanel.png, the exact production geometry and alpha target. Image 2 is the approved Dusk Settings screenshot, palette/material reference ONLY; do not copy any controls or text from Image 2.
Change ONLY Image 1's painted color palette/material to match the Dusk panel in Image 2. This must stay the SAME panel: same 1448 x 1086 canvas, same rectangular painted area bounds, identical rounded corners, border width, uneven wear, every brush-stroke edge position, transparent margins and existing alpha silhouette. Do not scale, recenter, crop, stretch, add padding, redraw geometry or introduce a new frame design.
Color changes:
- deep rich aubergine/indigo painted-paper body, matching the calm dark panel in the Dusk reference;
- replace every warm GOLD/ORANGE edge line and fleck with worn cool LILAC-SILVER paint. The trim should feel softly moonlit, desaturated lavender-silver, never bright white;
- harmonize subtle inner pigment/grain to cool plum/indigo. Preserve the existing quiet brush texture rather than adding a new pattern;
- absolutely no gold, amber, orange, copper or brass line remains anywhere on this panel.
It is a flat hand-painted game panel surface, not a metal sign, 3D bevel, glass web card or ornate new border.
The center remains an empty quiet uninterrupted dark painted-paper area with no object or graphic. Do not add moths, lettering, UI controls, dividers, symbols, corners, flourishes or decorative motifs.
Alpha preservation is mandatory: preserve true transparent outside margins and the exact existing painted contour/antialiasing. The panel itself remains filled. Never flatten onto black, white, checkerboard or any background. No glow or cast shadow outside the existing silhouette.
Output only the recolored same panel, 1448 x 1086, same 4:3 aspect ratio, true alpha transparency.


Absolute workstation paths are shortened to original filenames. Exact records remain in the full delivery Review/Baseline/ArtSources. This does not verify rights.
