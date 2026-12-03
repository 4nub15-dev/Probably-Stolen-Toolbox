# PS Inventory Data Exporter (PSIDE) v0.1.16

A manual, read-only inventory snapshot exporter for Probably Stolen and compatible Toolbox webtools. The maintainer confirms v0.1.16 works in game, including the export toast. A standalone installation ZIP is prepared; public download pending.

## Compatibility and use

- Manifest targets game version `0.46D`; compatibility with other builds is unverified.
- Enable the mod and grant its declared `files` and `reflection-external` capabilities. Load a save and press Ctrl + L (or Ctrl + the configured base key). Typing, keybind capture, lost focus and extra Shift/Alt modifiers suppress the shortcut.
- The `export_root` setting is optional. Blank uses the installed mod folder. Files go to `GameSlot#/Saves/MM_DD_HH-mm-ss-GameDay##.json`, with collision suffixes when needed. Exports use `ps_inventory_data_exporter/0.4-raw`.
- Matching PS Livestock Identifier registries are optional and read only. Exports retain raw inventory, graph, tags and naming status. A missing registry does not block an ordinary export. A successful export displays the actual folder and filename for five seconds; capture warnings and failures are distinct.
- Import the JSON into a compatible Toolbox webtool, or open `snapshot-inspector.html` locally to inspect it. No network upload or native save modification is intended.

## Build from source (Windows)

Extract or clone outside the game's Mods directory. Close the game. Install the .NET SDK (the verification project targets .NET 8). The build uses Windows PowerShell and the locally installed game's Managed assemblies, including UnityEngine.TextRenderingModule.dll. No game assemblies are shipped.

Run `BUILD.cmd -StageOnly` from Command Prompt to compile and stage without installing. The script finds Steam libraries or asks for the game root; an optional explicit path can be supplied before `-StageOnly`. The output is `MOVE CONTENTS TO MOD FOLDER/Mods/ps_inventory_data_exporter/ps_inventory_data_exporter.dll` next to the tracked manifest. Only those two files belong in the install payload. `BUILD.cmd` without `-StageOnly` also attempts installation if the game is closed, with confirmation before moving old-name conflicts to a backup outside Mods.

## Install, update and remove

The prepared GitHub Release ZIP contains `Mods/ps_inventory_data_exporter/manifest.xml` and `Mods/ps_inventory_data_exporter/ps_inventory_data_exporter.dll`. Extract its contents into the game root (not into Mods again). Do not copy source, build scripts, tests, bin/obj or game assemblies into Mods. Existing mod-owned exports and settings should remain in place on update. Close the game before replacing the DLL or manifest; resolve older conflicting PSIDE.dll or ps_ranching_telemetry installations without deleting their data.

To remove, disable the mod and close the game. Back up the mod's existing exports/settings, then remove or move its manifest and DLL outside Mods; preserve any GameSlot folders or custom export directory you want to keep. No native save migration is required by this version.

## Verification and provenance

The CFF v0.1.16 numbered and Latest source ZIPs have identical SHA-256 `ddcc7c12af723270079af8599ec129ddea0d505c3296285b838d8f96e0919fc4`. Production C# sources, build scripts, project files, inspector and manifest are byte-for-byte unchanged. Private historical validation records remain in the project archive; identifying examples and test constants were replaced with synthetic ones for this repository import. The maintainer confirmed on December 3 that v0.1.16 compiled and worked in game after adding the toast notification. The supplied standalone ZIP contains the matching manifest (byte-identical to the source kit) and a managed DLL; ZIP CRC and PE/CLR signatures checked. Exact binary-to-source build equivalence has not been independently established. Existing managed verification requires installed game references and .NET 8. Run `dotnet run --project verification/Verification.csproj -c Release -p:PS_GAME_DIR="<game root>"` from this folder; optional inspector checks require Node and jsdom and generated test fixtures. Managed tests were not rerun in this environment. The maintainer's in-game confirmation is not a new exhaustive regression test.

See CHANGELOG.md and README-FIRST.txt for source-kit history. This is an unofficial, free community mod.

## Prepared release asset

`ps_inventory_data_exporter-0.1.16.zip` (28206 bytes), SHA-256 `3afb901d8fdfa98bdac713ee78e4cc66fdb2471b8db2716feea34b1854d19dac`. Contains only the install payload under `Mods/`. Planned release tag: `pside-v0.1.16`. Attached to the verified GitHub Release draft; publication pending.
