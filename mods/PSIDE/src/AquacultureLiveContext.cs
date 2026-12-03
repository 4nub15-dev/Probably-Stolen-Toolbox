using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.Security.Cryptography;

namespace ps_inventory_data_exporter
{
    // Reads existing live references only. No factories, tag getters, native IDs,
    // callbacks, item placement, saves, or game-state setters are invoked.
    internal sealed class AquacultureLiveContext
    {
        private readonly IDictionary<GameItem, string> itemIds;
        private readonly Func<GraphNodeStorage, string> nodeReference;
        private readonly List<object> errors = new List<object>();

        internal AquacultureLiveContext(IDictionary<GameItem, string> itemIds,
            Func<GraphNodeStorage, string> nodeReference)
        {
            this.itemIds = itemIds;
            this.nodeReference = nodeReference;
        }

        internal Dictionary<string, object> Capture(PlayerStore store, IEnumerable<GameItem> items)
        {
            var systems = new List<object>();
            var dispensers = new List<object>();
            var adjacency = new List<object>();
            foreach (GameItem item in items)
            {
                if (item == null) continue;
                if (item.identifier == "ras" || Enabled(item, "RAS_TAG"))
                    Read("ras." + ItemReference(item), () => systems.Add(Ras(item)));
                if (item.identifier == "livestock_feed_dispenser" || Enabled(item, "FEED_DISPENSER_TAG"))
                    Read("dispenser." + ItemReference(item), () => dispensers.Add(Dispenser(item)));
                if (item.identifier == "ras" || item.identifier == "powerblock" || Enabled(item, "RAS_TAG"))
                    Read("adjacency." + ItemReference(item), () => adjacency.Add(Adjacent(item)));
            }
            Dictionary<string, object> player = null;
            Dictionary<string, object> definitions = null;
            Read("playerPower", () => player = PlayerPower(store));
            Read("definitions", () => definitions = Definitions());
            return RawInventoryCapture.Obj("schema", "ps_inventory_data_exporter/aquaculture-context/1",
                "ras", systems, "dispensers", dispensers, "adjacency", adjacency,
                "playerPower", player, "definitions", definitions,
                "extractionComplete", errors.Count == 0, "errors", errors,
                "forecastValidated", false);
        }

        private void Read(string section, Action read)
        {
            try { read(); }
            catch (Exception ex) { errors.Add(RawInventoryCapture.Obj("section", section, "reason", ex.Message)); }
        }

        private string ItemReference(GameItem item)
        {
            if (item == null) return null;
            string reference;
            if (itemIds.TryGetValue(item, out reference)) return reference;
            errors.Add(RawInventoryCapture.Obj("section", "reference", "reason", "live_item_outside_bounded_capture"));
            return null;
        }

        private string NodeReference(GraphNodeStorage value)
        {
            if (value == null) return null;
            string reference = nodeReference(value);
            if (reference == null)
                errors.Add(RawInventoryCapture.Obj("section", "reference", "reason", "live_node_outside_bounded_capture"));
            return reference;
        }

        private static bool Enabled(GameItem item, string key)
        {
            TagState tag;
            if (item.modifiedState != null && item.modifiedState.dict != null && item.modifiedState.dict.TryGetValue(key, out tag))
                return tag != null && tag.valueEnabled;
            return item.state != null && item.state.dict != null && item.state.dict.TryGetValue(key, out tag) &&
                tag != null && tag.valueEnabled;
        }

        private Dictionary<string, object> Slot(GameSlotInventory slot)
        {
            return slot == null ? null : RawInventoryCapture.Obj("nodeRef", NodeReference(slot),
                "itemRecordId", ItemReference(slot.childItem));
        }

        private List<string> OrderedItems(GameInventory inventory)
        {
            if (inventory == null || inventory.childItems == null) return null;
            var result = new List<string>();
            foreach (GameItem item in inventory.childItems) result.Add(ItemReference(item));
            return result;
        }

