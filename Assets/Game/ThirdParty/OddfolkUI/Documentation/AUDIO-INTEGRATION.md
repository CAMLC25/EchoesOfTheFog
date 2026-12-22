# Oddfolk UI — UI sounds

`OddfolkUISounds` adds optional clip-based feedback to native UI Toolkit controls. The demos assign [Oddfolk Gentle UI.asset](<../Audio/Oddfolk Gentle UI.asset>), containing ten short WAV cues. Validation status is recorded in [COMPATIBILITY.md](COMPATIBILITY.md).

## Setup and replacement

Open a prepared scene through **Tools → Oddfolk UI → Open Demo / Open Component Showcase / Open Expedition**, then select **Oddfolk UI → Oddfolk UISounds**. In your own scene, add the component to the GameObject containing the intended `UIDocument`, assign a palette, and use your existing enabled AudioListener. The sound component does not create a listener.

| Inspector field | Effect |
| --- | --- |
| Palette | Replaceable AudioClip slots; an empty slot is silent |
| Sounds Enabled | Enables feedback from this component and mutes its current playback when off |
| Hover Sounds | Enables pointer-hover and keyboard-focus cues |
| Volume | Local gain, default 0.55 |
| Use Controller Volume | Follows live Master × Interface settings when a ready controller is on the same object |
| Output Mixer Group | Optional existing mixer group; the component does not create or adjust a mixer |

Choose **Create → Oddfolk UI → Sound Palette**, or duplicate the supplied palette. Assign your clips and put the new asset in **Palette**. Start with Click, Confirm and Back; use short, quiet cues for Hover and Adjust. Clips and permissions for replacement audio remain yours to manage.

## What plays

Buttons play Click, Confirm or Back according to their role. Toggles play ToggleOn/ToggleOff; user-operated sliders play Adjust; radio choices play Click. Hover and focus can play Hover. Success, Warning and Error are available for explicit game outcomes and are not inferred automatically.

Disabled controls do not activate. Use `SetValueWithoutNotify` for guaranteed silent model updates. Hover/focus and slider feedback are rate-limited, so very fast interactions can produce fewer cues than action callbacks. One owned 2D AudioSource plays the cues; a new accepted cue replaces the previous one, including a long custom clip.

Captured pointer interactions keep their input context through release, including a long stationary press or slider drag. A button action can still produce its accepted cue when the action itself disables the button. Programmatic model refreshes should continue to use the silent update path.

The controller's Music / Effects / Interface test buttons use separate reference samples. **Sounds Enabled** controls UI feedback, not those samples or your game's audio.

## Volume and pause ownership

With a ready controller and **Use Controller Volume** enabled:

`feedback gain = local Volume × preview Master × preview Interface`

Settings changes preview immediately. Zero on either slider mutes feedback; **Cancel**, close and Escape restore the latest committed values. **Apply** commits the draft and leaves settings open, with Apply disabled until another change. Apply also stops the reference sample clip. Component Showcase and Expedition do not have a menu controller, so their component uses its own volume/on-off controls plus existing listener/mixer attenuation.

Leave the controller's **Manages Master Audio** off when your audio system owns global volume. If the mixer already applies the same Master/Interface controls, turn **Use Controller Volume** off to avoid applying them twice. Feedback can play while the listener is paused; the component does not change `AudioListener.pause`.

Game audio routing is separate and explicit. If needed, register only intended sources through `OddfolkUIController.RegisterAudioSource` after `ViewReady`, re-register after re-enable, and unregister when your ownership ends. Do not apply the same gain through both source routing and a mixer.

Registered sources and the optional managed AudioListener follow the live draft, including focus mute, then return to the latest commit on cancellation. Disabling the controller releases its sources and restores the listener volume it took ownership of, when no other owner has replaced it. For a game-owned mixer, use `SettingsPreviewChanged` for reversible preview and `SettingsApplied` for committed integration; only the controller's Apply flow should persist these preferences.

## Custom roots and outcomes

By default sounds bind to their `UIDocument` root. To limit feedback to an independent scope, call `sounds.BindRoot(scope.Root)` after both the sound component and scope are enabled. Bind to `expeditionView.Root` for an Expedition mount. Use one sound scope per subtree; avoid nested or duplicate sound owners.

After replacing a document tree, rebuild its UI owners and rebind the new root. Call `sounds.RefreshControls()` after structural changes when you need new controls bound immediately, before any input. This is separate from the visual scope's `RefreshStructure()`.

For a game outcome that did not pass through a native button, use `sounds.PlayCue(OddfolkUISoundCue.Success)` or another cue. Native buttons, the Expedition `HandleCommand` route and DemoDriver shortcuts already forward feedback; do not add a second cue for the same action.

`odd-sound-confirm`, `odd-sound-back` and `odd-sound-silent` classes customize feedback on controls. Manual sound calls do not dispatch actions or deduplicate input.

## Quick integration check

1. Activate buttons with mouse and keyboard, then try a disabled control.
2. Set Interface and Master to zero separately, restore them, and compare Cancel with Apply.
3. Test local mute/volume, a custom palette and an empty clip slot.
4. Disable/re-enable the host and replace/rebind its root; check for duplicate cues or lingering sources.
5. While unrelated game audio is playing, change UI volume. With global management off and no explicit routing, the unrelated source and listener volume should remain unchanged.

Repeat relevant checks in your built Player. The release record distinguishes automated feedback/output checks from physical-input testing and listening by a person; nonzero audio samples do not establish subjective sound quality. Inspector changes made during Play Mode generally need to be reapplied outside Play Mode to persist. Origins and notices: [LICENSES.md](LICENSES.md).
