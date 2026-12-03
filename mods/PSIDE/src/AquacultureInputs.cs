using System;
using System.Collections.Generic;

namespace ps_inventory_data_exporter
{
    // Builds typed convenience data from captured dictionaries. Existing raw
    // records remain authoritative and no game objects are accessed here.
    internal static class AquacultureInputs
    {
        private static object Get(Dictionary<string, object> map, string key)
        {
            object value;
            return map != null && map.TryGetValue(key, out value) ? value : null;
        }

        private static Dictionary<string, object> Tag(Dictionary<string, object> record, string key)
        {
            return PsliFishNames.Tag(record, key);
        }

        private static object Value(Dictionary<string, object> record, string key, string field)
        {
            var tag = Tag(record, key);
            return tag != null && Get(tag, "valueEnabled") is bool && (bool)tag["valueEnabled"] ? Get(tag, field) : null;
        }

        private static object Integer(Dictionary<string, object> record, string key)
        {
            object value = Value(record, key, "valueInt");
            return value is int ? value : null;
        }

        private static object Float(Dictionary<string, object> record, string key)
        {
            object value = Value(record, key, "valueFloat");
            return value is float && !Single.IsNaN((float)value) && !Single.IsInfinity((float)value) ? value : null;
        }

        private static object Boolean(Dictionary<string, object> record, string key)
        {
            object value = Value(record, key, "valueBool");
            return value is bool ? value : null;
        }

        private static object Marker(Dictionary<string, object> record, string key)
        {
            var tag = Tag(record, key);
            object value = Get(tag, "valueEnabled");
            return value is bool ? value : null;
        }

        private static Dictionary<string, object> Reference(Dictionary<string, object> record)
        {
            return RawInventoryCapture.Obj("recordId", record["recordId"], "uniqueId", record["uniqueId"],
                "identifier", record["identifier"], "inventoryDisposition", record["inventoryDisposition"],
                "parentRecordIds", record["parentRecordIds"], "childRecordIds", record["childRecordIds"],
                "parentInventoryRef", record["parentInventoryRef"], "isOwned", Marker(record, "IS_OWNED_TAG"));
        }

        private static IEnumerable<string> TagKeys(Dictionary<string, object> record)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (string state in new[] { "state", "modifiedState" })
            {
                var tags = Get(record, state) as Dictionary<string, object>;
                if (tags != null) foreach (string key in tags.Keys) keys.Add(key);
            }
            var ordered = new List<string>(keys);
            ordered.Sort(StringComparer.Ordinal);
            return ordered;
        }

        private static Dictionary<string, object> Dispenser(Dictionary<string, object> record)
        {
            var result = Reference(record);
            result["storedKcal"] = Integer(record, "STORED_KCAL_TAG");
            result["targetPercent"] = Integer(record, "FEED_DISPENSER_TARGET_PERCENT_INT");
            result["autoBlend"] = Boolean(record, "FEED_DISPENSER_AUTO_BLEND_BOOL");
            // Missing target tags retain null. The exported rules describe the
            // game's fallback of 85 without inventing an observed tag value.
            var buckets = new Dictionary<string, object>(StringComparer.Ordinal);
            var prionFlags = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (string key in TagKeys(record))
            {
                if (key.StartsWith("STORED_PRION_", StringComparison.Ordinal)) prionFlags[key] = Marker(record, key);
                else if (key.StartsWith("STORED_", StringComparison.Ordinal) && key != "STORED_KCAL_TAG")
                    buckets[key] = Integer(record, key);
            }
            result["storedBucketsKcal"] = buckets;
            result["prionFlags"] = prionFlags;
            return result;
        }

        private static Dictionary<string, object> Battery(Dictionary<string, object> record)
        {
            var result = Reference(record);
            result["energy"] = Integer(record, "power_source_item_energy");
            result["maxEnergy"] = Integer(record, "power_source_item_max_energy");
            result["bandwidth"] = Integer(record, "power_source_item_bandwidth");
            result["recharge"] = Integer(record, "power_source_item_recharge");
            result["disposable"] = Marker(record, "POWER_SOURCE_ITEM_DISPOSABLE_TAG");
            result["hypertech"] = Marker(record, "HYPERTECH_BATTERY_TAG");
            result["hypertechOutput"] = Integer(record, "HYPERTECH_BATTERY_OUTPUT_INT");
            result["hypertechUpgradeCount"] = Integer(record, "HYPERTECH_BATTERY_UPGRADE_COUNT_INT");
            result["currentConverter"] = Marker(record, "CURRENT_CONVERTER_TAG");
            result["converterOn"] = Boolean(record, "CURRENT_CONVERTER_ON_BOOL");
            result["converterRate"] = Float(record, "CURRENT_CONVERTER_RATE_FLOAT");
            return result;
        }

