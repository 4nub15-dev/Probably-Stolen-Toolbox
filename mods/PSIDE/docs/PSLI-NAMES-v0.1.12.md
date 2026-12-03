# PSIDE v0.1.12: Read-only rat identity registry integration

This is an explicitly requested feature added **on top of v0.1.11**, preserving
its user-confirmed Ctrl + L shortcut, typing guard, manual snapshot workflow,
raw schema and data capture.

## Registry lookup

At Ctrl + L export time, resolve the installed PS Livestock Identifier mod
(`ps_livestock_identifier`). If not available from the loader's mod-ID path,
use the known sibling folder `Mods/PS_Livestock_Identifier` beside PSIDE only.
Do not search past runs or unrelated locations. Use exact active slot and
run ID from `PlayerStore`. The registry filename is `rat-identities.json`,
under `GameSlot#/Run-<lowercase GUID without dashes>` for GUID runs, matching
PSLI v0.2.3; other run IDs follow the mod's SHA-256 normalization.

Synthetic example:
`Mods/PS_Livestock_Identifier/GameSlot4/Run-123456789abc4def8123456789abcdef/rat-identities.json`

The file is opened **read-only** with file sharing and parsed strictly as the
existing PSLI schema-1 registry. The file is never modified, copied back or
regenerated. The normal inventory export is still written if that registry
is unavailable. No alternative registry from another run is substituted.

## Additive output

- Top-level `psli` includes status/reason, matching context, source file hash,
  identity registry with historical reservations and match counts.
- Each rat item additionally has `psliName`, `psliIdentity` and
  `psliIdentityStatus`.
- Only current unambiguous positive UID rats receive matched names; sold/departed
  records are not presented as live animals.
- Existing custom personal names, native UIDs, saved references, raw tag states,
  graph, inventories and file paths remain intact.
- `psli.status=available` and matched count in F8 indicate a successful lookup.
  Missing or corrupt data is explicitly diagnosed without blocking raw export.
- The offline snapshot inspector displays and searches imported labels.
- The schema remains `ps_inventory_data_exporter/0.4-raw`.

The earlier v0.1.10 registry-reader draft was not an authorized release. Its
source, parsing and tests were reviewed and adapted to the approved v0.1.11
baseline rather than replacing the working build.

## Validation status

The two component versions were previously compiled independently, but **the
combined v0.1.12 production DLL has not been compiled or run in-game in this
environment**. BUILD.cmd compiles against the user's installed game on Windows
and refreshes the staging/install DLL. Unit and inspector test sources are
included; see verification/README.txt.

After installing, open the same save in game with PSLI enabled; press Ctrl+L.
Open the new JSON and confirm `psli.status`, `matchedCurrentRats` and names
against tooltip labels. If unavailable, inspect `psli.reason` and the F8 log.
