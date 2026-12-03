# PS Machine Stat Calculator v0.1.11

Offline calculator for Probably Stolen machine statistics. Enter final Performance, Efficiency and Quality values, specialist modules and the relevant treatment settings; no chip layout is required.

## Use

Open `index.html`, choose one of the 14 supported machines and enter its configuration. Hydroponics includes seed traits, harvest estimates and liquid composition; the Evaporator displays maximum evaporation, modeled evaporation and a compact Water, Alcohol and Lipobond Agent table with potential solvent recovery.

Six preset slots per machine are stored in the browser. Use Export presets JSON and Import presets JSON to move or back up presets. The existing storage key and preset format are unchanged. Browser storage is origin-specific, so presets saved in an offline copy may not automatically appear on the hosted website. Export a backup from the original tool before switching storage contexts.

The optional shared navigation uses local Toolbox assets. The original standalone interface still works without them. Calculator inputs and presets are processed locally; no save import or backend is required.

## Verification

The numbered standalone HTML, Latest mirror and HTML in the SourceKit have identical SHA-256: 1173db4f5fb5ae8c295e54239d7874db1942e90c7e75791fac343794fead19f0. Removing only the added navigation restores the original bytes. Integrated HTML SHA-256: e378e292f1a1ba4b1f47deb8c828e2119d5e1aecece679ef00a0073693b04818.

Chromium harness comparisons passed for all 14 machines, adjusted stats where applicable, mixed-liquid evaporation and Solvent Recovery, Hydroponics and preset save/load/export/import. All three modes (original, integrated and missing-navigation fallback) produced identical results and preset data. No JavaScript exceptions or unexpected requests were observed. The Machines navigation route, active state, homepage card and 390px layout passed. The isolated test document required a simulated localStorage API and synthetic navigation URL; actual hosted navigation, persistence across real browser sessions and legacy preset migration have not been independently tested in this integration. Existing machine formulas are preserved, not newly validated against the current game assembly.

Probably Stolen and its original artwork belong to their respective rights holders. The Toolbox is a free, unofficial, non-commercial community resource that complements the game.
