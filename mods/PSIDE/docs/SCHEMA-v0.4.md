# ps_inventory_data_exporter raw snapshot schema 0.4

Introduced by mod v0.1.9. Schema identifier: `ps_inventory_data_exporter/0.4-raw`.

This captures raw inventory state and structural relationships. It contains no breeding forecasts, crowding thresholds, food calculations, repair formulas or recommendations. Current PSRT versions import this schema. v0.1.11 changes the keyboard trigger only; the raw snapshot format is unchanged.

## Top-level records

| Field | Meaning |
|---|---|
| `schema`, `modVersion` | Format and exporter release. |
| `slotId`, `gameDay`, `runId`, `runNumber` | Live slot/day and available run identity. Scope identity comparisons to this context. |
| `exportedUtc`, `exportedLocal` | Capture timestamps. Local includes its UTC offset. |
| `lastSavedAt`, `lastSavedGameVersion` | PlayerStore's last-save metadata. These do not claim the current snapshot was saved. |
| `compiledAgainstGameBuild` | Compatibility target, currently 0.46D. |
| `enumeratedItemCount` | Initial `FindAllItem(true)` list length. |
| `itemCount`, `inventoryItems` | Distinct item objects found by initial enumeration plus connected graph/root traversal. These can exceed the initial count. |
| `inventoryGraph`, `inventorySources` | Observed nodes, edges and live source roots. |
| `*RecordIds` | Indexes into inventoryItems, not repeated raw copies. |
| `savedIdentitySources` | Last-saved inventory decoding results. |
| `dataQuality` | Field-read counts, explicit errors and observed identity/link coverage. |

There is no item/attribute blacklist during this validation release. Unrecognized objects and unknown tags are retained. Non-inventory player systems are not exported. UI renderers, Unity runtime objects, delegates, callbacks and static implementation fields are excluded from raw item-feature traversal.

Counts and category indexes describe captured objects, including history when present. They are not available-stock totals. The supply index is a convenience search index; failure to match it never discards the underlying object.

## Identity: keep live references and saved numbers separate

- `recordId` (`item:N`) identifies one object within this capture.
- `nodeRef` (`node:N`) identifies a graph node within this capture.
- `uniqueId` is the live game item ID. Duplicate values are reported, not silently deduplicated. Cross-run persistence is not assumed.
- `uuid` and `saveUuid` are aliases for the last-saved inventory-local UUID when a mapping exists. Neither is a synthetic live UUID. Zero is valid. Missing is null.
- `saveInventorySource` scopes the saved UUID. `savedReference` also preserves saved child UUIDs/inventory-node indexes, candidate references, ambiguity and lookup provenance.
- Matching follows the working preserved saved-inventory eleven-source ordering and last-match rule for rats. A rat born since the last save has no saved number until a corresponding saved record exists.

Saved references can lag movements, births, deaths and other current state. They are never used to manufacture live parent links. A saved number may change between saves. Only compare identical slot/run/snapshot contexts when checking displayed Rat # values.

## Raw item fields

Items preserve identifiers/display strings, runtime item type, quantities, item types, four native unit-value fields, sprite paths, original/modified tag states, original/modified shapes, modified origins, features and additional scalar fields.

`state` maps every original dictionary key to all raw TagState instance fields. `modifiedState` independently captures the effective dictionary. `_keys` and `_values` are paired, sorted original-state arrays for consumers familiar with native save layout. They retain disabled/empty tags that the game's save serializer may omit.

Each ordinary TagState has nine fields:

1. `<identifier>k__BackingField`
2. `<identifierName>k__BackingField`
3. `valueEnabled`
4. `internalValueString`
5. `valueInt`
6. `valueFloat`
7. `valueLong`
8. `valueDouble`
9. `valueBool`

Reflection copies all actual instance fields instead of maintaining a per-tag whitelist. A null raw value or a field-read failure is recorded in diagnostics. No absent tag is queried through `GetTag` or `GetTagReadonly` because the game's lookup path can insert a missing entry.

