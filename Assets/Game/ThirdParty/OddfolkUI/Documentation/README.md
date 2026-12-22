# Oddfolk UI · Start here

A Unity UI Toolkit kit for game menus, settings, HUDs and reusable native controls. Includes Lantern / Mist / Dusk themes, three text sizes, High Contrast, Reduced Motion, bundled Underdog and Golos Text, replaceable UI sounds, and local English, Russian, Spanish, Brazilian Portuguese, French and German catalogs.

**R13-RC1 · unpublished release candidate · pav interaction.** The runtime was validated on **Windows, Unity 6000.5.8f1, URP 17.5.0 and D3D12**. Other versions, pipelines and platforms are not verified. The exact test scope and the separate final-package check are recorded in [Compatibility](COMPATIBILITY.md).

## Import → example → your look → your game

Allow about 10–15 minutes after Unity finishes importing. This is a planning estimate, not a measured promise for a new buyer. The steps below give you an editable scene and a personal appearance profile without changing the bundled examples.

1. In a separate compatible project, import the supplied `.unitypackage` with **Assets → Import Package → Custom Package** and keep the complete `Assets/OddfolkUI` folder. If using the source ZIP instead, copy `Assets/OddfolkUI` **and** `Assets/OddfolkUI.meta`, including every nested `.meta`. Preserve that path. Do not copy development Packages or ProjectSettings over your game. A source ZIP is an alternative installation format, not a `.unitypackage`.
2. After import, open **Tools → Oddfolk UI → Start Here / Setup**. Click **Validate imported kit** and check Console. This validates imported resources; it does not replace runtime testing.
3. Click **Demo**, then Play. Try Settings → language/theme/text size. Apply commits player preferences; Cancel, close and Escape discard only unapplied changes. Stop Play.
4. Click **Save editable copy of current scene…**. Save under `Assets/OddfolkUser` or your game's own folder, outside the kit.
5. Click **Create personal appearance profile…** and save it beside your scene. Select the profile in Inspector. Replace Title / Settings / HUD Background with your own imported image, or keep the bundled references. Edit a theme's Accent, Accent Hover and On Accent together so text stays readable. Click **Build / refresh profile stylesheet** after changing colors or fonts. A sibling `.uss` is generated beside the profile.
6. For sounds, click **Copy sound palette beside profile**. Replace a cue on that copy; missing clips are silent. Keep the palette assigned to your appearance profile. No global audio setting changes.
7. Select the UI GameObject in your copied scene. In Setup, choose your profile and click **Assign profile to selected UI host**. This assigns the existing controller/sample host and optional `OddfolkUISounds`. Save the scene, then Play again.
8. Disable `OddfolkDemoDriver`. In `OddfolkUIController`, wire **Start Requested** to your game's start/load method. Your game calls `ShowGame()` after success. Connect Continue / Return to Title / Quit the same way. If the game owns pause, disable **Manages Time Scale**; leave **Manages Master Audio** off when your mixer owns volume.

**Check your result:** your copied scene opens from your own folder; its UI host references your profile; your profile references its generated stylesheet; the changed accent/background appears after restarting Play. Exit Play before saving design changes. The profile does not replace player-selected theme/language preferences.

The same Setup window opens **Component Showcase** and **Expedition**. Optional adapter examples are under **Agent Samples**: Quest Journal, Shop and Abandon Confirmation. If a prepared adapter scene is absent, its command generates it in `Assets/OddfolkUserSamples`; it does not edit Build Settings. The shop uses demonstration data, not real payments or IAP.

If a scene command reports unsaved source assets, save or discard those edits yourself before trying again. Generation refuses conflicting paths and unsaved source assets instead of saving unrelated work. Keep your own scene/profile outside the kit; do not bypass these safeguards with a global save or reset.

## Customize safely

