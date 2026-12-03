# v0.4.0 - PS Livestock Identifier

Clean rebrand to PSLI. Legacy folder imports and modData migration removed. Source only, builds and tests pending.

The earlier v0.2.7 was reported working in game; the current clean rebrand is not a metadata-only promotion. The v0.4.0 package itself has not been built or tested in game. Earlier entries are historical, not current installation instructions.

# v0.2.6 (2026-11-07): compiler namespace fix
- Fully qualify two .NET file-system calls as `System.IO.Directory` to avoid collision with the game's `Directory` namespace (CS0234).
- Preserve v0.2.5 feature logic and the approved v0.2.4 naming implementation.
- Source candidate; compilation and Unity validation pending.

# v0.2.5 (2026-11-07): load-selected and completed-save exports
- Resolve exact selected archive on game load, no latest-slot substitution.
- Poll completed slot writes independent of verbose logging, skip identical content+registry copies.
- Preserve v0.2.4 serializer, identity data, vanilla saves and tooltip behavior.
- Source candidate; build and in-game tests pending.

# PS Livestock Identifier v0.2.4
November 7, 2026

The tooltip now serializes schema-1 identity records explicitly for external registries and enriched save copies. Before committing a registry, the writer rereads the temporary file and checks every record against memory. Incomplete files remain available for recovery and are rejected on load. Keep originals and recover known assignments before replacing incomplete registries.

The production build targets Probably Stolen 0.46D. Managed identity and enriched-copy tests cover persistence, reloading, malformed registries, and name reservations. Full runtime confirmation requires two exports across a save-slot reload.

# PS Livestock Identifier - Changelog

## v0.2.3 - Declare required native file capability (2026-11-06)
- Fix the user-reported "capabilities its manifest does not declare" load warning.
- Declare exactly <Capability>files</Capability>, confirmed from the supplied
  game's ModCapability and ModLoader.ParseManifestCore implementation.
- Add a targeted check that uses the actual game's capability checker.
- Update version metadata; keep naming, external storage, enriched-copy logic
  and the no-vanilla-save-write policy unchanged.
- Clean production build and targeted declaration check passed. Full loader and
  game-flow verification remain pending; no bypass of the game guard is used.

## v0.2.2 - Automatic enriched copies after normal saves (2026-11-06)
- Observe the native final save notification and verify a changed stable complete
  slot file before creating an enriched JSON under GameSlot#/Run-*/Saves.
- Keep native save data and add a psli block with the rat registry and provenance.
- Quote ES3 numeric dictionary keys outside strings for valid JSON; preserve values.
- Reject skipped/incomplete/mismatched/ambiguous saves and recursive enriched input.
- Use collision-safe timestamped filenames and atomic publication, without overwrite.
- Preserve external identity persistence and the strict no-vanilla-save-write policy.
- Historically passed 88 checks with a private native-save fixture, including source-byte immutability.
  Actual game-trigger execution and PSRT label-reader integration remain pending.

## v0.2.1 - External-only persistence, no vanilla save mutations (2026-11-06)
- Correct v0.2.0's rejected persistence design. No native modData writes, item
  metadata tags, UID allocation or direct vanilla-save writes remain.
- Store registries immediately under the installed mod's GameSlot#/Run-* folder.
- Automatically reload matching files, with read-only imports from another root
  or the mod's Identity_Imports folder when no current registry exists.
- Read legacy v0.2.0 assignments without creating/editing the vanilla dictionary.
  Do not remove pre-existing saved registry entries or metadata tags.
- Use same-directory temporary files, atomic replacement and a previous backup.
- Preserve slot data and import settings during installer upgrades.
- Keep the agreed naming, default-colour label, grey UID and cage behaviour.
- Extend simulations to cover native-state immutability, missing UIDs, real
  external file persistence/imports, backup files, migration and write failures.

## v0.2.0 - Permanent rat naming trial (2026-11-06)
- Replace changing saved Rat # lines with the agreed sex/birth-day/suffix label.
- Show the permanent UID beneath it in the native grey palette, normal size.
- Assign forward suffixes to observed births, $ suffixes to purchases, and
  backwards suffixes to caught or unknown-origin rats.