The supplied assembly shows `GameItem.IsTag` consulting `modifiedState.IsTag`, which checks `TagState.valueEnabled`. This resolves the earlier false-boolean question at the API level: the marker's boolean storage slot is separate from its enable flag. The exporter preserves both; this release does not change PSRT status interpretation.

Both `itemShape` and `itemModifiedShape` preserve the eight native shape fields: minX, minY, flipped, orientation, width and height under their exact backing-field names, plus `data` and `outside`. Byte arrays are JSON integer arrays, including zero cells. No occupancy/crowding calculation is performed.

## Live graph

Each graph node contains its local reference, runtime type, observed parent and child node references, and independent read-success flags. Item nodes refer to `recordId`. Inventory nodes also include their identifier, owner node, raw grid shape where available and lock overrides.

Item `parentInventoryRef` names the actual current inventory node. `parentRecordIds`/`childRecordIds` traverse non-item connectors until the nearest item on each path. `ancestorCageRecordIds` names observed animal-cage ancestors. The full graph remains available when several owners/paths exist. Traversal is cycle-safe and deduplicates objects by reference, never by numeric UID.

`inventorySources` is the set of current root memberships. A singular `inventorySource` is provided only for exactly one membership. Multiple roots remain explicit. Sources use native stream names where they have an actual corresponding live root, with additional live front-counter/afterhours context.

`inventoryDisposition` is:

- `historical`: only reachable from soldInvJSON root.
- `current`: reachable from known current roots and not the sold root.
- `ambiguous`: reachable from both historical/current roots.
- `unclassified`: not reachable from a named root.

Top-level current/historical/unclassified indexes preserve that separation. `availability: not_evaluated` is intentional: being on a live counter or in an inventory is not proof of ownership or availability as a supply.

## Cleaner Robot

Confirmed from the supplied game assembly: internal identifier `vacuum_robot`; tags `VACUUM_INCINERATOR_UPGRADED_TAG` and `VACUUM_INCINERATOR_ON_TAG`. All its tags, item features and nested inventories are captured when an object is present. Historical live robot coverage was not established. Factory-code evidence and synthetic structure checks do not substitute for testing an actual owned robot. Power/cleaning forecasts remain PSRT work.

## JSON and file integrity

Enums are quoted strings. Numeric formatting is invariant and round-trippable. Non-finite floats/doubles are represented as `{"$number":"NaN|Infinity|-Infinity","$type":"System.Single|System.Double"}` instead of invalid tokens or silently losing the value. All ordinary integral storage, including 64-bit integers, remains JSON numeric data. Browser JSON parsing can round numbers outside its exact-integer range, so keep the original export for exact values.

Strings escape controls, quotes, backslashes and UTF-16 surrogate units. Unknown unsupported JSON object types abort serialization rather than producing a plausible but incorrect string.

Only completed UTF-8 files receive the final `.json` name. Existing snapshots are never overwritten; same-second collisions receive numeric suffixes. Default/custom roots retain `GameSlot#/Saves/` and the `MM_DD_HH-mm-ss-GameDay##.json` convention.

Limits are explicit: 10,000 distinct items, 50,000 graph nodes and 64 million output characters. Oversize captures abort instead of writing a truncated success. Read failures can produce an inspectable capture with `captureComplete=false`. That flag means reads completed, not that the exporter independently verified gameplay correctness.

## First game validation

Close the game, run BUILD.cmd using the established installer, load the slot, and press Ctrl + the configured key (default L) once. Inspect the new JSON before changing the tool importer. Compare one named rat's tooltip number, current cage location, shapes and raw tags with the running game. A larger count than older diagnostic exports is possible because previously missed roots/nested objects and sold history are now traversed.

If a capture fails or reports errors, preserve the file and the relevant F8 log. Do not force-save merely to fill missing saved Rat # mappings.

## v0.1.11 trigger

The approved hotkey-only release defaults to Ctrl + L and blocks export during game text entry. The raw schema and item records are unchanged from v0.1.9. The separately built, unapproved v0.1.10 naming metadata is not included.
