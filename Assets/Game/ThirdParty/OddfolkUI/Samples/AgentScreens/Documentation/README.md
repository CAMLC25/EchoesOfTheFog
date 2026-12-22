# Journal, shop and quest confirmation

Three small native UI Toolkit examples share the installed Oddfolk controls, typography, themes, profile, overlay scrolling and top-right notices. They use local demonstration data. They are not a full quest system, save system, IAP integration or payment implementation.

## Open an example

1. Import the complete kit into the supplied Unity version and wait for scripts/resources to import.
2. Choose **Tools → Oddfolk UI → Agent Samples → Open Quest Journal**, **Open Shop**, or **Open Abandon Confirmation**. Start Here links to the same commands.
3. The command creates a minimal scene and PanelSettings under `Assets/OddfolkUserSamples/AgentScreens` if that scene is missing, then opens it. Press Play. Existing generated scenes and Build Settings are not overwritten.
4. Open **Appearance and demo controls** to change language (English, Russian, Spanish, Brazilian Portuguese, French or German), Lantern/Mist/Dusk, text size and High Contrast. This disclosure starts collapsed. **Long confirmation text (test)** explicitly enables the long scrolling stress copy; the default dialog uses concise, target-specific copy. **Fail next demo request** makes the next asynchronous response fail deliberately. **Load empty demo / Restore demo data** resets only this local demo when no operation is pending.
5. **Back to examples**, Escape or navigation cancel closes the screen to its local launcher. Reopen it to inspect retained selection and pending/result state. This does not pause the game or save player preferences.

The current revision05 handoff includes changed source and generators. Compilation, rendering, native screenshots, physical input and clean-project import have not been run for this changed source. Receiver native results for the preceding revision04 commit remain evidence for that exact input only. Source checks do not certify these revisions.

## What to try

- Journal: Active/Completed, select both active quests, Track, fail/retry, empty data, close/reopen and disable/re-enable during a request. Track changes only when the adapter confirms it.
- Shop: select an item, adjust quantity, inspect total, select the expensive violet crystal for insufficient funds, fail/retry, purchase and close/reopen while pending. Quantity is bounded by stock and 99; totals use 64-bit arithmetic. The view never writes funds or stock.
- Confirmation: choose a quest, open the concise dialog, Cancel/Escape/navigation cancel, re-open and confirm. Then enable **Long confirmation text (test)** under the collapsed demo controls and verify the complete long reader separately. Background controls are disabled, focus is contained and returned, and the stable outer window does not join the overlay's layout. Cancel before confirmation sends nothing. Once pending, the explicit **Close; request continues** action closes only the dialog; it does not promise cancellation or rollback. The last active quest is supported.

## Game integration

Keep custom code, catalogs, profiles and generated scenes outside `Assets/OddfolkUI`. Prefer a game-owned assembly that references `OddfolkUI.Runtime` and `OddfolkUI.AgentSamples`, or copy/adapt the examples into your game namespace rather than editing vendor files.

- `IOddfolkAgentSampleAdapter.Snapshot` supplies the initial immutable `SampleSnapshot`.
- `Task<SampleResult> ExecuteAsync(SampleRequest request, CancellationToken cancellationToken)` handles Track, Purchase and Abandon. Every request has a positive ID, operation, stable target ID and quantity. Return that exact request ID, a success flag, authoritative snapshot and catalog message key.
- Supply a MonoBehaviour implementing that interface through the host's **Adapter Provider** field and disable **Use Demonstration Adapter**. Alternatively call `host.ConfigureAdapter(adapter)` before enabling the host for the first time.
- Invoke host/presenter APIs on Unity's main thread. Adapter background work may run elsewhere, but return to the captured Unity context before touching Unity objects. An adapter must validate current quest availability, price, funds and stock. Real purchases require its own idempotency/reconciliation and persistence. Closing a view does not cancel an already-dispatched action.
- For an idle external game update, update the adapter snapshot and call `host.Presenter.RefreshFromAdapter()`. It rejects refresh during an in-flight request so an older result cannot race a newer display snapshot.
- `Presenter.Changed` is presentation refresh; `Presenter.OperationFinished(operation, succeeded, messageKey)` is result feedback. Neither event authorizes a game-state write. Public commands are `TrackAsync()`, `PurchaseAsync()` and `AbandonAsync(confirmedQuestId)`.
- Selection, quantity and per-screen feedback are presentation state. The presenter survives `OnDisable`; final `OnDestroy` cancels its lifetime. Re-enable rebuilds only visuals. Result IDs reject stale responses. Exceptions and cancellation leave an explicit retry state.

The host retains locale, skin, text size, High Contrast and Reduced Motion accepted through `ApplyAppearance` across screen navigation and disable/re-enable. `LongConfirmationCopy` is a separate retained demo presentation flag. During a pending Journal/Shop request, the initial status focus transfer happens once; changing appearance must not steal focus back after the user moved it.

Known shop IDs use matching existing art: `tonic` uses the blue tonic bottle, `seed` the golden-seed pouch and `relic` the violet crystal. An unknown adapter item hides the sample illustration rather than claiming it is a bottle. Balance, price and total use neutral currency labels, including at 0 and 1.

Game text uses `OddfolkLocalization.Get/Format` and stable catalog keys. `Samples.json` is the sample catalog; register your own keys or use the explicit override API with a game-owned TextAsset. Mounted samples listen for `CatalogChanged`, including title, pending/error text and notices. Do not put free-form adapter error text into a key field. No new font files were added.

The optional **Appearance Profile** is passed to the common scope and UI sound component. A null profile preserves the kit defaults. Copy profiles outside the vendor folder, edit them with the shared profile Inspector, and keep runtime player preferences separate from this designer setup.

## Receiver commands

From a shell, set `UNITY_EDITOR` to the installed Unity editor executable and `PROJECT` to the absolute Unity project path:

```sh
"$UNITY_EDITOR" -batchmode -projectPath "$PROJECT" -runTests -testPlatform EditMode -testFilter OddfolkUI.Tests.AgentSamples -testResults AgentSamples-editmode.xml -logFile AgentSamples-editmode.log
"$UNITY_EDITOR" -batchmode -projectPath "$PROJECT" -runTests -testPlatform PlayMode -testFilter OddfolkUI.Tests.AgentSamples -testResults AgentSamples-playmode.xml -logFile AgentSamples-playmode.log
```

Use a graphics-enabled PlayMode run for rendering/layout tests; `-nographics` is not visual evidence. Test sources live separately under `Assets/OddfolkUI.Tests/AgentScreens` in the development source, not the buyer candidate. Inspect the Console and native scenes manually after scripted tests.

Native review still needs all three skins × High Contrast off/on × ordinary/largest text × all six locales × 1280×720/800×900. Check long labels, empty/error/pending/retry, reachable final paragraph, stable frame, overlay scrollbar width, input focus, repeated lifecycle and final-quest removal. Automated viewport cases set native panel layout sizes; they do not prove a physical display or gamepad was tested.

## Generator precondition / Предусловие генератора

Before Generate All, save or close every untitled scene and keep a saved scene open. Generation does not save current-scene edits or unrelated dirty assets. If an output path is occupied, the command leaves its file and metadata unchanged and explains which path must be freed; existing sample scenes are a read-only no-op. Do not invoke GenerateAll directly in a fresh batchmode session: your own batch harness must first open an existing saved scene.
