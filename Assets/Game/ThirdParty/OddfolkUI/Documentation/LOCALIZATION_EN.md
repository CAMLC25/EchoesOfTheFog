# Six-language localization

The player UI supports English (`en`), Russian (`ru`), Spanish (`es`), Brazilian Portuguese (`pt-BR`), French (`fr`) and German (`de`). English remains serialized ID 0 and Russian ID 1; the four additional IDs are 2–5. Existing preferences are read without migration writes.

## Player settings

Open Settings → Display → Language. The six native radio choices form a bounded, wrapping two-column group inside the existing settings scroll view. Language changes preview immediately.

- **Apply** commits the current preview and attempts to save it, keeping Settings open. The button disables until the next change.
- **Cancel** appears while the preview differs from the applied settings. It closes Settings and restores the last applied values. The corner close button, Escape and navigation cancel also discard unapplied changes.
- **Done** replaces Cancel when there are no unapplied changes. It closes Settings; it is not a second save action.
- **Reset settings** changes the preview to defaults. Apply is still required to commit that change.

If saving fails, the notice distinguishes the values applied for this session from values saved to disk. Retry saves only the last applied values, never the open draft. Focus returns to the control that opened Settings. The Component Showcase and Expedition selectors are presentation-only previews.

## Edit or extend copy without editing vendor code

Shipped editable UTF-8 JSON files are in `Assets/OddfolkUI/Resources/OddfolkUI/Localization/`: `Core.json` (176 keys), `Expedition.json` (203) and `Samples.json` (67). Together they contain 446 keys and 2,676 translated values. Each contains an `entries` array. An entry has a stable `key` and six strings in `values`, ordered `en, ru, es, pt-BR, fr, de`. Keep the keys unchanged when translating. Newline escapes and numbered format placeholders are meaningful. The catalog is NFC-normalized at load time.

Keep your own JSON TextAsset in `Assets/YourGame/Localization/`, outside `Assets/OddfolkUI`. Reference it from your own startup component and call `OddfolkLocalization.SetOverrideCatalog(yourTextAsset)` before mounting the UI. A partial override inherits missing languages from the shipped entry. An added override-only key requires an English value; other missing languages fall back to that English value. Pass `null` to remove the override layer.

For example, this override changes one English label; the five other languages keep the shipped label:

```json
{
  "entries": [
    { "key": "startButton", "values": ["Begin adventure"] }
  ]
}
```

The locale count and serialized IDs are fixed. Adding another value to an array is not a supported way to add a language.

For new game content with new keys, call `OddfolkLocalization.RegisterCatalog(yourTextAsset)` at startup. Existing keys cannot be overwritten by registration. Duplicate keys, malformed data or more than six values reject the whole update and preserve the previous catalog. One override layer is supported; combine multiple host-owned files before assigning it. No network service, new package, font or language-shaping dependency is used.

Use `OddfolkLocalization.Get(key, locale)` for text and `Format(key, locale, arguments)` for templates. Never assemble translated grammar out of fragments. Formats use the selected culture. A malformed override format falls back to shipped English and is recorded instead of breaking a player window.

`Keys` includes shipped and override-only keys. `Contains` tests key presence. `MissingReport` is a deduplicated snapshot of locale, key and fallback reason; `ClearMissingReport()` starts a new validation session. An entirely unknown key has no English text to recover, so its key is shown and the missing-English condition is reported. Do not ship unresolved keys. Listen to `CatalogChanged` in your own views; the included main controller, Showcase and Expedition already refresh their copy.

The original caller-localized `OddfolkNotice` constructor remains unchanged. New `OddfolkNotice.Localized(...)` accepts message/action keys and a locale, so included notices relocalize during preview and rollback without changing their identity, action or duration. Old custom notices and game-provided strings remain the host's localization responsibility. The public bilingual `OddfolkExpeditionText(english, russian)` constructor also remains supported; for other languages it reports and uses English. New packs should use the key constructor.

## Copy conventions

Keep action labels distinct from result messages. Apply commits; Cancel discards a draft; Done closes a clean Settings window. Success, warning and error notices also have separate semantic icons and colors, so their meaning does not depend on a translated title alone. Destructive confirmations should name the action, such as “Abandon quest”.

French menus and general instructions use *vous*. The Expedition fiction uses *tu* for its narrative voice. This is a content distinction, not a locale-switching rule. If your game uses one register throughout, override the complete relevant entries rather than replacing pronouns globally.

## Fonts and validation

Only the bundled Underdog and Golos Text fonts are used. The panel fallback remains Golos Text Regular. Underdog does not contain uppercase German `ẞ` (U+1E9E); Golos does. Shipped text does not require that glyph. For custom names, all-caps transformations or new copy, check the resulting glyphs and line metrics in Unity. Do not add a cyclic fallback chain or silently substitute a different character. Character coverage alone does not prove which FontAsset rendered a glyph.

These translations were prepared and editorially reviewed by AI. They are not certified or approved by native speakers. The Release R10 editorial pass preserves all English/Russian source strings, all keys, locale IDs and format placeholders. It makes eight translation corrections across five keys: consistent Portuguese dismiss labels, German theme/charge wording, and the translated long confirmation instructions.

Normal buyer import and use need no Python. The following developer-only command is available in the full development source; its `Tests` folder is intentionally excluded from the buyer package:

```text
python -B Assets/OddfolkUI/Tests/localization_checks.py --output locale-coverage.json
```

It checks completeness, original EN/RU fidelity, placeholders, NFC, runtime keys and font cmaps. If optional `fontTools` is absent, the available source checks still run and the cmap part explicitly reports `NOT_RUN`. This command does not compile Unity or certify language quality.

Source checks, Unity tests, native Player captures, physical input and native-speaker review are separate evidence. The release validation report records the checks actually performed for that package; a historical unrun diagnostic is not a current product failure, and a passing compile is not visual approval.

After changing copy, inspect the affected controls in all relevant themes and High Contrast, normal/largest text and wide/narrow layouts. Pay attention to German/French/Portuguese labels, notices, and empty/error/pending states. Scroll each language option into view before checking clipping. Measure at the actual panel-to-pixel scale; allow at most one physical pixel for geometry rounding, not an extra line. Physical input, audio listening, user visual acceptance and native-speaker review remain separate from this editorial pass.
