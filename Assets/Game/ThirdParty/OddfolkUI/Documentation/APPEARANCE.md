# Appearance profile and game integration

## One shared visual system

`OddfolkAppearanceProfile` is a designer-owned ScriptableObject. The Setup window copies the bundled default to your folder, then builds a sibling `.uss`. The profile holds a serialized reference to that stylesheet, so Unity includes it as a dependency. No runtime USS parser, networking, new package dependency, PlayerPrefs write, scene auto-open, Build Settings edit or global-audio write is introduced by the profile.

Profiles and generated stylesheets must live under Assets, outside `Assets/OddfolkUI`. The builder refuses vendor destinations and unrelated pre-existing `.uss` files. Keep the profile and stylesheet together when copying; rebuild after duplicating or renaming a profile. Never edit the generated stylesheet by hand. Changes to color/frame/font fields need an explicit rebuild and a Play Mode restart; backgrounds and sound references reload with the host.

The default has exact authored theme values and the existing image/font/sound references. Unchanged roles emit no overrides. Existing scene GUIDs and serialized fields remain valid, and leaving the new profile fields empty follows the original path. `OddfolkSkin.Ember = 0`, `Moss = 1`, `Dusk = 2` remain the serialized theme identities.

## Inspector fields

| Field | Effect |
| --- | --- |
| Game Title | Literal title for the main menu; line breaks are allowed. Kept across interface-language changes. Empty/whitespace uses the localized `titleLabel` catalog entry instead. Restart the controller after editing. |
| Game Emblem | Transparent, tightly cropped Texture2D for the menu and window headers. Keeps original colors/aspect ratio, including in High Contrast. Null restores the bundled moth. It stays within its owning UI root. |
| Title / Settings / HUD Background | Replaces the corresponding controller illustration when Use Scene Backdrop is enabled. Null retains the bundled fallback. |
| Lantern / Mist / Dusk · Accent, Accent Hover | Shared primary, selected, slider/progress and selection roles. A custom accent uses the existing neutral painted brush so baked amber does not hide it. |
| On Accent | Primary/selected label and icon ink; choose this with the accent for contrast. |
| Override Control Neutrals | Optional per-theme group for Idle Control (unselected radio/toggle), Muted Track, Disabled Control/Ink, Control Paper, Thumb Edge and Quiet Hover. Enable only when replacing the full neutral palette. Old profiles keep authored defaults while this is off; High Contrast bypasses these overrides. Rebuild the stylesheet after editing. |
| Text / Muted | Shared text roles across native controls, panels, HUD and notices. Original per-scope colors stay intact until you edit a role. |
| Focus | Shared native/drawn focus roles. Keep it readable against every surface. |
| Panel | Shared panel/scrim surfaces. A custom panel color uses a colored surface with the existing painted frame rather than an unchanged baked image. |
| Frame | Per-theme material and control edge color, including alpha. With a separate Window Frame Style this also colors the replaceable window rim; alpha 0 hides it without hiding the panel. Original follows the theme's default decoration. |
| Window Frame Style | Original (theme default: gold for Lantern/Dusk, violet brush for Mist), Brush (neutral painted edge), Double Line (two fine rounded strokes), None (material only), or Custom Texture (your transparent frame). Applies to windows, glass tint surfaces, HUD reading panels, notices and map captions through shared paint owners. |
| Custom Window Frame / Slice / Corner Size | Custom Texture only. Saved Texture2D, symmetric source corner fractions X/Y (0.01–0.49), and corner size in UI units (4–64). Does not change padding or geometry. |
| Custom Frame Body Inset / Radius | Custom Texture only. X/Y insets are fractions of the full source canvas, measured to the inside edge; each must be smaller than its corresponding Slice. Radius rounds the body inside the frame (0–64 UI units). Matches the panel fill to transparent padding/corners without moving content. |
| Divider Style / Custom Divider | Original (theme default: gold for Lantern/Dusk, violet for Mist), Brush, Line, None, or a saved transparent horizontal Texture2D. One shared setting for horizontal separators; None keeps their spacing. |
| Divider | Per-theme color and alpha for Brush, Line and Custom Texture separators. Independent of Frame/Accent; white preserves a custom image's own colors. |
| Artwork Tint | Multiplies illustrated panel artwork, including its baked frame. White preserves original pixels. It does not selectively recolor an illustration. |
| Display / Body / Strong Font | Source-backed Underdog Regular / Golos Text Regular / Golos Text SemiBold. Null uses the kit's role. Copied assets of these faces are allowed; synthetic bold/italic or other families are rejected. PanelTextSettings remains host-owned. |
| Sound Palette | Optional UI cue palette. Null retains the host's existing palette. No AudioListener or mixer parameter is changed. |

