using System;
using System.Collections.Generic;

namespace PSLivestockIdentifier
{
    // MachineRAS.onCycleEndSlotItemFunc calls TickTank synchronously. Its only
    // new stock is bred roe, hatched fry, or individuals grown from fry.
    internal sealed class FishBreedingObserver
    {
        private sealed class Stock
        {
            internal GameItem Item;
            internal FishSpecies Species;
            internal string Kind;
            internal int Count;
            internal int Age;
            internal bool Homebred;
        }

        private readonly FishIdentityService _identities;
        private readonly HashSet<GameItem> _wrapped = new HashSet<GameItem>();
        private readonly List<Action> _unhooks = new List<Action>();
        private int _depth;
        internal bool IsCycling { get { return _depth > 0; } }

        internal FishBreedingObserver(FishIdentityService identities) { _identities = identities; }

        internal void Clear()
        {
            foreach (Action unhook in _unhooks) unhook();
            _unhooks.Clear();
            _wrapped.Clear();
        }

        internal void Wrap(GameItem machine)
        {
            if (_wrapped.Contains(machine) || machine.onCycleEndSlotItemFunc == null) return;
            Action<GameItem, GameInventory, SlotMarker> original = machine.onCycleEndSlotItemFunc;
            Action<GameItem, GameInventory, SlotMarker> wrapper = (curItem, inventory, marker) =>
            {
                PlayerStore store = PlayerStore.HasInstance ? PlayerStore.Instance : null;
                int slot = store == null ? -1 : store.saveSlotId;
                string runId = store?.runID;
                List<Stock> before = null;
                HashSet<GameItem> existing = null;
                GameGridInventory grid = null;
                try
                {
                    if (store != null && _identities.Matches(store, slot, runId))
                    {
                        _identities.Scan();
                        grid = MachineRAS.GetTankGrid(curItem);
                        if (grid != null)
                        {
                            before = Snapshot(grid);
                            existing = new HashSet<GameItem>();
                            foreach (GameItem item in store.FindAllItem(false))
                                if (item != null) existing.Add(item);
                        }
                    }
                }
                catch (Exception ex) { _identities.ObservationFailed(ex); }

                _depth++;
                try { original(curItem, inventory, marker); }
                finally { _depth--; }
                // Game exceptions propagate. Observation never prevents the native cycle.
                try
                {
                    if (before == null || existing == null || !_identities.Matches(store, slot, runId)) return;
                    List<Stock> after = Snapshot(grid);
                    var current = new HashSet<GameItem>();
                    foreach (Stock stock in after) current.Add(stock.Item);
                    after.Sort((a, b) => a.Item.uniqueId.CompareTo(b.Item.uniqueId));
                    int day = Math.Max(_identities.Day, StoreStation.GetDayCounter() + 1);
                    var seen = new HashSet<int>();
                    var duplicates = new HashSet<int>();
                    foreach (Stock stock in after)
                        if (stock.Item.uniqueId > 0 && !seen.Add(stock.Item.uniqueId)) duplicates.Add(stock.Item.uniqueId);
                    foreach (Stock stock in after)
                    {
                        int uid = stock.Item.uniqueId;
                        if (existing.Contains(stock.Item) || duplicates.Contains(uid)) continue;
                        bool bredRoe = stock.Kind == "roe" && stock.Age == 0 && stock.Species.CanBreed &&
                            stock.Item.identifier == stock.Species.roeIdentifier;
                        bool homebred = bredRoe || ConfirmedTransition(stock, before, after, current, existing);
                        _identities.Assign(stock.Item, homebred ? RatIdentityRegistry.Homebred : RatIdentityRegistry.Unknown, day);
                    }
                }
                catch (Exception ex) { _identities.ObservationFailed(ex); }
            };
            machine.onCycleEndSlotItemFunc = wrapper;
            _wrapped.Add(machine);
            _unhooks.Add(() => { if (machine.onCycleEndSlotItemFunc == wrapper) machine.onCycleEndSlotItemFunc = original; });
        }

        private List<Stock> Snapshot(GameGridInventory grid)
        {
            var result = new List<Stock>();
            foreach (GameItem item in grid.childItems)
            {
                if (!FishIdentityService.IsFish(item)) continue;
                FishSpecies species;
                string speciesId = FishIdentityService.RawTag(item, "FISH_SPECIES_TAG")?.GetString();
                if (speciesId == null || !FishSpecies.All.TryGetValue(speciesId, out species)) continue;
                string kind = item.IsTag("FISH_ROE_TAG") ? "roe" : item.IsTag("FISH_FRY_TAG") ? "fry" : "individual";
                result.Add(new Stock { Item = item, Species = species, Kind = kind,
                    Count = kind == "individual" ? 1 : FishIdentityService.RawTag(item, "FISH_GROUP_COUNT_TAG")?.valueInt ?? 0,
                    Age = FishIdentityService.RawTag(item, "FISH_AGE_TAG")?.valueInt ?? -1,
                    Homebred = _identities.IsHomebred(item) });
            }
            return result;
        }

        private static bool ConfirmedTransition(Stock stock, List<Stock> before, List<Stock> after,
            HashSet<GameItem> current, HashSet<GameItem> existing)
        {
            if (stock.Kind != "fry" && stock.Kind != "individual") return false;
            string sourceKind = stock.Kind == "fry" ? "roe" : "fry";
            int stageDay = stock.Species.stageStartDays[stock.Kind == "fry" ? 1 : 2];
            int expected = 0;
            foreach (Stock source in before)
            {
                if (source.Species != stock.Species || source.Kind != sourceKind || current.Contains(source.Item)) continue;
                // A missing or mixed-origin source prevents an origin claim.
                int advancedAge = FishIdentityService.RawTag(source.Item, "FISH_AGE_TAG")?.valueInt ?? -1;
                if (!source.Homebred || source.Count <= 0 || source.Age < 0 || advancedAge < stageDay) return false;
                expected += source.Count;
            }
            int actual = 0;
            foreach (Stock output in after)
                if (output.Species == stock.Species && output.Kind == stock.Kind && !existing.Contains(output.Item))
                    actual += output.Count;
            // Names and parent IDs are never transferred. Only a fully observed,
            // count-matched homebred cohort can establish origin for a new UID.
            return expected > 0 && expected == actual;
        }
    }
}