- Persist names and reserved suffixes in per-save mod data, scoped by run/slot.
- Observe existing nightly callbacks without Harmony or a separate mod.
- Preserve personal names, cage tooltips, cage UID setting and installer workflow.
- Add export-friendly identity metadata tags without changing animal traits.
- Treat absent newborn age as zero, matching the game's runtime default.
- Keep malformed/mismatched registry data intact and use UID-only fallback.
- Include compiled trial DLL, source, tests and validation notes. In-game checks
  remain pending; PSRT/exporter readers are not changed in this release.

## v0.1.8 - Readable source folder and automatic build/install
- Rename the source kit top-level folder from `PSRIT` to `PS_Livestock_Identifier`.
- Adopt PSIDE-style `BUILD.cmd` + `BUILD-AND-INSTALL.ps1` automatic Steam library discovery,
  compile, stage, and install with no manual Mods copy required when the game is closed.
- Preserve `-StageOnly` option and `MOVE CONTENTS TO MOD FOLDER` as a manual fallback.
- Only manifest.xml and PSLivestockIdentifier.dll reach the installed mod directory.
- Warn and ask consent before backing up old conflicting folders or unexpected files;
  backups go outside Mods.
- No changes to working v0.1.7 tooltip logic, default OFF cage UID setting, or save behavior.

## v0.1.7 - Cage UID setting compiler fix
- Fix CS0165 by initializing `savedCageId` before conditional lookup.
- No changes to the default OFF setting, rat/cage tooltip logic, installation layout, or save behavior.
- Retains the PSRIT external build/staging workflow.

## v0.1.6 - Optional cage UID display
- Adds native mod setting "Show cage UID" in the Mods menu (gear icon), OFF by default.
- Saved cages display Cage # only by default, matching PS Ranching Tool.
- When enabled, also displays persistent Cage UID for telemetry cross-reference.
- Unsaved cages show "Cage # unavailable (not saved)" by default; enabling UID reveals their live unique ID.
- Rat tooltip behavior, saved-ID indexing, mod ID, and external PSRIT build structure are unchanged.
- The game persists the setting using its built-in ModConfig service. No extra files in the installed mod folder.

## v0.1.5 - Cage ID tooltips
- Adds cage identification to existing hover tooltips for animal_cage items.
- Shows 'Cage #<uuid>' matching PS Ranching Tool's saved cage selector.
- Shows 'Cage UID: <uniqueId>' matching Ranching Telemetry's cageRecords[].uniqueId.
- Unsaved cages show their UID with '(no saved #)'.
- Retains existing rat ID tooltips without functional changes.
- Preserves separate PSRIT source/build and clean two-file staged mod folder.

## v0.1.4 - External source-kit layout / clean mod staging
- Source code and BUILD.cmd are now kept in PSRIT OUTSIDE the game's Mods folder.
- Build artifacts remain in PSRIT/src/bin and PSRIT/src/obj, never under Mods.
- Staging location is exactly PSRIT/MOVE CONTENTS TO MOD FOLDER/Mods/PS_Livestock_Identifier/.
- Only manifest.xml and the compiled PSLivestockIdentifier.dll are installed into the game.
- Added manual no-script build instructions if Windows flags a command script.
- No tooltip logic changes.

## v0.1.3 - Mod scanner build-folder fix
- Build from source in `%TEMP%`, outside the game's `Mods` scan path.
- Automatically delete old `src/bin`, `src/obj`, `bin`, and `obj` folders from this mod.
- Install only the compiled `PSLivestockIdentifier.dll` next to `manifest.xml`.
- Keep `Mods/PS_Livestock_Identifier` as the visible folder and
  `ps_livestock_identifier` as the internal mod ID.
- No changes to rat-ID matching or tooltip behavior.

## v0.1.2 - Compilation fix and naming
- Add missing reference to `UnityEngine.JSONSerializeModule.dll`.
- Name the mod `PS Livestock Identifier` and use `PS_Livestock_Identifier`.

## v0.1.1 - Build from Mods
- Allow source compilation from the game's Mods folder.

## v0.1.0 - Initial release
- Adds saved rat UUID to rat inventory hover tooltip, with live UID fallback.
