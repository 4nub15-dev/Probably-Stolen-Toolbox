# v0.1.17 - Full aquaculture capture restored

- Recover the earlier aquaculture-capable source while preserving the export notification and build references.
- Restore typed inputs, live RAS context and definitions; keep the raw schema, read-only capture and PSLI integration.
- Fresh in-game export verified complete with no errors; Aquaponics forecasts restored. Ranching and Wine imports confirmed. Clean distribution ZIP prepared and inspected.

# v0.1.16 - Notification build fix

- Reference the installed UnityEngine.TextRenderingModule.dll in both the mod and verification projects (TextAnchor).
- Check the same assembly before building. Resolves the reported CS0012 / CS0103 errors at noticeStyle.alignment.
- No change to notification behavior, shortcut, export paths, raw capture or save handling. Source-only; Windows compilation and in-game testing pending.

# v0.1.15 - In-game export confirmation

- Non-interactive top-left grey notification for 5 real-time seconds after a manual export.
- Shows the exact absolute folder and full filename returned by successful atomic snapshot publication, including collision suffixes.
- Reports capture warnings distinctly and displays a failure notice if no snapshot was published.
- Existing export shortcut, capture logic, JSON schema, save location and vanilla saves are unchanged (modVersion advances to 0.1.15).
- Uses Unity IMGUI repaint-only drawing on the existing hotkey component; adds the installed game's IMGUI assembly reference to the build. No new mod dependencies or capabilities.
- Source-only patch; compile and in-game verification are pending. Added notification-state verification cases.

# v0.1.14 - PS Livestock Identifier bridge

Renamed the identity metadata, read-only bridges, inspector fields, and fixtures to PSLI. Source only, builds and tests pending.

# v0.1.12 - Approved read-only PSLI name lookup (based on v0.1.11)

- Reads the installed PS Livestock Identifier's schema-1 `rat-identities.json`
  under the matching GameSlot#/Run-<normalized ID> directory at manual export time.
- Matches names by current native UID, exact slot and exact run ID; preserves
  assigned label, source origin, birth day, first-seen day and historical reservations.
- Exposes a separate `psli` provenance block and per-rat optional naming fields.
- Missing/invalid/mismatched registry never prevents ordinary raw export.
- Adds the prior read-only inspector support for permanent names.
- Keeps v0.1.11 Ctrl + L / typing protection and all raw capture behavior unchanged.
- No registry writes, native save writes, auto-exports or gameplay modification.
- Source-kit build requires BUILD.cmd on Windows; no v0.1.12 DLL is prebuilt.

# v0.1.11 - 2026-11-06

Approved hotkey-only update, based on v0.1.9.
- Require Ctrl + the configured base key, default Ctrl + L.
- Suppress export during game typing, key capture or loss of focus.
- Accept left/right Ctrl; reject extra Alt/Shift and invalid modifier-only binds.
- Keep base-key settings and identify the fixed Ctrl modifier in the game UI.
- Production build clean; 63 managed checks passed.
- The unapproved v0.1.10 naming draft is excluded from this release.

# ps_inventory_data_exporter changelog

## v0.1.9 | Complete raw capture implementation
- Replace hardcoded tag whitelists with complete original and modified TagSystem dictionaries.
- Preserve all nine TagState fields, disabled/zero/false values, unknown attributes, both shapes and item features.
- Capture live inventory graph nodes/edges, sources, parent/child items and cage ancestry.
- Add snapshot-local references independent of saved UUIDs; preserve saved Rat # lookup using preserved saved-inventory ordering.
- Label last-saved identity/links separately from current live placement; unsaved rats retain a null saved number.
- Scan all current connected inventory objects during validation. Separate sold-history record indexes. Do not apply the unfinalized item blacklist.
- Identify Cleaner Robot as confirmed game identifier vacuum_robot, preserving all tags and nested inventories when present.
- Fix enum serialization and preserve non-finite numeric slots with explicit representations.
- Stop calling GetTagReadonly because the game creates absent entries in that path. Do not invoke SaveManager because it appends saved item features.
- Remove gameplay rules/derived calculations from output. PSRT remains responsible for interpretation.
- Introduce schema ps_inventory_data_exporter/0.4-raw. Update offline inspector, retaining strict parsing and legacy support.
- Preserve L, keybind/config migration, timestamp collision protection, GameSlot#/Saves, configurable root, Steam detection, automatic installation and -StageOnly.
- Compiled and fixture-tested locally. First in-game v0.1.9 capture remains pending. PSRT v1.3.8 import has not changed.

## v0.1.8 | Auto-discover and auto-install, retaining manual staging
- BUILD.cmd looks up Steam libraries across drives and in libraryfolders.vdf.
- Prompts for the game directory or Mods directory if discovery fails.
- Builds externally, stages to MOVE CONTENTS TO MOD FOLDER, then copies only
  manifest.xml + DLL into Mods/ps_inventory_data_exporter when the game is closed.
- Existing snapshots and settings stay in place. Old-name conflicts are
  backed up outside Mods only with user approval; refusal skips auto-install.
- `BUILD.cmd -StageOnly` preserves the original manual-copy workflow.
- No changes to inventory extraction, JSON structure, or known diagnostic bugs.

## v0.1.7 | Restore manual staging installation
- Matches the PS Livestock Identifier v0.1.4 source-kit workflow.
- BUILD.cmd compiles locally, **stages** `ps_inventory_data_exporter.dll` under
  `MOVE CONTENTS TO MOD FOLDER/Mods/ps_inventory_data_exporter/`, and does not
  install or move anything within the game directory.
- Only manifest.xml and compiled DLL belong in the installed mod folder.
- Includes manual-build fallback and explicit upgrade warnings so previously
  installed renamed assemblies do not load alongside the new DLL.
- Keeps `ps_inventory_data_exporter` project name, manifest ID, and DLL name.
- No change to inventory, diagnostic, or JSON serialization behavior.

## v0.1.6 | Correct full-name identifiers
- Active source name, project, DLL, ID, and schema use `ps_inventory_data_exporter`.

## v0.1.5 | Earlier rename attempt
- Used `PSIDE` as assembly name. Archived.

## v0.1.4 | Diagnostic baseline
- Manual L export, runtime inventory field probe.