        private Dictionary<string, object> Ras(GameItem item)
        {
            GameGridInventory stock = MachineRAS.GetTankGrid(item);
            GridPixelElement filterGrid = MachineRAS.GetFilterGrid(item);
            var filters = new List<object>();
            if (filterGrid != null && filterGrid.children != null)
                foreach (GraphNodeStorage child in filterGrid.children)
                {
                    var slot = child as GameSlotInventory;
                    if (slot != null) filters.Add(Slot(slot));
                }
            return RawInventoryCapture.Obj("recordId", ItemReference(item),
                "stockGridNodeRef", NodeReference(stock), "orderedStockRecordIds", OrderedItems(stock),
                "batterySlot", Slot(MachineHelper.GetBatterySlot(item)),
                "waterSlot", Slot(MachineRAS.GetWaterSlot(item)),
                "dispenserSlot", Slot(MachineRAS.GetDispenserSlot(item)),
                "filterGridNodeRef", NodeReference(filterGrid),
                "filterSlots", filterGrid == null ? null : (object)filters,
                "relationshipBasis", "existing_machine_body_storage_references");
        }

        private Dictionary<string, object> Dispenser(GameItem item)
        {
            GameGridInventory grid = MachineFeedDispenser.GetStorageGrid(item);
            return RawInventoryCapture.Obj("recordId", ItemReference(item), "storageGridNodeRef", NodeReference(grid),
                "orderedIngredientRecordIds", OrderedItems(grid), "capacityKcal", MachineFeedDispenser.MAX_KCAL,
                "relationshipBasis", "existing_dispenser_storage_reference");
        }

        private Dictionary<string, object> Adjacent(GameItem item)
        {
            // The verified grid implementation checks intersections on new shape
            // copies. Avoid invoking unknown modded inventory implementations.
            var grid = item.parentInventory as GameGridInventory;
            if (grid == null || grid.GetType() != typeof(GameGridInventory))
                return RawInventoryCapture.Obj("recordId", ItemReference(item), "status", "unavailable",
                    "reason", "parent_is_not_the_verified_grid_inventory_implementation", "adjacentRecordIds", null);
            var result = new List<string>();
            SlotMarker marker = grid.GetIncompleteItemInventorySlot(item);
            foreach (GameItem candidate in grid.childItems)
                if (candidate != null && !ReferenceEquals(candidate, item) &&
                    grid.IsAdjacent(marker, grid.GetIncompleteItemInventorySlot(candidate)))
                    result.Add(ItemReference(candidate));
            return RawInventoryCapture.Obj("recordId", ItemReference(item), "status", "available", "reason", null,
                "parentInventoryNodeRef", NodeReference(grid), "adjacentRecordIds", result,
                "relationshipBasis", "GameGridInventory.IsAdjacent_on_existing_items");
        }

        private static Dictionary<string, object> PlayerPower(PlayerStore store)
        {
            if (store == null) return null;
            NetworkUpgrade upgrade = null;
            if (store.networkUpgrade != null) store.networkUpgrade.TryGetValue("COMMERCIAL_POWER", out upgrade);
            var result = RawInventoryCapture.Obj("isPowerOn", store.isPowerOn,
                "commercialPowerState", upgrade == null ? null : (object)upgrade.state,
                "commercialPowerUnlocked", upgrade == null ? null : (object)(upgrade.state == 2),
                "blackoutActive", null, "blackoutAffectsPlayer", null);
            var events = StoreStation.Instance == null ? null : StoreStation.Instance.storeEventManager;
            if (events != null)
            {
                bool active = events.IsBlackoutEventActive();
                result["blackoutActive"] = active;
                result["blackoutAffectsPlayer"] = active && events.IsPlayerAffectedByBlackout();
            }
            return result;
        }

