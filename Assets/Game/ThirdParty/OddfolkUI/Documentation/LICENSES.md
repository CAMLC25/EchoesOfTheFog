# Oddfolk UI — licensing and origins

## Release draft

Publisher: **pav interaction**. This Unity Asset Store upload candidate is based on **R13-RC1** with updated support and storefront documentation. Support: **pavinteraction.help@gmail.com**; https://pav-interaction.hiddencastleomg.chatgpt.site/support/. Marketplace approval and publication are separate from this package preparation.

Purchases on the Unity Asset Store are governed by its applicable [terms and Asset Store EULA](https://unity.com/legal/as-terms). This origin inventory does not create a separate EULA. Bundled open-source fonts and icons retain their own notices below and in Third-Party Notices.txt.

## Underdog font

- File: [Underdog-Regular.ttf](../Resources/OddfolkUI/Underdog-Regular.ttf).
- Recorded authors: Sergey Steblina and Jovanny Lemonad; copyright 2012.
- License: SIL Open Font License 1.1; reserved font name: Underdog.
- Exact bundled notice: [OFL-Underdog.txt](../Resources/OddfolkUI/OFL-Underdog.txt).

Retain the exact font notice with distribution. Generated TextCore font assets derive from this bundled font. Its license applies to the font, not to the rest of the kit. See also [Third-Party Notices.txt](<Third-Party Notices.txt>).

## Golos Text font

- Official source: [google/fonts, pinned commit c1eda9233c33ad7775b27efd794f931095cf6133](https://github.com/google/fonts/tree/c1eda9233c33ad7775b27efd794f931095cf6133/ofl/golostext).
- Copyright 2019 The Golos Text Project Authors (https://github.com/googlefonts/golos-text).
- License: SIL Open Font License 1.1. No Reserved Font Name is declared in the supplied Golos notice.
- Exact bundled notice: [OFL-GolosText.txt](../Resources/OddfolkUI/OFL-GolosText.txt). It has not been rewritten or abbreviated.
- Original variable source: Version 2.004, wght 400–900, [GolosText[wght].ttf](<FontSources/GolosText[wght].ttf.bytes>), Git blob `05ee5ecc570b97818e24e58693662cd8294fdfc9`.
- Runtime [GolosText-Regular.ttf](../Resources/OddfolkUI/GolosText-Regular.ttf) (400) and [GolosText-SemiBold.ttf](../Resources/OddfolkUI/GolosText-SemiBold.ttf) (600) are project-derived static instances using fontTools 4.61.1. They are not presented as publisher-issued static downloads. OFL and original notices apply to the instances and TextCore derivatives.
- Original source bytes, hashes, exact versions and derivation settings: [font-provenance.json](FontSources/font-provenance.json). See [TYPOGRAPHY_RU.md](TYPOGRAPHY_RU.md) for role assignments, regeneration and validation limits.

The optional `Documentation/FontSources/instantiate_golos.py` derivation tool remains only in full development source. All `.py` files and matching metadata are excluded from the buyer-source selection; original variable bytes, pinned metadata, hashes, derivation settings and full notices remain included.

Neither font may be sold by itself under the included OFL. Retain the full applicable copyright/license notices in distribution; the fonts are not relicensed under the kit's storefront EULA. Existing Underdog binary and notice are unchanged.

## Lucide fallback icons

The fallback utility icons use Lucide source geometry at commit `dab294f313897bacaa968b725b3259fa37c17bd1`, rendered as white 72 px PNGs for runtime tinting. [ICON_SOURCES.md](ICON_SOURCES.md) records their origin. The complete [LUCIDE_LICENSE.txt](LUCIDE_LICENSE.txt) contains ISC terms and MIT notices for the listed Feather-derived icons; preserve the original notices with these resources.

## Illustrations

The supplied project records identify the menu illustration, tools, mineral grain, Expedition world backgrounds, keeper images and world-specific inventory illustrations as artwork generated for this project using **OpenAI image generation**. Preparation included resizing, cropping, format conversion and transparent-background exports for Unity use.

The records date the base scene generation to 9 October 2026 and tools/material generation to 11 October 2026, with subsequent Light Lab and Expedition additions. No exact generation-model version is recorded here. Full-resolution generation masters and prior browser archives are not promised by this package.

Three Expedition backgrounds were converted from supplied JPEG exports to PNG while retaining asset GUIDs. This does not restore lost JPEG detail or recreate full-resolution masters.

The 18 runtime painted materials are inventoried in [PAINTED_ART_SOURCES.md](PAINTED_ART_SOURCES.md) and [painted-art-manifest.json](painted-art-manifest.json). All 18 now have asset-specific origin records: seven original records plus eleven records recovered from the project's archived generation evidence. The eleven recovered runtime PNGs match both the archived review PNG and its recorded generation output byte-for-byte. Compact package records omit private workstation paths and preserve the verifiable identities. Earlier art outside `Painted/` is not certified by that inventory. File hashes establish byte identity, not authorship, ownership or permission.

The product's marketplace disclosure must identify its AI-generated artwork. Do not describe that artwork as hand-drawn or manually painted. No exclusivity or guaranteed copyright protection is asserted by this inventory.

## Code and native geometry

The `Samples/WorldExamples` folder includes four additional AI-generated background/emblem images for two fictional games. Their prompts, dimensions and hashes are supplied in that folder's `Art/PROVENANCE.json`; see [PAINTED_ART_SOURCES.md](PAINTED_ART_SOURCES.md). Existing font/icon notices still apply to the shared interface.

C#, UXML, USS and UI Toolkit geometry were supplied as project implementation. The inventory/map/dialogue glyphs use code-defined geometry rather than an external icon-font package. The kit also includes project-authored shapes and rasterized empty-slot motifs. These components are separate from the Underdog and Golos Text font licenses.

## UI audio

[Oddfolk Gentle UI.asset](<../Audio/Oddfolk Gentle UI.asset>) contains Hover, Click, Confirm, Back, ToggleOn, ToggleOff, Adjust, Success, Warning and Error cues.

The supplied records identify these WAVs as deterministic additive-sine synthesis created for the kit on 12 October 2026, without external recordings, sampled music or third-party sound libraries. The controller's separate reference samples are also generated by project code. Per-file technical records are in [audio-manifest.json](../Audio/audio-manifest.json).

The buyer selection excludes all `.py` files and matching metadata, release-validation tools and test assemblies. These development tools are not required to import or use the UI. The final package's export/import status is tracked in [COMPATIBILITY.md](COMPATIBILITY.md). Replacement clips supplied by an integrator retain their own permissions and notices.

## Before publication

Before publication, confirm permission to distribute contributed material, apply the selected storefront terms and retain the font and icon notices. Disclose AI-generated artwork and use only the compatibility established in [COMPATIBILITY.md](COMPATIBILITY.md). An unknown generation-model version is recorded as unknown; it is not invented or treated as automatic evidence of missing rights. This draft sets no additional seat limits, subscription, refund policy or response-time commitment.
