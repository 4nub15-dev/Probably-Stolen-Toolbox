# Aquaculture input extension v1

The raw root schema stays ps_inventory_data_exporter/0.4-raw.
All new output belongs to one slot/run/day capture and uses its existing item
and node references. Animal identity remains the positive, unambiguous native
UID within that slot/run. Array order is retained for stock and ingredients.

## Live context

`aquacultureContext` has schema ps_inventory_data_exporter/aquaculture-context/1.

- `ras` carries battery, water and dispenser slots, stock-grid node references,
  ordered stock item references, filter-grid node references and filter slots.
- `dispensers` carries storage-grid references, ordered ingredient item references
  and the verified capacity constant.
- `adjacency` applies the verified GameGridInventory.IsAdjacent implementation
  to existing items. Other inventory implementations, including subclasses, report unavailable.
- `playerPower` carries isPowerOn, COMMERCIAL_POWER state and its state==2 unlock
  flag, active blackout status and whether that blackout affects the player.
- `definitions` includes copied public species/liquid scalar and array fields,
  meat-yield definitions, assembly identity, SHA-256, and registered item IDs.
- `extractionComplete` and `errors` describe live-context extraction only.

Null references represent empty/unavailable slots. An occupied object outside
capture bounds adds a reference error. No new graph nodes or native IDs are made.

## Typed captured inputs

`aquaculture.simulationInputs` has schema
ps_inventory_data_exporter/aquaculture-inputs/1. It contains dispensers, batteries,
filters and observedFoodItems. Each record retains recordId, uniqueId, identifier,
inventory disposition, parent/child links, parent inventory and observed ownership.
Dispenser records preserve every captured stored-calorie bucket and prion marker.
Battery records distinguish disposable, hypertech and current-converter state.
Existing fish entries gain simulationState with fertility/death/starvation markers,
egg/carcass measurements, shape snapshots and a parent-inventory reference.
Existing RAS entries gain a typed powerState.

Effective tags use a present modified entry first, including disabled entries.
Missing/disabled/unusable measurements are null. Marker absence is also null.
Use documented game defaults during a future simulation with explicit provenance.
Auto-blend and powered settings read valueBool, independently of valueEnabled.
Integer and float fields retain their native channels and raw units.

## Definitions and remaining gaps

The constants table is associated with audited Assembly-CSharp SHA-256
725cb999d019dff1ff31bed353c7f9bb8d81a7605a15de1f80f5a3a6cf7b1d05.
The exporter reports its loaded assembly MVID and on-disk assembly SHA-256.
Consumers must inspect matchesAuditedAssembly before applying audited constants.
Runtime species/liquid definitions are captured independently of that match.
No helper that initializes missing game tags is used for these values.

Registered item IDs combine DirectoryMaster and PreBuiltItemHelper keys.
These IDs include non-food items. They do not establish calorie values, eligibility,
localized names, yields, or ownership for unobserved items. foodCatalogueComplete
remains false. Factory invocation would create game objects and can allocate IDs.
A complete food catalogue requires a separate verified definition extraction.

No next-day calculation is executed by this exporter. No effect duration, lineage,
placement success, RNG result, or accurate future power state is promised.
Source inspection is pending compilation and live validation by the user.
Fresh captures and actual consecutive-day comparisons remain required.