- Keep personal scenes, profiles, generated `.uss`, copied sound palettes and localization overrides outside `Assets/OddfolkUI`. Back them up before upgrades. Preserve vendor GUIDs.
- The profile emits only changed roles into the existing shared token system. Native controls, Painter2D faces, text, selection, focus and frames consume those same roles. The original local styles remain untouched when values stay at their defaults.
- High Contrast deliberately uses the kit's complete protected palette. Custom normal-theme colors do not override it. Review contrast after changing backgrounds or fonts.
- Illustrated art contains baked colors. Artwork Tint multiplies the whole panel image. Changing Panel replaces the panel image with a colored surface and textured frame; it is not selective recoloring of pixels.
- Profile colors/fonts are compiled to a local stylesheet by the Inspector button. Runtime does not compile USS. Build, save and restart Play Mode after design edits. Your generated stylesheet is a normal build dependency through the profile.
- [Appearance reference](APPEARANCE.md) explains fields, scope ownership, fonts, audio and integration. [Audio integration](AUDIO-INTEGRATION.md) covers optional routing. [Expedition](EXPEDITION.md) covers world art and data adapters. [Localization](LOCALIZATION_EN.md) describes catalog overrides.

## Runtime boundaries

Game saves, inventory, purchases, progression, camera control and loading belong to your systems. The view exposes requests and shows adapter-confirmed results. Demo progress is memory-only. Local UI preferences use PlayerPrefs only when the player applies settings; designer profiles never write preferences.

Listen to `ViewReady` / `ViewUnavailable`, bind immediately if `IsReady` is already true, and unsubscribe on disable. Use `CurrentSettings` / `SettingsApplied` for committed settings and `PreviewSettings` / `SettingsPreviewChanged` for presentation only. Do not save from the preview event.

`OddfolkComponentScope(host, preferences, profile)` provides standalone controls. Dispose on disable; call `RefreshStructure()` after adding/removing controls. Keep independently owned scopes outside the controller-owned root. `OddfolkExpeditionView.ApplyDesignProfile(profile)` styles its own root; its art resolver owns world illustrations.

The illustrated glass uses the supplied background image and Unity's native USS filter. It does not capture or blur your camera output or unrelated 3D/UI content. Native dropdown input, scroll and focus remain UI Toolkit-owned. The upper-right notice overlay may cover header/HUD content; it does not reserve layout space.

## Find your way around

| Folder under `Assets/OddfolkUI` | What it contains |
| --- | --- |
| `Generated` | Prepared Demo, Component Showcase and Expedition scenes and panel resources |
| `Runtime` | Controller, reusable components, themes, notices, settings and sample integration APIs |
| `Resources/OddfolkUI` | UXML, shared USS tokens, fonts and artwork |
| `Appearance` | Bundled default appearance profile; copy it through Setup |
| `Audio` | Replaceable sound palette, clips and their origin record |
| `Samples/FrameExamples` | Frame and divider styles; copy a profile outside the kit before editing |
| `Samples/WorldExamples` | Moss & Copper and Moonwake scenes, profiles, backgrounds and emblems |
| `Samples/AgentScreens` | Optional Journal, Shop and confirmation adapter examples |
| `Editor` | Setup, validation, profile builder and scene tools |
| `Documentation` | Integration, customization, compatibility and license references |

For UI copy, use the catalog override route in [Localization](LOCALIZATION_EN.md). For gameplay data, use the existing controller events or sample adapter interfaces. Avoid editing generated native control children or adding per-screen color overrides.

## Validate your integration

This runtime has automated Editor and standalone Player evidence; see [Compatibility](COMPATIBILITY.md). Test your own game adapters, replacement artwork/fonts, long strings and target devices. Physical mouse/keyboard/gamepad use, listening and final visual approval are separate from scripted checks. The kit does not promise platform support or first-use timing beyond the recorded validation.

Support: **pavinteraction.help@gmail.com**. Website and support instructions: https://pav-interaction.hiddencastleomg.chatgpt.site/support/. Include your Unity version and a short reproduction; never send passwords or private project credentials.

Licenses and provenance: [LICENSES.md](LICENSES.md). Keep both font families and their OFL notices. Русская инструкция: [START-HERE-RU.md](START-HERE-RU.md).
