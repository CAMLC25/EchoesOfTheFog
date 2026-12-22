# Oddfolk UI — compatibility and validation

## R13-RC1

Targeted and previously exercised configuration: **Windows, Unity 6000.5.8f1, URP 17.5.0, D3D12**. Native Unity UI Toolkit; this is not uGUI, an Unreal Engine plugin or a complete game.

The supplied RELEASE_VERIFICATION.json records this exact candidate's source identity, Editor tests, exported .unitypackage, clean buyer import, customization and standalone Player checks. Earlier R10 package checks do not certify R13. This document deliberately avoids carrying old test totals forward.

Other Unity versions, Built-in/HDRP, macOS/Linux, mobile, consoles and WebGL have not been validated. Physical gamepads, touch, screen readers and 200% OS scaling are not certified. Automated event/geometry checks and screenshot sequences are distinct from physical-input, listening and artistic acceptance.

## Included behavior

- Main menu, HUD, pause, settings, confirmation and native reusable components; optional Expedition and adapter examples.
- Lantern / Mist / Dusk, High Contrast, Reduced Motion and three text sizes. These features are not accessibility certification.
- Settings preview immediately; Apply persists without closing; Cancel, close and Escape roll back unapplied changes. Defaults changes the draft.
- Upper-right notification overlay and overlay scrollbars preserve layout. Notifications can cover underlying content.
- English, Russian, Spanish, Brazilian Portuguese, French and German. Editorial and glyph checks have been performed; native-speaker signoff is not claimed. No CJK, Hindi or RTL support.
- Underdog headings and Golos Text body/controls. Arbitrary added Unicode needs a coverage check; German capital ẞ uses the body-font fallback.
- Appearance profiles support title, emblem, backgrounds, role colors, fonts, sound palette, frames and dividers. Copy vendor profiles outside Assets/OddfolkUI before rebuilding them.
- Saved Moss & Copper / Moonwake examples use the same components with different game identities. They are fictional customization examples, not additional game systems.

## Integration limits

Game saves, loading, inventory, progression, purchases, networking and camera control belong to your game. Demo progress is memory-only. Profiles do not save PlayerPrefs; Apply saves local UI preferences.

The glass effect samples the assigned illustration and uses a native USS filter. It does not capture or blur arbitrary camera output. The product is intended for desktop landscape layouts; test replacement art/fonts, long text and your target devices.

All buyer assets are under Assets/OddfolkUI. Development tests, review tools, logs, Library, ProjectSettings and Packages are excluded. Preserve the folder path and all .meta files when installing or upgrading. Review Third-Party Notices.txt and LICENSES.md before redistribution.
