# Oddfolk UI — Expedition sample

Expedition combines inventory, a local map and keeper dialogue across Woods, Garden and Causeway. It is an optional UI example with its own memory-only store. Choose **Tools → Oddfolk UI → Open Expedition** to open the prepared `Assets/OddfolkUI/Generated/Expedition/Oddfolk Expedition.unity` scene. To create a fresh copy, use **Tools → Oddfolk UI → Create Expedition Demo**. Verified runtime scope and remaining release checks are recorded in [COMPATIBILITY.md](COMPATIBILITY.md).

## Explore the sample

Use the inventory/map/dialogue buttons to switch panels. **Show preview controls** expands the initially collapsed world/language/reset options; the Scene/Portrait selector appears while Conversation is selected. **Hide preview controls** gives that space back to the illustrated view. Collapsing the controls does not reset your choices or progress and closes an open reset confirmation. If focus was inside the collapsed controls, it returns to their toggle.

There are **two nested vertical viewports**: outer `expeditionScroll` accommodates preview controls and the illustrated window; inner `expeditionPageScroll` contains the selected page inside the shared window. Inventory, Map and Conversation keep a common frame/navigation. Long pages scroll internally; expanded preview controls can also require outer scrolling. Both viewports are covered by the R10 layout regressions. When replacing content, check the last action against both viewport clips, especially narrow RU/max-text content. Collapsing preview controls restores geometry/scroll and recovers focus. Closing the preview shows **Open preview**. The supplied host preserves its current store, language, selected panel and conversation presentation across reopening, and focuses an available action. Restarting Play or destroying that host loses sample progress.

Each world starts at its keeper with 75 charge, one resource, one restore item, the tool equipped and the key carried. The sample sequence is:

1. Open Conversation and accept the keeper's task. Asking or choosing later does not advance progress.
2. Select the resource waypoint on the map, then choose **Travel**. Selecting a location only inspects it.
3. Collect twice. Each collection costs 10 charge and requires the resource location, an equipped tool, sufficient charge and free capacity.
4. With three resources, travel to the goal and resolve it. The goal consumes three resources and retains the key.
5. Return to the keeper and turn in the task. The reward is granted once.

A restore item adds up to 40 charge, capped at 100. At full charge it is not consumed. Reset confirmation affects only the active world; the other worlds retain their state. Selecting an inventory slot, world, panel or landmark never spends resources.

## Mount in your game

Supply a configured `UIDocument`, PanelSettings and PanelTextSettings. Reuse the shared `OddfolkUI/Fonts/Oddfolk Text Settings` with Underdog headings and Golos body/control roles, or validate your own replacement. The document root must fill its panel viewport; the supplied theme handles this in the prepared scenes. Mount into a host-owned sibling container outside any `oddRoot` already controlled by another Oddfolk UI owner.

The essential lifetime is:

```csharp
// Keep this store for as long as this sample session should persist.
private readonly OddfolkExpeditionStore store = new OddfolkExpeditionStore();
private OddfolkExpeditionView view;

// After the host UIDocument is ready:
view = OddfolkExpeditionView.Mount(hostContainer, store, appearance);
view.CloseRequested += CloseExpedition;

// When the host disables:
view.CloseRequested -= CloseExpedition;
view.Dispose();
view = null;
```

This is a lifecycle excerpt, not a complete component: `hostContainer`, `appearance` and `CloseExpedition` belong to your host. Guard cleanup if mounting did not complete. [OddfolkExpeditionDemo.cs](../Runtime/OddfolkExpeditionDemo.cs) is a complete sample host.

`CloseRequested` asks the host to close the view; it does not pause gameplay, close scenes or destroy objects. Dispose the view when its host disables, and unsubscribe any store listeners you added. Retain the store across remounts if you want to preserve that session. Calls on a disposed view are invalid.

## State and appearance

`OddfolkExpeditionStore` owns the sample state. Subscribe to `Changed`, inspect `State`, `StateFor(world)`, `LastEvent` and `LastError`, or dispatch model actions. Keep UI-bound changes on Unity's main thread. Do not edit visual counters as a substitute for changing the model.

`ApplyAppearance(appearance)` changes locale, palette, text size, High Contrast and Reduced Motion. It does not save settings or manage audio. Preview controls, panels, navigation and dialogue share the selected Lantern, Mist or Dusk theme used by the main UI. Serialized `OddfolkSkin` values stay `Ember = 0`, `Moss = 1`, `Dusk = 2`; historical class names remain compatibility identifiers. Changing the world changes its artwork and content while preserving that skin. Pass your game's current appearance when mounting to use the same preferences; the supplied standalone host starts with the default appearance. High Contrast retains useful world, item, portrait and map artwork while strengthening reading surfaces and control states. The world-backdrop rule uses opacity 0.65; it does not remove the artwork.

The header, dialogue and reading cards soften a matching crop of the supplied world image beneath their tint. Their foreground text and controls stay sharp. This effect copies that image; it does not capture arbitrary gameplay or cameras behind the UI. Missing artwork has a plain reading fallback. High Contrast strengthens reading surfaces without removing the supplied artwork. Preview controls stay separate from the illustrated background.

For custom artwork, the mount overload accepts a resolver with the signature `Texture2D ResolveArt(OddfolkExpeditionWorld world, string kind)`. Custom-resolver kinds are `tool`, `key`, `resource`, `tonic`, `reward`, `empty`, `portrait`, `sceneKeeper`, `background` and `map`. `map` supplies the terrain plate; native locations, selection, labels/numbered legend and actions stay separate. `background` also supplies a custom resolver's conversation scene-background request. `sceneBackground` is only an internal default-art key, not an additional custom-resolver requirement. Return a matching cached texture or null for that element's missing-art presentation; a custom resolver returning null does not automatically fall back to bundled art. The host owns texture lifetime; changing worlds does not guarantee textures unload. The same overload accepts an optional font stylesheet.

## Input and sound

Native controls handle pointer input, Tab/Shift+Tab and keyboard activation through the host's normal UI Toolkit input setup. Back cancels a reset prompt, otherwise returns Map/Conversation to Inventory, then requests close. Escape/NavigationCancel must reach this mounted root.

The optional `HandleCommand` seam accepts `Inventory`, `Map`, `Dialogue`, `NextFocus`, `PreviousFocus`, `Submit` and `Back`. Map host input to it only while this view owns input. Do not send one physical Submit/Back through both native navigation and manual commands. This seam is not a claim of tested gamepad support.

Native keyboard/navigation events and `HandleCommand` reveal navigation focus rings. Pointer presses hide those rings without clearing focus; pointer movement alone does not change the mode. For programmatic presentation changes, use `ShowPanel` / `ApplyAppearance` so the user's last input mode is preserved.

To add feedback, bind one `OddfolkUISounds` scope to `view.Root` after both are enabled. The sample command path already forwards feedback. See [AUDIO-INTEGRATION.md](AUDIO-INTEGRATION.md).
