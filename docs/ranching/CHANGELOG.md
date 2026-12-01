# PS Ranching Tool - CHANGELOG

## Toolbox integration (2026-12-01)
- Import reviewed standalone v1.3.34 into private staging and add optional shared navigation. Activate the Ranching link on the homepage and navigation; retain the original title and all inline logic.
- Real PSIDE export regression reported passed before integration, including identity matching, cage records, KPI and CSV comparison against v1.3.31. Hosted-site validation remains pending. No public release.

## v1.3.34 (2026-12-01) - Development candidate
- Advertise only vanilla saves and PSIDE snapshots; retain legacy enriched-save compatibility internally.
- Restore configurable PSIDE export-folder guidance (`GameSlot#/Saves`), with no fixed hotkey.
- Update import help, accessibility label, footer and loaded-source display labels.
- Source comparison confirms only wording and version labels changed. JavaScript syntax and package consistency checked; full browser regression and current-game export validation pending.

## v1.3.33 (2026-12-01) - Development candidate
- Removed the fixed PSIDE key combination from import help; refer to the configured export hotkey.
- Verified that the JavaScript and all other HTML apart from displayed version labels remain unchanged. Prior browser tests apply to v1.3.32; no new browser test was run.

## v1.3.32 (2026-12-01) - Development candidate
- Removed embedded example ranch data and all example-only initialization and loading logic.
- Unified the landing screen and import controls, with collapsible save-location help.
- Hid export/copy actions until relevant; simplified displayed status filters, save-format names and kcal terminology.
- Retained "In other", all six sections, existing calculation logic and original import schemas.
- Passed offline Chromium regression checks and JavaScript syntax validation. Actual current-game export validation and hosted integration remain pending.
- Reduced standalone HTML size from 980,591 bytes to 350,025 bytes.

## v1.3.31 (2026-11-15)
- Replaced the inventory HP column's separate regeneration and disease-damage rows with one net **HP change: ±X HP/day**.
- Used the capped day +1 HP scenario already driving the Rat Details Health graph.
- Colored positive values green, negative red and zero neutral.
- Preserved source-verification caveat and read-only/offline behavior.

## Previous
- v1.3.30: Redesigned pregnancy and population forecast.
