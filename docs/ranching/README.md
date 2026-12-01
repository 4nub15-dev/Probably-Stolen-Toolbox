# PS Ranching Tool v1.3.34

Offline, read-only standalone HTML. Import a copy of your vanilla .es3 save or a PSIDE JSON snapshot. Files are processed locally; the tool does not upload files or modify native saves.

## Import instructions
- Vanilla saves: close the game and select a copy of your .es3 save from `%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen`.
- PSIDE: use your configured export hotkey in-game, then select the generated JSON from `GameSlot#/Saves` under your configured export folder (the PSIDE mod folder by default).

## Changes in v1.3.34
- Present vanilla saves and PSIDE snapshots as the two supported current workflows. Preserve the legacy enriched-save parser and PSLI identity matching internally.
- Restore PSIDE export-location guidance without assuming a fixed hotkey.
- Align landing-page, accessibility, footer and loaded-source wording. No changes to parsing, calculations, CSV fields or layout.
- Verified exact source differences and package consistency; JavaScript syntax checked. No new full browser regression run.

## Changes in v1.3.33
- Import instructions refer to the configured PSIDE export hotkey instead of assuming a fixed key. No functional code changes. The wording-only revision was checked by source comparison, not a new browser test.

## Changes in v1.3.32
- Replaced the old example-based landing with one import panel, inspired by PS Aquaponics.
- Removed embedded example save records, associated initializers and the example loader entirely.
- Export and copy actions appear only when applicable. Import help is collapsed initially.
- Simplified status-filter labels, save-format wording, Rat Inventory naming and kcal typography. Kept the "In other" label unchanged.
- Retained all six ranching sections, existing calculations, raw tags, import schemas, CSV field names and the original loaded-workspace layout outside the approved import-area changes.

## Validation
SourceKit v1.3.31 HTML matched the numbered CFF HTML byte-for-byte. JavaScript syntax validation and offline Chromium tests passed: empty landing, import chooser, collapsed help, invalid file handling, mobile width, synthetic vanilla/PSIDE/PSLI-enriched/PSIDE-with-PSLI imports and an empty save. Compared normalized imported models, KPIs and CSV output against v1.3.31, allowing the intentional kcal wording change and removed example flag. Also checked the historical example privately as a local regression input; no personal fixture is included in this package.

A subsequent offline Chromium regression with a real PSIDE 0.4-raw export passed: all rat identities and cage records imported, colony KPIs and CSV matched v1.3.31, and representative controls rendered and operated without reported JavaScript errors. This is export compatibility evidence, not independent game-formula validation.

## Toolbox integration
The repository version adds the optional shared navigation header and leaves the standalone title, import panel and original inline script unchanged. Without the local navigation assets the original tool remains usable. The standalone v1.3.34 version number is retained. This is private staging, not a public release; full hosted-site testing remains pending.

## Forecast caveat (retained from v1.3.31)
The natural regeneration and disease damage equations are source-reported and have not been independently verified from the installed game DLL. The net HP change projects next-night health after healing, disease damage and HP caps. Future recovery, new infection, serum expiration and other changes are not guaranteed.
