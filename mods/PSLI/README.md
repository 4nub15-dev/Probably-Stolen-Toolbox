# PS Livestock Identifier (PSLI) v0.4.0

Adds permanent rat and fish labels and native UIDs to tooltips in Probably Stolen, with optional cage UID display. The maintainer confirms v0.4.0 works in game. A standalone installation ZIP is prepared; public download pending.

## Compatibility and operation

The manifest targets game 0.46D and declares the `files` capability. Enable the mod and grant its declared file access. Rat and fish identities are recorded using positive, unambiguous native UIDs with matching save slot and exact run ID. Missing or ambiguous identity information does not produce a guessed name. Existing name reservations are retained for the run. The optional cage UID setting defaults off; saved cage numbers use the saved inventory index.

Identity records are stored beneath `Mods/PS_Livestock_Identifier/GameSlot#/Run-<run token>/`, in `rat-identities.json` and `fish-identities.json` (schema 1). The run token is the normalized GUID or a hash of the run ID. Registry writes validate the staged contents and preserve the previous file as a backup. The save observer reads the exact selected native save on load and observes completed slot writes, without relying on verbose logging. Enriched JSON copies go in the same run's `Saves/` folder with timestamped, collision-safe filenames. They contain `psli` metadata (`ps_livestock_identifier/enriched-save/1`), not modified native saves. PSIDE can read matching external registries; it is not required for PSLI.

## Build from source (Windows)

Keep this source outside the game Mods folder. Install the .NET SDK; test projects target .NET 8, and the runtime targets netstandard2.1. The build uses local installed game assemblies (`Assembly-CSharp`, `UnityEngine`, `UnityEngine.CoreModule`, `UnityEngine.JSONSerializeModule`). No game assemblies are shipped.

Close the game. Run `BUILD.cmd -StageOnly` from Command Prompt to compile and stage only, with optional game-root argument before `-StageOnly`. The script discovers Steam libraries or prompts for the game root. It refuses to proceed while `Mods/PS_Rat_Identifier_Tooltip` exists, even in StageOnly mode. The staged DLL belongs next to the manifest in `MOVE CONTENTS TO MOD FOLDER/Mods/PS_Livestock_Identifier/`. Running `BUILD.cmd` without `-StageOnly` also attempts installation when the game is closed; it preserves this installation's GameSlot folders and asks before moving conflicting files outside Mods.

## Install, upgrade and remove

The prepared GitHub Release ZIP contains only `Mods/PS_Livestock_Identifier/manifest.xml` and `Mods/PS_Livestock_Identifier/PSLivestockIdentifier.dll`. Extract into the game root, not into Mods again. Keep source, tests, build scripts, bin/obj and game assemblies outside Mods.

For an existing PSLI installation, close the game and back up the entire mod folder before replacing only the manifest and DLL. Keep the GameSlot folders intact. For an old PS Rat Identifier Tooltip installation, v0.4.0 removes legacy folder imports and modData migration; do not simply delete the old folder. Back up the old installation outside Mods, then move it outside Mods so both versions cannot load. If existing external schema-1 registries have matching slot/run/UID data, preserve their complete GameSlot#/Run-* subtrees (including backups and enriched copies) in the new installation before enabling it. Do not overwrite or merge competing registries or rename run folders to force a match. If compatibility or the matching run is uncertain, retain the originals and verify on a backup/test save first. Automatic migration is not included; a specific legacy-to-v0.4.0 upgrade regression has not been independently verified. No native save edits are needed.

To uninstall, disable the mod, close the game, and move the installed folder outside Mods, retaining its identity records and derived exports if desired. Do not delete native saves.

## Verification and provenance

The original CFF source ZIP (SHA-256 `06eba07001b2eb95e0d36b01ef002b90626115d103e6b6c0267d7151569e161e`) contained two identical project trees. On December 3, the numbered and Latest ZIPs were corrected in place to contain one tree of 34 original files, all byte-identical to the retained originals. Both corrected archives match SHA-256 `e7793703c7d3c87555b1d4db49db082d25f2e2978f9ec61e6c211db661fcd854`. This is a packaging-only correction, not a new mod version. Production C# sources, project files, manifest and build scripts are unchanged. Older private validation records and duplicate historical documentation remain in the archive. Historical release notes are marked as such; the optional real-fixture test now uses the supplied save header rather than a personal run ID. The current README and v0.4.0 release note describe the clean rebrand, superseding inconsistent historical promotion wording.

Run `dotnet run --project tests/IdentityTests.csproj -c Release` to execute the simulated game API tests (optional local native fixture argument after `--`). The capability checker is `dotnet run --project checks/ManifestCheck.csproj -c Release -p:GameRoot="<game root>" -- "<staged mod folder>"`. These require a suitable SDK; the checker additionally needs the actual game assembly. The maintainer confirmed on December 3 that v0.4.0 works in game. The supplied standalone ZIP contains the matching manifest (byte-identical to the source kit) and a managed DLL; ZIP CRC and PE/CLR signatures checked. Exact binary-to-source build equivalence has not been independently established. Managed tests and a specific legacy registry upgrade regression were not rerun in this environment.

Free, unofficial community mod.

## Prepared release asset

`PS_Livestock_Identifier-0.4.0.zip` (23060 bytes), SHA-256 `4086267826457945fa81cbf68a9754cec66fad3ceca8e0f45f67a063b627b28d`. Contains only the install payload under `Mods/`. Planned release tag: `psli-v0.4.0`. Attached to the verified GitHub Release draft; publication pending.