        private static Dictionary<string, object> DefinitionFields(object definition)
        {
            var result = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (FieldInfo field in definition.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                Type type = field.FieldType;
                if (type.IsPrimitive || type.IsEnum || type == typeof(string)) result[field.Name] = field.GetValue(definition);
                else if (type == typeof(int[]) || type == typeof(float[]) || type == typeof(string[]))
                {
                    var value = field.GetValue(definition) as Array;
                    result[field.Name] = value == null ? null : value.Clone();
                }
            }
            return result;
        }

        private static Dictionary<string, object> Definitions()
        {
            var species = new List<object>();
            foreach (var pair in FishSpecies.All)
            {
                var definition = DefinitionFields(pair.Value);
                var yields = new List<object>();
                if (pair.Value.meatItems != null)
                    foreach (var meatYield in pair.Value.meatItems)
                        yields.Add(RawInventoryCapture.Obj("identifier", meatYield.id, "kcal", meatYield.kcal));
                definition["meatItems"] = yields;
                species.Add(definition);
            }
            var liquids = new List<object>();
            foreach (Liquid liquid in Liquid.Liquids) liquids.Add(DefinitionFields(liquid));
            var identifiers = new HashSet<string>(DirectoryMaster.GetIdentifierList<GameItem>(), StringComparer.Ordinal);
            if (PreBuiltItemHelper.preBuiltItems != null)
                foreach (string identifier in PreBuiltItemHelper.preBuiltItems.Keys) identifiers.Add(identifier);
            var orderedIdentifiers = new List<string>(identifiers);
            orderedIdentifiers.Sort(StringComparer.Ordinal);
            Assembly assembly = typeof(GameItem).Assembly;
            const string auditedHash = "725cb999d019dff1ff31bed353c7f9bb8d81a7605a15de1f80f5a3a6cf7b1d05";
            string currentHash = null;
            string fingerprintError = null;
            try
            {
                using (var stream = new FileStream(assembly.Location, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete))
                using (SHA256 sha = SHA256.Create())
                    currentHash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            }
            catch (Exception ex) { fingerprintError = ex.Message; }
            return RawInventoryCapture.Obj("schema", "ps_inventory_data_exporter/aquaculture-definitions/1",
                "assemblyName", assembly.GetName().Name, "assemblyVersion", assembly.GetName().Version.ToString(),
                "assemblyModuleVersionId", assembly.ManifestModule.ModuleVersionId.ToString(),
                "assemblySha256", currentHash, "assemblyFingerprintError", fingerprintError,
                "species", species, "liquids", liquids,
                "registeredItemIdentifiers", orderedIdentifiers,
                "registeredIdentifiersPolicy", "DirectoryMaster_and_prebuilt_keys_only_no_factories_invoked",
                "foodCatalogueComplete", false,
                "foodCatalogueReason", "unobserved_item_food_metadata_requires_separate_verified_definition_extraction",
                "verifiedRules", RawInventoryCapture.Obj("revision", "0.46D-aquaculture-audit-1",
                    "runtimeVerified", false, "numericSemantics", "Unity_float32_and_Unity_rounding",
                    "dispenserCapacityKcal", MachineFeedDispenser.MAX_KCAL,
                    "growthSatietyFraction", 0.375f, "feedingTriggerFraction", 0.75f,
                    "defaultDispenserTargetPercent", 85, "minimumNightlyDrainKcal", 5,
                    "industrialGrowthPenalty", 0.25f, "growthProgressFloorEpsilon", 0.001f,
                    "rawLiquidUnitsPerMl", 1000, "powerBlocCharge", 2, "commercialPowerBlocCharge", 4,
                    "ruleSource", "AquacultureHelper_MachineFeedDispenser_MachineRAS_FurnitureItemDirectory",
                    "auditedAssemblySha256", auditedHash,
                    "matchesAuditedAssembly", currentHash == null ? null : (object)(currentHash == auditedHash),
                    "applicability", "constants_require_matching_audited_assembly_and_runtime_validation"));
        }
    }
}