        private static Dictionary<string, object> Filter(Dictionary<string, object> record)
        {
            var result = Reference(record);
            result["particleSize"] = Integer(record, "FILTER_SIZE_TAG");
            result["durability"] = Integer(record, "DURABILITY_TAG");
            result["uvFilter"] = (string)record["identifier"] == "uv_filter";
            return result;
        }

        private static Dictionary<string, object> Food(Dictionary<string, object> record)
        {
            var result = Reference(record);
            result["name"] = record["name"];
            result["unitCount"] = record["unitCount"];
            result["calories"] = Integer(record, "CALORIE_VALUE_TAG");
            result["calorieTagEnabled"] = Marker(record, "CALORIE_VALUE_TAG");
            result["canned"] = Marker(record, "CANNED_FOOD_TAG");
            result["meatMarker"] = Marker(record, "MEAT_FOOD_TAG");
            result["meatType"] = Value(record, "MEAT_TYPE_TAG", "internalValueString") as string;
            result["industrialFeed"] = Marker(record, "INDUSTRIAL_FISH_FEED_TAG");
            result["pellet"] = Marker(record, "GUTTERFLOW_PELLET_TAG");
            result["taintedPellet"] = Marker(record, "GUTTERFLOW_TAINTED_TAG");
            result["animalPrion"] = Marker(record, "ANIMAL_PRION_TAG");
            result["animalItem"] = Marker(record, "ANIMAL_ITEM_TAG");
            result["fishItem"] = Marker(record, "FISH_ITEM_TAG");
            result["metadataBasis"] = "observed_item_state_variable_values_not_a_factory_default";
            return result;
        }

        internal static void Attach(Dictionary<string, object> snapshot)
        {
            var aquaculture = Get(snapshot, "aquaculture") as Dictionary<string, object>;
            var records = Get(snapshot, "inventoryItems") as List<object>;
            if (aquaculture == null || records == null) return;
            var byId = new Dictionary<string, Dictionary<string, object>>(StringComparer.Ordinal);
            var dispensers = new List<object>();
            var batteries = new List<object>();
            var filters = new List<object>();
            var foods = new List<object>();
            foreach (Dictionary<string, object> record in records)
            {
                byId.Add((string)record["recordId"], record);
                if ((string)record["identifier"] == "livestock_feed_dispenser" || PsliFishNames.Enabled(record, "FEED_DISPENSER_TAG"))
                    dispensers.Add(Dispenser(record));
                if (PsliFishNames.Enabled(record, "power_source_item")) batteries.Add(Battery(record));
                if (PsliFishNames.Enabled(record, "WATER_FILTER") || (string)record["identifier"] == "uv_filter")
                    filters.Add(Filter(record));
                if (PsliFishNames.Enabled(record, "CALORIE_VALUE_TAG") || PsliFishNames.Enabled(record, "ANIMAL_ITEM_TAG") ||
                    PsliFishNames.Enabled(record, "FISH_ITEM_TAG")) foods.Add(Food(record));
            }
            foreach (Dictionary<string, object> fish in (List<object>)aquaculture["fish"])
            {
                var record = byId[(string)fish["recordId"]];
                fish["simulationState"] = RawInventoryCapture.Obj(
                    "fertilized", Marker(record, "FISH_FERTILIZED_TAG"),
                    "dead", Marker(record, "FISH_IS_DEAD_TAG"),
                    "starving", Marker(record, "FISH_IS_STARVING_TAG"),
                    "eggGrams", Float(record, "FISH_EGG_GRAMS_TAG"),
                    "carcassKcal", Integer(record, "FISH_CARCASS_KCAL_TAG"),
                    "parentInventoryRef", record["parentInventoryRef"],
                    "itemShape", record["itemShape"], "itemModifiedShape", record["itemModifiedShape"]);
            }
            foreach (Dictionary<string, object> ras in (List<object>)aquaculture["ras"])
            {
                var record = byId[(string)ras["recordId"]];
                ras["powerState"] = RawInventoryCapture.Obj("drawnPower", Integer(record, "machinery_drawn_power"),
                    "receivedPower", Integer(record, "machinery_received_power"),
                    "powered", Boolean(record, "is_machinery_powered"));
            }
            aquaculture["simulationInputs"] = RawInventoryCapture.Obj(
                "schema", "ps_inventory_data_exporter/aquaculture-inputs/1", "dispensers", dispensers,
                "batteries", batteries, "filters", filters, "observedFoodItems", foods,
                "includesHistoricalRecords", true, "countingPolicy", "current_disposition_only_for_stock_totals",
                "missingValues", "null_means_unobserved_disabled_or_invalid. Consult_raw_tags_for_detail",
                "foodCatalogueComplete", false, "forecastValidated", false);
        }
    }
}
