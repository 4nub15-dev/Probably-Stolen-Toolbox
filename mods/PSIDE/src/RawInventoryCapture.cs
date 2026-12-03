using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ps_inventory_data_exporter
{
    // All IDs beginning item:/node: are local to this capture. Saved UUIDs are
    // explicitly last-save references, never substituted for current graph links.
    internal sealed class RawInventoryCapture
    {
        private const int MaxNodes = 50000;
        private const int MaxItems = 10000;
        private readonly Dictionary<GraphNodeStorage, Node> nodes =
            new Dictionary<GraphNodeStorage, Node>(ReferenceComparer<GraphNodeStorage>.Instance);
        private readonly List<Node> ordered = new List<Node>();
        private readonly Dictionary<GameItem, string> itemIds =
            new Dictionary<GameItem, string>(ReferenceComparer<GameItem>.Instance);
        private readonly List<GameItem> items = new List<GameItem>();
        private readonly List<object> errors = new List<object>();
        private readonly List<Root> roots = new List<Root>();
        private readonly SavedIdentityIndex saved = new SavedIdentityIndex();
        private int stateReadCount, modifiedStateReadCount, shapeReadCount, modifiedShapeReadCount;
        private int taggedCount, ownerCount, cageRatCount, mappedRatCount;

        private sealed class Node
        {
            internal string Id;
            internal GraphNodeStorage Value;
            internal readonly List<Node> Parents = new List<Node>();
            internal readonly List<Node> Children = new List<Node>();
            internal readonly HashSet<string> Sources = new HashSet<string>(StringComparer.Ordinal);
            internal bool ParentsRead, ChildrenRead;
        }
        private sealed class Root
        {
            internal string Source;
            internal Node Node;
            internal bool Historical;
        }

        internal static Dictionary<string, object> Obj(params object[] pairs)
        {
            var d = new Dictionary<string, object>(StringComparer.Ordinal);
            for (int i = 0; i < pairs.Length; i += 2) d.Add((string)pairs[i], pairs[i + 1]);
            return d;
        }

        internal Dictionary<string, object> Capture(PlayerStore store, List<GameItem> discovered,
            EmporiumEntry entry, int slot, int day)
        {
            // Preserve the eleven-source ordering and last-match rule for saved references.
            saved.ReadStore(store);
            AddRoots(entry);
            foreach (GameItem item in discovered) if (item != null) AddNode(item);
            var snapshot = Finish(store, discovered.Count, slot, day);
            try
            {
                var context = new AquacultureLiveContext(itemIds, NodeReference);
                snapshot["aquacultureContext"] = context.Capture(store, items);
            }
            catch (Exception ex)
            {
                snapshot["aquacultureContext"] = Obj("schema", "ps_inventory_data_exporter/aquaculture-context/1",
                    "extractionComplete", false, "errors", new List<object> { Obj("section", "context", "reason", ex.Message) },
                    "forecastValidated", false);
            }
            return snapshot;
        }

        private string NodeReference(GraphNodeStorage value)
        {
            Node node;
            return value != null && nodes.TryGetValue(value, out node) ? node.Id : null;
        }
        // Pure graph entry point used by the verification harness. No Unity native calls.
        internal Dictionary<string, object> CaptureGraph(IEnumerable<GameItem> discovered,
            IDictionary<string, GraphNodeStorage> sourceRoots, SavedIdentityIndex identities)
        {
            if (identities != null) saved.CopyFrom(identities);
            if (sourceRoots != null) foreach (var pair in sourceRoots)
                AddRoot(pair.Key, pair.Value, pair.Key == "soldInvJSON");
            int count = 0;
            foreach (GameItem item in discovered) if (item != null) { AddNode(item); count++; }
            return Finish(null, count, 4, 48);
        }

        private void AddRoots(EmporiumEntry e)
        {
            if (ReferenceEquals(e, null)) { Error("roots", "EmporiumEntry is unavailable"); return; }
            AddRoot("mainInvJSON", e.invWindow);
            AddRoot("backInvJSON", e.backInvWindow);
            AddRoot("hiddenInvJSON", e.hiddenWindow);
            AddRoot("showcaseInvJSON", e.showcaseWindow);
            AddRoot("soldInvJSON", e.soldElement, true);
            AddRoot("hirelingInvJSON", e.hirelingWindow);
            AddRoot("vendingMachineInvJSON", e.vendingMachineWindow);
            AddRoot("vendingFountainInvJSON", e.vendingFountainWindow);
            AddRoot("trashcanInvJSON", e.trashcan);
            AddRoot("docInvJSON", e.dossier);
            AddRoot("cassettePlayerInvJSON", e.cassettePlayerWindow);
            // Live areas intentionally outside the native save streams.
            AddRoot("frontCounter", e.frontInvWindow);
            AddRoot("afterhours", e.afterhourWindow);
        }

        private void AddRoot(string source, GraphNodeStorage value, bool historical = false)
        {
            if (ReferenceEquals(value, null)) return;
            roots.Add(new Root { Source = source, Node = AddNode(value), Historical = historical });
        }

        private Node AddNode(GraphNodeStorage value)
        {
            if (ReferenceEquals(value, null)) return null;
            Node n;
            if (nodes.TryGetValue(value, out n)) return n;
            if (ordered.Count >= MaxNodes) throw new InvalidOperationException("Inventory graph exceeds 50,000 nodes; no truncated export written.");
            n = new Node { Value = value, Id = "node:" + ordered.Count };
            nodes.Add(value, n); ordered.Add(n);
            GameItem item = value as GameItem;
            if (item != null)
            {
                if (items.Count >= MaxItems) throw new InvalidOperationException("Inventory exceeds 10,000 unique item objects; no truncated export written.");
                itemIds.Add(item, "item:" + items.Count); items.Add(item);
            }
            return n;
        }

        private void ReadGraph()
        {
            // Queue implemented by index: AddNode extends ordered. Reference identity
            // makes cycles/shared windows safe without deduplicating distinct items by UID.
            for (int i = 0; i < ordered.Count; i++)
            {
                Node n = ordered[i];
                try { ReadLinks(n.Value.parents, n.Parents); n.ParentsRead = true; }
                catch (Exception ex) { Error(n.Id + ".parents", ex.Message); }
                try { ReadLinks(n.Value.children, n.Children); n.ChildrenRead = true; }
                catch (Exception ex) { Error(n.Id + ".children", ex.Message); }
            }
            foreach (Root root in roots)
            {
                var seen = new HashSet<Node>(); var queue = new Queue<Node>(); queue.Enqueue(root.Node);
                while (queue.Count > 0)
                {
                    Node n = queue.Dequeue(); if (!seen.Add(n)) continue;
                    n.Sources.Add(root.Source);
                    foreach (Node child in n.Children) queue.Enqueue(child);
                }
            }
        }

        private void ReadLinks(List<GraphNodeStorage> values, List<Node> result)
        {
            if (values == null) return;
            foreach (GraphNodeStorage value in values)
            {
                Node n = AddNode(value); if (n != null && !result.Contains(n)) result.Add(n);
            }
        }

        private Dictionary<string, object> Finish(PlayerStore store, int enumerated, int slot, int day)
        {
            ReadGraph();
            var records = new List<object>(); var graph = new List<object>(); var sources = new List<object>();
            var rats = new List<string>(); var cages = new List<string>(); var feeders = new List<string>();
            var butchers = new List<string>(); var cleaners = new List<string>(); var supplies = new List<string>();
            var current = new List<string>(); var historical = new List<string>(); var unknown = new List<string>();
            var fish = new List<string>(); var ras = new List<string>(); var tanks = new List<string>();
            int fishIndividuals = 0, fishRoeGroups = 0, fishFryGroups = 0, fishGroupsUnknownSize = 0;
            int rasSystems = 0, rasWaterTanks = 0;
            long fishGroupUnits = 0;
            var uidCounts = new Dictionary<int, int>();
            foreach (GameItem item in items)
            {
                int old; uidCounts.TryGetValue(item.uniqueId, out old); uidCounts[item.uniqueId] = old + 1;
                Dictionary<string, object> r = ItemRecord(item); records.Add(r);
                string id = itemIds[item], identifier = item.identifier ?? "";
                if (identifier == "rat") rats.Add(id);
                if (identifier == "animal_cage") cages.Add(id);
                if (identifier == "livestock_feed_dispenser") feeders.Add(id);
                if (identifier == "auto_butcher") butchers.Add(id);
                if (identifier == "vacuum_robot") cleaners.Add(id);
                if (IsSupply(identifier)) supplies.Add(id);
                bool isFish = PsliFishNames.IsFish(r), isRas = PsliFishNames.IsRas(r), isTank = PsliFishNames.IsTank(r);
                if (isFish) fish.Add(id);
                if (isRas) ras.Add(id);
                if (isTank) tanks.Add(id);
                string disposition = (string)r["inventoryDisposition"];
                if (disposition == "current")
                {
                    if (isRas) rasSystems++;
                    if (isTank) rasWaterTanks++;
                    if (isFish)
                    {
                        string kind = PsliFishNames.Kind(r);
                        if (kind == "individual") fishIndividuals++;
                        else
                        {
                            if (kind == "roe") fishRoeGroups++;
                            else fishFryGroups++;
                            int? count = PsliFishNames.GroupSize(r);
                            if (count.HasValue) fishGroupUnits += count.Value;
                            else fishGroupsUnknownSize++;
                        }
                    }
                }
                if (disposition == "historical") historical.Add(id);
                else if (disposition == "current") current.Add(id);
                else unknown.Add(id);
            }
            foreach (Node n in ordered) graph.Add(NodeRecord(n));
            foreach (Root root in roots) sources.Add(Obj("inventorySource", root.Source, "rootNodeRef", root.Node.Id,
                "historical", root.Historical, "basis", "current_EmporiumEntry_graph_root"));
            var duplicates = new List<object>();
            foreach (var pair in uidCounts) if (pair.Value > 1) duplicates.Add(Obj("uniqueId", pair.Key, "objectCount", pair.Value));
            var now = DateTimeOffset.Now;
            return Obj("schema", "ps_inventory_data_exporter/0.4-raw", "modVersion", ModEntry.Version,
                "source", "active_game_memory", "trigger", "ps_inventory_data_exporter_keypress",
                "exportedUtc", now.UtcDateTime.ToString("o", CultureInfo.InvariantCulture),
                "exportedLocal", now.ToString("o", CultureInfo.InvariantCulture), "slotId", slot, "gameDay", day,
                "runId", store == null ? null : store.runID, "runNumber", store == null ? null : (object)store.runNumber,
                "lastSavedGameVersion", store == null ? null : store.saveVersion,
                "lastSavedAt", store == null ? null : store.lastSaveTime.ToString("o", CultureInfo.InvariantCulture),
                "compiledAgainstGameBuild", "0.46D", "itemCount", records.Count, "enumeratedItemCount", enumerated,
                "counts", Obj("rats", rats.Count, "cages", cages.Count, "feeders", feeders.Count,
                    "butchers", butchers.Count, "cleaners", cleaners.Count, "supplies", supplies.Count,
                    "fishIndividuals", fishIndividuals, "fishRoeGroups", fishRoeGroups, "fishFryGroups", fishFryGroups,
                    "fishGroupUnits", fishGroupsUnknownSize == 0 ? (object)fishGroupUnits : null,
                    "fishTotalUnits", fishGroupsUnknownSize == 0 ? (object)(fishIndividuals + fishGroupUnits) : null,
                    "fishGroupsUnknownSize", fishGroupsUnknownSize, "rasSystems", rasSystems, "rasWaterTanks", rasWaterTanks,
                    "historicalItems", historical.Count, "currentItems", current.Count, "unclassifiedItems", unknown.Count),
                "inventoryItems", records, "inventoryGraph", graph, "inventorySources", sources,
                "fishRecordIds", fish, "rasRecordIds", ras, "rasWaterTankRecordIds", tanks,
                "ratRecordIds", rats, "cageRecordIds", cages, "feederRecordIds", feeders,
                "butcherRecordIds", butchers, "cleanerRecordIds", cleaners, "supplyRecordIds", supplies,
                "currentInventoryRecordIds", current, "historicalInventoryRecordIds", historical,
                "unclassifiedInventoryRecordIds", unknown,
                "savedIdentitySources", saved.SourceDiagnostics,
                "identitySemantics", Obj("recordId", "capture_local_item_reference", "nodeRef", "capture_local_graph_reference",
                    "uniqueId", "live_game_item_identity_not_assumed_unique_across_runs",
                    "uuid", "last_saved_inventory_local_uuid_in_preserved_source_order",
                    "savedReference", "last_saved_snapshot_may_lag_live_state",
                    "liveRelationships", "current_inventory_graph_not_saved_links"),
                "capturePolicy", Obj("itemFilter", "none_during_validation", "attributeFilter", "none",
                    "excludedRuntimeData", "UI_renderers_Unity_objects_delegates_callbacks_and_static_fields",
                    "availability", "current_inventory_is_not_proof_of_ownership_or_available_stock",
                    "nonFiniteNumbers", "preserved_as_objects_with_$number_and_$type",
                    "calculations", "none_gameplay_interpretation_belongs_in_PSRT"),
                "dataQuality", Obj("captureComplete", errors.Count == 0 && saved.ErrorCount == 0, "errors", errors,
                    "stateDictionariesRead", stateReadCount, "modifiedStateDictionariesRead", modifiedStateReadCount,
                    "rawTagValuesRead", taggedCount, "originalShapesRead", shapeReadCount, "modifiedShapesRead", modifiedShapeReadCount,
                    "itemsWithParentItemLinks", ownerCount, "ratsWithCageAncestors", cageRatCount,
                    "ratsWithSavedNumber", mappedRatCount, "duplicateLiveUniqueIds", duplicates,
                    "graphNodes", graph.Count, "savedIdentityReadErrors", saved.ErrorCount,
                    "liveGameValidation", "not_performed_by_exporter"));
        }

        private Dictionary<string, object> ItemRecord(GameItem item)
        {
            string id = itemIds[item]; Node n = nodes[item];
            var original = Tags(item.state, id + ".state", ref stateReadCount);
            var modified = Tags(item.modifiedState, id + ".modifiedState", ref modifiedStateReadCount);
            var originalKeys = new List<string>(original.Keys); originalKeys.Sort(StringComparer.Ordinal);
            var originalValues = new List<object>(); foreach (string key in originalKeys) originalValues.Add(original[key]);
            var sourceNames = new List<string>(n.Sources); sourceNames.Sort(StringComparer.Ordinal);
            bool sold = n.Sources.Contains("soldInvJSON"), other = false;
            foreach (string source in sourceNames) if (source != "soldInvJSON") other = true;
            string disposition = sold ? (other ? "ambiguous" : "historical") : (other ? "current" : "unclassified");
            var parents = NearestItemNodes(n, true);
            var children = NearestItemNodes(n, false);
            var parentIds = ItemRefs(parents); var childIds = ItemRefs(children);
            var cageIds = AncestorCages(n);
            if (parentIds.Count > 0) ownerCount++;
            if (item.identifier == "rat" && cageIds.Count > 0) cageRatCount++;
            var savedRef = saved.Get(item.uniqueId, item.identifier);
            if (item.identifier == "rat" && savedRef != null) mappedRatCount++;
            var features = new List<object>();
            if (item.itemFeatures != null) foreach (ItemFeature feature in item.itemFeatures)
                features.Add(RawValue(feature, 0, new HashSet<object>(ReferenceComparer<object>.Instance), id + ".itemFeatures"));
            return Obj("recordId", id, "nodeRef", n.Id, "uniqueId", item.uniqueId,
                "uuid", savedRef == null ? null : savedRef["uuid"],
                "saveUuid", savedRef == null ? null : savedRef["uuid"],
                "saveInventorySource", savedRef == null ? null : savedRef["inventorySource"],
                "savedReference", savedRef, "inventorySources", sourceNames,
                "inventorySource", sourceNames.Count == 1 ? sourceNames[0] : null,
                "inventoryDisposition", disposition, "availability", "not_evaluated",
                "identifier", item.identifier, "itemId", item.identifier, "identifierName", item.identifierName,
                "itemType", item.GetType().FullName, "name", item.name, "shortDescription", item.shortDescription,
                "longDescription", item.longDescription, "flavorText", item.flavorText,
                "unitCount", item.unitCount, "unitBaseValue", item.unitBaseValue, "unitValue", item.unitValue,
                "lateUnitValue", item.lateUnitValue, "backupUnitValue", item.backupUnitValue,
                "spriteAtlasPath", item.spriteAtlasPath, "spritePath", item.spritePath,
                "itemTypes", item.itemTypes == null ? null : new List<string>(item.itemTypes),
                "_keys", originalKeys, "_values", originalValues,
                "state", original, "modifiedState", modified,
                "itemShape", Shape(item.shape, id + ".itemShape", ref shapeReadCount),
                "itemModifiedShape", Shape(item.modifiedShape, id + ".itemModifiedShape", ref modifiedShapeReadCount),
                "modifiedXOrigin", item.modifiedXOrigin, "modifiedYOrigin", item.modifiedYOrigin,
                "parentInventoryRef", item.parentInventory == null ? null : nodes[item.parentInventory].Id,
                "parentRecordIds", parentIds, "childRecordIds", childIds,
                "ancestorCageRecordIds", cageIds, "relationshipBasis", "observed_live_graph",
                "itemFeatures", features, "additionalScalarFields", ScalarFields(item));
        }

        private Dictionary<string, object> Tags(TagSystem state, string path, ref int count)
        {
            var result = new Dictionary<string, object>(StringComparer.Ordinal);
            if (state == null || state.dict == null) { Error(path, "Tag dictionary unavailable"); return result; }
            count++;
            foreach (var pair in state.dict)
            {
                // Do not call GetTag/GetTagReadonly: those insert an absent tag.
                if (pair.Value == null) Error(path + "." + pair.Key, "Tag entry has no raw value object");
                result.Add(pair.Key, RawValue(pair.Value, 0,
                    new HashSet<object>(ReferenceComparer<object>.Instance), path + "." + pair.Key));
                taggedCount++;
            }
            return result;
        }

        private object Shape(GridShape shape, string path, ref int count)
        {
            if (shape == null) { Error(path, "Shape unavailable"); return null; }
            try
            {
                GridShapeBuilder b = shape as GridShapeBuilder ?? new GridShapeBuilder(shape);
                // Existing builders expose exact original byte data. Other GridShape
                // implementations are copied into a NEW builder, never edited.
                FieldInfo dataField = typeof(GridShapeBuilder).GetField("data", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (dataField == null) throw new MissingFieldException("GridShapeBuilder.data");
                byte[] bytes = (byte[])dataField.GetValue(b);
                var data = bytes == null ? null : (byte[])bytes.Clone();
                count++;
                return Obj("<minX>k__BackingField", b.minX, "<minY>k__BackingField", b.minY,
                    "<flipped>k__BackingField", b.flipped, "<orientation>k__BackingField", b.orientation,
                    "<width>k__BackingField", b.width, "<height>k__BackingField", b.height,
                    "data", data, "outside", b.outside);
            }
            catch (Exception ex) { Error(path, ex.Message); return null; }
        }

        private object NodeRecord(Node n)
        {
            var parents = new List<string>(); foreach (Node p in n.Parents) parents.Add(p.Id);
            var children = new List<string>(); foreach (Node c in n.Children) children.Add(c.Id);
            GameItem item = n.Value as GameItem; GameInventory inv = n.Value as GameInventory;
            var r = Obj("nodeRef", n.Id, "runtimeType", n.Value.GetType().FullName,
                "itemRecordId", item == null ? null : itemIds[item], "parentNodeRefs", parents,
                "childNodeRefs", children, "parentsRead", n.ParentsRead, "childrenRead", n.ChildrenRead);
            if (inv != null)
            {
                r["identifier"] = inv.identifier;
                r["ownerNodeRef"] = inv.parent == null ? null : nodes[inv.parent].Id;
                GameGridInventory grid = inv as GameGridInventory;
                if (grid != null)
                {
                    int unused = 0;
                    r["inventoryShape"] = Shape(grid.inventoryShape, n.Id + ".inventoryShape", ref unused);
                }
                r["overrideLockInsert"] = inv.overrideLockInsert;
                r["overrideLockRemove"] = inv.overrideLockRemove;
            }
            return r;
        }

        private List<Node> NearestItemNodes(Node start, bool upwards)
        {
            var result = new List<Node>(); var seen = new HashSet<Node> { start }; var q = new Queue<Node>();
            foreach (Node n in upwards ? start.Parents : start.Children) q.Enqueue(n);
            while (q.Count > 0)
            {
                Node n = q.Dequeue(); if (!seen.Add(n)) continue;
                if (n.Value is GameItem) { result.Add(n); continue; }
                foreach (Node next in upwards ? n.Parents : n.Children) q.Enqueue(next);
            }
            return result;
        }

        private List<string> AncestorCages(Node start)
        {
            var result = new List<string>(); var seen = new HashSet<Node> { start }; var q = new Queue<Node>();
            foreach (Node n in start.Parents) q.Enqueue(n);
            while (q.Count > 0)
            {
                Node n = q.Dequeue(); if (!seen.Add(n)) continue;
                GameItem item = n.Value as GameItem;
                if (item != null && item.identifier == "animal_cage") result.Add(itemIds[item]);
                foreach (Node next in n.Parents) q.Enqueue(next);
            }
            return result;
        }

        private List<string> ItemRefs(List<Node> values)
        {
            var result = new List<string>();
            foreach (Node n in values) result.Add(itemIds[(GameItem)n.Value]);
            return result;
        }

        // Classification indexes never filter records or tags. New/unknown items
        // are retained even if no category recognizes them.
        private static bool IsSupply(string id)
        {
            return id == "scrap_metal" || id == "metal_ingot" || id.IndexOf("electronic", StringComparison.Ordinal) >= 0 ||
                id.IndexOf("serum", StringComparison.Ordinal) >= 0 || id.IndexOf("injector", StringComparison.Ordinal) >= 0 ||
                id.IndexOf("meat", StringComparison.Ordinal) >= 0 || id.IndexOf("morsel", StringComparison.Ordinal) >= 0 ||
                id.IndexOf("feces", StringComparison.Ordinal) >= 0 || id.IndexOf("energy", StringComparison.Ordinal) >= 0;
        }

        private Dictionary<string, object> ScalarFields(object value)
        {
            var result = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (FieldInfo f in Fields(value.GetType()))
            {
                if (!Scalar(f.FieldType)) continue;
                try { result[FieldKey(f)] = f.GetValue(value); }
                catch (Exception ex) { Error("scalar." + f.Name, ex.Message); }
            }
            return result;
        }

        private object RawValue(object value, int depth, HashSet<object> seen, string path)
        {
            if (value == null || Scalar(value.GetType())) return value;
            Type t = value.GetType();
            if (depth > 12) { Error(path, "Raw field depth limit reached"); return Obj("$unavailable", "depth_limit", "$type", t.FullName); }
            if (value is Delegate || value is UnityEngine.Object)
                return Obj("$excludedRuntimeType", t.FullName);
            if (!seen.Add(value)) return Obj("$cycle", t.FullName);
            try
            {
                IDictionary dict = value as IDictionary;
                if (dict != null)
                {
                    var d = new Dictionary<string, object>(StringComparer.Ordinal);
                    foreach (DictionaryEntry e in dict) d.Add(Convert.ToString(e.Key, CultureInfo.InvariantCulture), RawValue(e.Value, depth + 1, seen, path));
                    return d;
                }
                IEnumerable list = value as IEnumerable;
                if (list != null)
                {
                    var a = new List<object>(); foreach (object v in list)
                    {
                        if (a.Count >= 1000000) throw new InvalidOperationException("Raw collection limit exceeded");
                        a.Add(RawValue(v, depth + 1, seen, path));
                    }
                    return a;
                }
                if (t.Assembly != typeof(GameItem).Assembly)
                { Error(path, "Unsupported raw field type " + t.FullName); return Obj("$unavailableType", t.FullName); }
                var fields = new Dictionary<string, object>(StringComparer.Ordinal);
                foreach (FieldInfo f in Fields(t))
                {
                    if (typeof(Delegate).IsAssignableFrom(f.FieldType) || typeof(UnityEngine.Object).IsAssignableFrom(f.FieldType)) continue;
                    try { fields.Add(FieldKey(f), RawValue(f.GetValue(value), depth + 1, seen, path + "." + f.Name)); }
                    catch (Exception ex) { Error(path + "." + f.Name, ex.Message); fields[f.Name] = Obj("$readError", ex.GetType().Name); }
                }
                return fields;
            }
            finally { seen.Remove(value); }
        }

        private static bool Scalar(Type t) => t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal);
        private static IEnumerable<FieldInfo> Fields(Type t)
        {
            while (t != null && t != typeof(object))
            {
                foreach (FieldInfo f in t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)) yield return f;
                t = t.BaseType;
            }
        }
        private static string FieldKey(FieldInfo f) => f.Name;
        private void Error(string path, string message) => errors.Add(Obj("path", path, "message", message));
    }

    internal sealed class SavedIdentityIndex
    {
        private readonly Dictionary<int, List<Dictionary<string, object>>> byUid = new Dictionary<int, List<Dictionary<string, object>>>();
        internal readonly List<object> SourceDiagnostics = new List<object>();
        internal int ErrorCount;
        internal void ReadStore(PlayerStore s)
        {
            string[] names = { "mainInvJSON", "backInvJSON", "hiddenInvJSON", "showcaseInvJSON", "soldInvJSON", "hirelingInvJSON", "vendingMachineInvJSON", "vendingFountainInvJSON", "trashcanInvJSON", "docInvJSON", "cassettePlayerInvJSON" };
            string[] values = { s.mainInvJSON, s.backInvJSON, s.hiddenInvJSON, s.showcaseInvJSON, s.soldInvJSON, s.hirelingInvJSON, s.vendingMachineInvJSON, s.vendingFountainInvJSON, s.trashcanInvJSON, s.docInvJSON, s.cassettePlayerInvJSON };
            for (int i = 0; i < names.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(values[i])) { SourceDiagnostics.Add(RawInventoryCapture.Obj("source", names[i], "status", "empty")); continue; }
                try { AddSource(names[i], JsonUtility.FromJson<SaveState>(values[i])); }
                catch (Exception ex) { ErrorCount++; SourceDiagnostics.Add(RawInventoryCapture.Obj("source", names[i], "status", "error", "message", ex.Message)); }
            }
        }
        internal void AddSource(string source, SaveState state)
        {
            if (state == null || state.saveItems == null) throw new InvalidOperationException("Saved inventory could not be decoded");
            foreach (SaveItemNode item in state.saveItems)
            {
                if (item == null || (item.identifier == "rat" && item.uniqueId <= 0)) continue;
                List<Dictionary<string, object>> refs;
                if (!byUid.TryGetValue(item.uniqueId, out refs)) { refs = new List<Dictionary<string, object>>(); byUid.Add(item.uniqueId, refs); }
                refs.Add(RawInventoryCapture.Obj("inventorySource", source, "uuid", item.uuid, "identifier", item.identifier,
                    "uniqueId", item.uniqueId, "childItems", item.childItems == null ? null : new List<long>(item.childItems),
                    "childItemInventoryNode", item.childItemInventoryNode == null ? null : new List<int>(item.childItemInventoryNode),
                    "basis", "last_saved_snapshot"));
            }
            SourceDiagnostics.Add(RawInventoryCapture.Obj("source", source, "status", "read", "records", state.saveItems.Count));
        }
        internal Dictionary<string, object> Get(int uid, string identifier)
        {
            List<Dictionary<string, object>> values;
            if (!byUid.TryGetValue(uid, out values)) return null;
            var matches = new List<object>(); Dictionary<string, object> selected = null;
            foreach (var v in values) if (Equals(v["identifier"], identifier)) { matches.Add(v); selected = v; }
            if (selected == null) return null;
            var result = new Dictionary<string, object>(selected);
            result["candidateReferences"] = matches;
            result["ambiguous"] = matches.Count > 1;
            result["selectionRule"] = "last_match_in_preserved_inventory_source_order";
            return result;
        }
        internal void CopyFrom(SavedIdentityIndex other)
        {
            foreach (var p in other.byUid) byUid.Add(p.Key, p.Value);
            SourceDiagnostics.AddRange(other.SourceDiagnostics); ErrorCount = other.ErrorCount;
        }
    }

    internal sealed class ReferenceComparer<T> : IEqualityComparer<T> where T : class
    {
        internal static readonly ReferenceComparer<T> Instance = new ReferenceComparer<T>();
        public bool Equals(T a, T b) => ReferenceEquals(a, b);
        public int GetHashCode(T value) => RuntimeHelpers.GetHashCode(value);
    }
}