High Contrast intentionally bypasses custom normal-theme color markers. The complete original High Contrast rules, including local panel/menu/notice roles, remain active. Fonts and backgrounds still require review. This is not an automatic contrast certification.

For stylesheet customization, quiet actions and Settings tabs share `--of-subtle-button-hover` with Done. Scene actions use the opaque `--of-surface-hover` role so artwork cannot reduce label contrast. Lantern's baked amber brush uses `--of-amber-hover-tint` and `--of-amber-pressed-tint`; these multiply its source pixels. Changing Accent/Accent Hover in a profile selects the neutral brush instead, which follows those color roles directly.

The builder emits the existing `--of-*` color tokens. Native USS and `OddfolkStyleTokens`/Painter2D consume them together. Profile markers are applied directly to the owned tree and stop at another `.odd-root`; they never use a wildcard descendant rule spanning independent scopes. Popup ownership is copied only for a native dropdown created by that scope, and removed on detach/disposal. Profiles do not change control sizes, tab positions, window bounds or notice placement.

## Replace the golden window frame

1. Open your own copied Appearance Profile. Set **Window Frame Style** to **Brush** or **Double Line**.
2. Set **Lantern / Mist / Dusk → Frame** to the desired color. Use alpha around 0.7–1 for a visible decorative rim; the original defaults use quieter control-edge alpha. Each theme can use a different pigment.
3. Build / refresh the profile stylesheet, then restart the copied sample. A mint Accent does not automatically change Frame: these are separate roles.
4. Keep **Artwork Tint** white to retain the painted material. Choosing a separate frame samples the border-free interior of the bundled panel, then draws the new edge over it. It does not recolor or overwrite the original texture. Changing **Panel** instead gives a flat colored material.

For your own art, choose **Custom Texture** and assign a neutral/white RGBA frame stored outside the kit. Use a transparent center and neutral border pixels if you want accurate tinting. Set the symmetric X/Y slice fractions so each corner stays inside its corner region; Corner Size controls their displayed size. The renderer omits the center cell and stretches only edge strips. It is a nine-slice frame contract, not support for arbitrary asymmetric illustrations. A colored texture is multiplied by Frame; choose white Frame to preserve its colors. No Read/Write setting is required or changed.

None removes the decorative window rim. Original restores the bundled theme default and is the default for existing profiles. Frames are non-picking decorations; control hover/selection/focus remain independent. High Contrast uses the protected original accessibility treatment. Header illustrations and moths remain separate artwork.

The surface ends inside the visible frame, rather than filling its transparent canvas margin. Brush, Double Line and None share body bounds. Custom frames expose Body Inset and Body Radius because source padding is not necessarily the visible outline. The defaults match the bundled brush. For a frame painted right at the image edge, use zero Body Inset; adjust Radius to its inner corners. The body material stays anchored while this clipping changes.

## Customize the horizontal separators

Choose **Divider Style → Brush** for a softly painted line and small center diamond, or **Line** for a fine rounded stroke. Set **Lantern / Mist / Dusk → Divider**, then rebuild the profile stylesheet and restart Play. The original Mint Brush example preserves the gold moth; use **Game Emblem** to replace it independently.

**Custom Texture** accepts a tightly cropped, centered, horizontal RGBA image; it stretches into the existing divider slot (14 UI units high). Keep transparent corners and neutral/white art for predictable tinting, or choose white Divider to retain its colors. A full illustration sheet with large empty margins needs a prepared crop before use. The builder rejects unsaved/missing texture references. **None** hides decoration without collapsing the slot; **Original** restores the theme default. High Contrast restores its protected decoration and independent nested scopes keep their own profiles.

Mist uses shared violet frame/divider pigments and renders the bundled moth in violet. It preserves the light paper material and existing layout. Background scenery and a supplied **Game Emblem** keep their original colors. These defaults apply to each owned root and restore when switching back to Lantern; they do not recolor independent nested scopes.

## Public integration

