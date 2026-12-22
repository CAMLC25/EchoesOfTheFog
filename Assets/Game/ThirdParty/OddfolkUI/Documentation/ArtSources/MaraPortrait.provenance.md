# MaraPortrait production asset provenance

Date: 2026-10-14
Generator: built-in ImageGen edit; transparent_background=true. One attempt, successful. No CLI/API fallback.
Reference JPEG viewed before editing: [original local path omitted]/05-lantern-dialogue.jpg
Tool-reported generated output: [original local path omitted]/exec-bd4134a7-a37f-4dc3-9ede-1418e2edb299.png
Workspace PNG is a byte-for-byte copy of that output; generated original and reference preserved. No source texture, runtime file or Unity source edited.
Preview: MaraPortrait.preview.jpg, prepared with user helper at quality90 / 4:4:4, no upscaling, alpha flattened onto white only for JPEG inspection.

## Inspection

JPEG inspected separately at full 1024 x 1536. Recognisable Mara face and rightward gaze, silver braid, olive hood/cloak, leather strap and brass leaf brooch retained. Bust fills the portrait canvas, hood top and braid are not clipped. No UI/text/frame/scenery. Lower clothing has a soft irregular painted fade into alpha. Clean transparent outer margins and all four corners verified. The alpha maximum is254 rather than255; the source has not been normalized or otherwise edited. Generative recreation is not claimed to be a pixel-identical crop of the reference.

## Measured file and alpha data

```json
{
  "path": "[original local path omitted]/MaraPortrait.png",
  "size": [
    1024,
    1536
  ],
  "mode": "RGBA",
  "alphaRange": [
    0,
    254
  ],
  "fullyTransparentPixels": 475217,
  "totalPixels": 1572864,
  "pixelsAlpha248OrAbove": 972611,
  "cornerAlpha": [
    0,
    0,
    0,
    0
  ],
  "outerBorderAlphaRanges": [
    [
      0,
      0
    ],
    [
      0,
      1
    ],
    [
      0,
      1
    ],
    [
      0,
      0
    ]
  ],
  "visibleAlphaBoundsTopLeft": [
    19,
    58,
    1007,
    1484
  ],
  "sha256": "7027dc3782af5e4a49616d4a86352ccb091a0cf190778dc3814ab67a70313e20"
}
```

## Exact prompt

Use case: background-extraction.
Asset type: ONE production transparent portrait sprite for a native Unity game dialogue window.
Input role: the supplied JPEG is the approved Lantern dialogue concept. Its existing left-side portrait of Mara is the precise extraction/recreation target. Do not redesign her.
Primary request: isolate and recreate ONLY Mara as a large close bust on true transparent alpha, from hood top to mid-chest, matching her face, pose, clothing, braid, brooch and painterly gouache treatment from the supplied concept.
Identity invariants: the same older human woman, recognisable kind face, warm olive/tan complexion with natural mature lines, calm expression, grey-silver side braid over her left shoulder, olive-green hood and layered cloak, brown leather shoulder strap, small brass leaf brooch on the chest. Head remains turned slightly toward the viewer's RIGHT, with her eyes looking right toward dialogue text. Preserve her age, facial proportions, nose, eyes, mouth, hood silhouette and pose. Do not make her younger, glamorous, grotesque, elven, cartoon-like or a different character.
Lighting and paint: same warm amber light from the right, cooler plum/olive shadows, broad restrained hand-painted gouache facets, soft natural painterly edge details. Keep the supplied concept's illustrated realism.
Framing: portrait 2:3 canvas, requested 1024 x 1536 pixels, at least 768 x 1152 if supported. Mara fills roughly 90% of the canvas height and most of the width; this will be shown in an approximately 280 x 430 game UI slot. Keep the full hood top, face, braid, brooch and both relevant shoulders visible with small clear transparent margins. Close bust only, not a small full-body figure.
Transparency and lower edge: true transparent surroundings on every side. The lower mid-chest edge should dissolve softly into irregular hand-painted brush transparency, like the approved portrait fading into its dialogue panel. No hard rectangular crop at the bottom. Keep face and clothing opaque where painted; alpha fade belongs only at the outer/lower brush edge.
Remove ALL scene and UI: no dark plum panel, forest, lantern, gold border, lettering, buttons, icons, moths, sparkles, watermark, frame, portrait medallion, background color or checkerboard. No white paper. Only the portrait and its own clean alpha.
Do not add props or change the costume. Preserve the target character's recognisable portrait composition and viewing direction.


Absolute workstation paths are shortened to original filenames. Exact records remain in the full delivery Review/Baseline/ArtSources. This does not verify rights.
