# PS Aquaponics changelog

## v0.1.20

- Correct early charge, battery capacity, consumption and next-cycle charge; distinguish unsaturated supply from actual charge change.
- Support source-specific power rules, including breeder and disposable cells, Hypertech, converters, blackout and conditional reactor forecasts.
- Apply verified absent fry-tag defaults only when justified; preserve raw values and provenance.
- Reconstruct cardinal item-mask adjacency with rotation and flip; improve known ownership and insertion-lock checks.
- Preserve food and water calculations, shared reservations, offline operation and vanilla/compatible raw PSIDE imports.

### Toolbox integration (2026-12-03)

- Optional shared navigation and enabled Aquaponics homepage card, with no calculator source changes.
- Local browser-harness verification passed; imported into private staging. Live hosted testing remains pending. The standalone version remains v0.1.20.

## v0.1.19

Restored provisional saved-owned food planning, independent current liquid readings, per-fish timing, conditional saved-grid power and multi-night water continuation where supported.

## v0.1.18

Standardized the import landing screen while preserving the loaded workspace.

## v0.1.17

Added vanilla `.es3` and compatible raw PSIDE import, source provenance and conservative partial-capture handling.