The optional `Assets/OddfolkUI/Samples/WorldExamples` folder contains **Moss and Copper** and **Moonwake** copied scenes, two personal profiles and four generated illustrations/emblems. Open either scene to see a different game identity using the same controls and fonts. Copy the scene and profile into your own folder outside Assets/OddfolkUI, assign that profile through Setup, then rebuild its stylesheet. Bundled profiles are protected from direct rebuilding. The scene and profile are saved assets, not a capture-only runtime override. These fictional examples demonstrate customization; they are not additional shipped game systems or additional player-selectable themes.

When Settings or a confirmation is open over an illustrated title screen, the menu underneath is hidden without changing its layout. The background remains visible, so Mist does not reveal a pale blurred menu rectangle. Closing the foreground window restores the menu. Gameplay and pause keep their existing context.

- Controller: assign **Appearance Profile** in Inspector. It owns applying/removing that stylesheet as its view enables/disables. The attached `OddfolkUISounds` reads its palette without rewriting its serialized explicit palette.
- Component controls: `new OddfolkComponentScope(host, preferences, profile)`. The existing two-argument constructor remains valid. `ApplyDesignProfile(profile)` swaps designer styles. `ApplyAppearance(preferences)` changes presentation preferences without persistence. After adding controls, call `RefreshStructure()` so new native internals receive the owned markers and paint layers.
- Expedition: mount normally, then call `view.ApplyDesignProfile(profile)`. Its existing optional art resolver supplies background/map/item art by world; the profile's three controller backgrounds do not replace world content. Apply the same profile to the close/reopen scope.
- Standalone UI sounds: assign `OddfolkUISounds.AppearanceProfile`, or keep using its existing `Palette` property. With an explicit profile assigned, its sound palette wins; if that profile has no sound palette, the explicit Palette is used (the controller profile is not consulted). With no explicit profile, the controller profile sound palette wins when present, otherwise Palette is used. Set Sounds Enabled false for silence.
- Your custom root: call `profile.ApplyTo(root)` after attaching the kit's stylesheets; after changing structure or theme classes call `profile.RefreshScope(root)`; call `profile.RemoveFrom(root)` when unmounting. Use one owner per root. Independent nested roots are skipped by the parent and reset kit token defaults locally; their own optional profile can override these defaults. Painter token lookup stops at the nearest `.odd-root`. Keep native color rules scoped to the same owner; descendant-wide overrides can leak into an independent nested view. Attached-panel scope isolation is covered by the R10 suite summarized in [COMPATIBILITY.md](COMPATIBILITY.md).

## Hook a game button

1. Copy the sample scene outside the kit and disable `OddfolkDemoDriver`.
2. In Inspector, connect `StartRequested` to a method on your own game adapter. That method starts/loads the game and handles pending/error/cancel itself.
3. After the operation succeeds, call `controller.ShowGame()`. The request is not evidence of a successful load.
4. Use `SetSaveAvailable` and `SetHud` to display actual game state. `ShowNotice` can present a failure and an explicit recovery action.
5. Subscribe/unsubscribe on enable/disable. Wait for `ViewReady`, or bind immediately if `IsReady` is already true. Dispose standalone scopes on disable.

`OddfolkIntegrationExample` shows the controller API with memory-only data. Optional Agent Samples separate their state/adapters from views and show pending/error/retry/confirmed results. They are teaching examples, not a save system or payment integration.

## Player settings are a separate operation

Apply in the in-game settings window commits preferences. Cancel/close/Escape rolls an unsaved preview back to the latest commit. `SettingsPreviewChanged` is presentation-only. Profile building and component-workbench preview do not call `OddfolkSettings.Save()` or PlayerPrefs. Existing pause/audio opt-ins remain on the controller; do not enable them when your game already owns those systems.

## Validate your customization

R10 has native Editor and standalone Player validation, including generated profile colors, icon foregrounds, explicit frame alpha and independent scope ownership; exact results and limits are in [COMPATIBILITY.md](COMPATIBILITY.md). Those results cover the bundled implementation, not every replacement asset or palette.

After changing a profile, open your copied Demo scene, choose the theme you changed and check a primary button, quiet button, selected tab, disabled action and focus state. Confirm that icons and labels both remain readable. Switch to High Contrast and verify that your new background remains suitable. Try ordinary/largest text, your supported locales and 1280×720 / 800×900. Reopen the host once and confirm the profile is still assigned.

Audio checks against your actual listener/mixer, physical input and a new buyer's timed first-use run remain separate. The 10–15 minute route in the quick start is an estimate; it is not a guaranteed installation time.
