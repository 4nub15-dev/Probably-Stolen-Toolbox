# PS Inventory Data Exporter (PSIDE) v0.1.17

A manual, read-only inventory snapshot exporter for Probably Stolen and compatible Toolbox webtools. Full aquaculture capture is restored while retaining the five-second export notification. A fresh v0.1.17 export was verified, including the restored aquaculture context. Download the installation ZIP from GitHub Releases.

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

The installation ZIP must contain `Mods/ps_inventory_data_exporter/manifest.xml` and `Mods/ps_inventory_data_exporter/ps_inventory_data_exporter.dll`. Extract its contents into the game root (not into Mods again). Do not copy source, build scripts, tests, bin/obj or game assemblies into Mods. Existing mod-owned exports and settings should remain in place on update. Close the game before replacing the DLL or manifest; resolve older conflicting PSIDE.dll or ps_ranching_telemetry installations without deleting their data.

To remove, disable the mod and close the game. Back up the mod's existing exports/settings, then remove or move its manifest and DLL outside Mods; preserve any GameSlot folders or custom export directory you want to keep. No native save migration is required by this version.

## Verification and provenance

A fresh v0.1.17 export was generated on game build 0.46D on December 3. Raw capture and aquaculture context are complete with no errors; Aquaponics v0.1.20 displays conditional forecasts again. The maintainer also confirmed Ranching and Wine imports work. The separately compiled distribution ZIP was inspected for expected components, matching manifest, archive integrity and detectable personal build paths. Exact binary/source equivalence was not independently established. The old v0.1.16 release omits full aquaculture context. The production source is recovered from the tested source; existing public test fixtures remain sanitized.

For distribution, compile Release with DebugType=None and DebugSymbols=false against the locally installed game's Managed assemblies. Inspect the actual DLL for embedded local paths before packaging. No PDBs, game assemblies, settings or exports belong in the ZIP. No Steam account authentication is required by the mod.

See CHANGELOG.md and docs/AQUACULTURE-INPUTS-v1.md. This is an unofficial, free community mod.

## Distribution package

`ps_inventory_data_exporter-0.1.17.zip` (35,459 bytes), SHA-256 `07389680d8ff63e71fb5bb86205da06493f60395cdaf7b46bcbebf819658ccf7`. [Release](https://github.com/4nub15-dev/Probably-Stolen-Toolbox/releases/tag/pside-v0.1.17).
